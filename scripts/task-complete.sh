#!/usr/bin/env bash
# Mark a task complete and generate a status report.
# Usage: task-complete.sh <task_id> <agent_id> --status completed|failed|blocked
#                        [--summary "text"] [--files-modified f1 f2] [--files-created f1 f2]
#                        [--files-deleted f1 f2] [--next-tasks t1 t2] [--error "msg"]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

TASK_ID="${1:?Usage: task-complete.sh <task_id> <agent_id> --status <status>}"
AGENT_ID="${2:?}"
shift 2

FINAL_STATUS="completed"
SUMMARY=""
FILES_MODIFIED=()
FILES_CREATED=()
FILES_DELETED=()
NEXT_TASKS=()
ERROR_MSG=""

while [[ $# -gt 0 ]]; do
  case "$1" in
    --status)   FINAL_STATUS="$2"; shift 2 ;;
    --summary)  SUMMARY="$2";      shift 2 ;;
    --error)    ERROR_MSG="$2";    shift 2 ;;
    --files-modified)
      shift; while [[ $# -gt 0 && "$1" != --* ]]; do FILES_MODIFIED+=("$1"); shift; done ;;
    --files-created)
      shift; while [[ $# -gt 0 && "$1" != --* ]]; do FILES_CREATED+=("$1"); shift; done ;;
    --files-deleted)
      shift; while [[ $# -gt 0 && "$1" != --* ]]; do FILES_DELETED+=("$1"); shift; done ;;
    --next-tasks)
      shift; while [[ $# -gt 0 && "$1" != --* ]]; do NEXT_TASKS+=("$1"); shift; done ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

NOW=$(now_iso)
NOW_EPOCH=$(date +%s)

# Get task's claimed_at to compute duration
CLAIMED_AT=$(jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .claimed_at // empty' "$QUEUE")
DURATION=0
if [[ -n "$CLAIMED_AT" ]]; then
  CLAIMED_EPOCH=$(date -d "$CLAIMED_AT" +%s 2>/dev/null || echo "$NOW_EPOCH")
  DURATION=$(( NOW_EPOCH - CLAIMED_EPOCH ))
fi

JIRA_ISSUE=$(  jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .metadata.jira_issue // ""' "$QUEUE")
MAX_RETRIES=$( jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .metadata.max_retries // 0'  "$QUEUE")
RETRY_COUNT=$( jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .metadata.retry_count // 0'  "$QUEUE")

# Release all locks held by this agent
for lockfile in "${LOCKS_DIR}"/*.lock; do
  [[ -f "$lockfile" ]] || continue
  HOLDER=$(jq -r '.agent_id' "$lockfile" 2>/dev/null || echo "")
  if [[ "$HOLDER" == "$AGENT_ID" ]]; then
    RESOURCE=$(jq -r '.resource' "$lockfile")
    rm -f "$lockfile"
    echo "Released lock: '$RESOURCE'"
  fi
done

# Build report
REPORT_ID="report-${AGENT_ID}-${TASK_ID}"
MOD_JSON=$(printf '%s\n' "${FILES_MODIFIED[@]+"${FILES_MODIFIED[@]}"}" | jq -R . | jq -s .)
CRE_JSON=$(printf '%s\n' "${FILES_CREATED[@]+"${FILES_CREATED[@]}"}"  | jq -R . | jq -s .)
DEL_JSON=$(printf '%s\n' "${FILES_DELETED[@]+"${FILES_DELETED[@]}"}"  | jq -R . | jq -s .)
NXT_JSON=$(printf '%s\n' "${NEXT_TASKS[@]+"${NEXT_TASKS[@]}"}"        | jq -R . | jq -s .)

jq -n \
  --arg rid "$REPORT_ID" \
  --arg agent "$AGENT_ID" \
  --arg task "$TASK_ID" \
  --arg status "$FINAL_STATUS" \
  --arg summary "$SUMMARY" \
  --arg error "$ERROR_MSG" \
  --arg jira "$JIRA_ISSUE" \
  --arg now "$NOW" \
  --argjson duration "$DURATION" \
  --argjson modified "$MOD_JSON" \
  --argjson created "$CRE_JSON" \
  --argjson deleted "$DEL_JSON" \
  --argjson next "$NXT_JSON" \
  '{
    report_id: $rid,
    agent_id: $agent,
    task_id: $task,
    status: $status,
    started_at: "unknown",
    completed_at: $now,
    duration_seconds: $duration,
    files_modified: $modified,
    files_created: $created,
    files_deleted: $deleted,
    summary: $summary,
    error: (if $error != "" then $error else null end),
    jira_issue: (if $jira != "" then $jira else null end),
    next_tasks: $next
  }' \
  > "${REPORTS_DIR}/${REPORT_ID}.json"

# Update task-queue
if [[ "$FINAL_STATUS" == "blocked" ]]; then
  QUEUE_UPDATED=$(jq \
    --arg id "$TASK_ID" \
    --arg now "$NOW" \
    '(.tasks[] | select(.id == $id)) |= (. + {status: "blocked", assigned_to: null, claimed_at: null, updated_at: $now}) | .updated_at = $now' \
    "$QUEUE")
elif [[ "$FINAL_STATUS" == "failed" && "$MAX_RETRIES" -gt 0 && "$RETRY_COUNT" -lt "$MAX_RETRIES" ]]; then
  # Auto-retry: reset to pending and increment retry_count
  NEW_RETRY=$(( RETRY_COUNT + 1 ))
  echo "Auto-retry: $TASK_ID (attempt $NEW_RETRY/$MAX_RETRIES)"
  QUEUE_UPDATED=$(jq \
    --arg id "$TASK_ID" \
    --arg now "$NOW" \
    --argjson retry "$NEW_RETRY" \
    '(.tasks[] | select(.id == $id)) |= (. + {
      status: "pending", assigned_to: null, claimed_at: null, updated_at: $now,
      metadata: (.metadata + {retry_count: $retry})
    }) | .updated_at = $now' \
    "$QUEUE")
else
  QUEUE_UPDATED=$(jq \
    --arg id "$TASK_ID" \
    --arg status "$FINAL_STATUS" \
    --arg now "$NOW" \
    '(.tasks[] | select(.id == $id)) |= (. + {status: $status, completed_at: $now, updated_at: $now}) | .updated_at = $now' \
    "$QUEUE")
fi
echo "$QUEUE_UPDATED" > "$QUEUE"

# Update registry
REGISTRY_UPDATED=$(jq \
  --arg id "$AGENT_ID" \
  --arg now "$NOW" \
  '(.agents[] | select(.agent_id == $id)) |= (. + {status: "idle", current_task: null, locked_files: []}) | .updated_at = $now' \
  "$REGISTRY")
echo "$REGISTRY_UPDATED" > "$REGISTRY"

echo "Task $TASK_ID marked $FINAL_STATUS. Report: ${REPORTS_DIR}/${REPORT_ID}.json"

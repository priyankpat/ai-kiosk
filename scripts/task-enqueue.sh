#!/usr/bin/env bash
# Add a task to the queue.
# Usage: task-enqueue.sh --id <id> --description <desc> [--files f1 f2] [--depends-on t1 t2]
#                        [--priority high|medium|low|critical] [--type implementation|review|...]
#                        [--jira-issue PROJ-123] [--jira-url https://...] [--story-points N]
#                        [--max-retries N]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

TASK_ID=""
DESCRIPTION=""
FILES=()
DEPENDS_ON=()
PRIORITY="medium"
TYPE="implementation"
JIRA_ISSUE=""
JIRA_URL=""
STORY_POINTS=""
MAX_RETRIES="0"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --id)           TASK_ID="$2";        shift 2 ;;
    --description)  DESCRIPTION="$2";   shift 2 ;;
    --priority)     PRIORITY="$2";       shift 2 ;;
    --type)         TYPE="$2";           shift 2 ;;
    --jira-issue)   JIRA_ISSUE="$2";     shift 2 ;;
    --jira-url)     JIRA_URL="$2";       shift 2 ;;
    --story-points) STORY_POINTS="$2";   shift 2 ;;
    --max-retries)  MAX_RETRIES="$2";    shift 2 ;;
    --files)
      shift
      while [[ $# -gt 0 && "$1" != --* ]]; do FILES+=("$1"); shift; done ;;
    --depends-on)
      shift
      while [[ $# -gt 0 && "$1" != --* ]]; do DEPENDS_ON+=("$1"); shift; done ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

[[ -z "$TASK_ID" ]]      && { echo "ERROR: --id is required" >&2; exit 1; }
[[ -z "$DESCRIPTION" ]]  && { echo "ERROR: --description is required" >&2; exit 1; }

# Check for duplicate
EXISTS=$(jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .id' "$QUEUE")
if [[ -n "$EXISTS" ]]; then
  echo "ERROR: Task '$TASK_ID' already exists in queue" >&2
  exit 1
fi

NOW=$(now_iso)
FILES_JSON=$(printf '%s\n' "${FILES[@]+"${FILES[@]}"}" | jq -R . | jq -s .)
DEPS_JSON=$(printf '%s\n' "${DEPENDS_ON[@]+"${DEPENDS_ON[@]}"}" | jq -R . | jq -s .)

META=$(jq -n \
  --arg jira "$JIRA_ISSUE" \
  --arg url "$JIRA_URL" \
  --arg sp "$STORY_POINTS" \
  --argjson mr "$MAX_RETRIES" \
  '{retry_count: 0, max_retries: $mr} |
  if $jira != "" then . + {jira_issue: $jira} else . end |
  if $url  != "" then . + {jira_url: $url}   else . end |
  if $sp   != "" then . + {story_points: ($sp | tonumber)} else . end')

NEW_TASK=$(jq -n \
  --arg id "$TASK_ID" \
  --arg desc "$DESCRIPTION" \
  --arg priority "$PRIORITY" \
  --arg type "$TYPE" \
  --arg now "$NOW" \
  --argjson files "$FILES_JSON" \
  --argjson deps "$DEPS_JSON" \
  --argjson meta "$META" \
  '{
    id: $id,
    description: $desc,
    status: "pending",
    priority: $priority,
    type: $type,
    assigned_to: null,
    files: $files,
    depends_on: $deps,
    created_at: $now,
    updated_at: $now,
    claimed_at: null,
    completed_at: null,
    metadata: $meta
  }')

UPDATED=$(jq \
  --arg now "$NOW" \
  --argjson task "$NEW_TASK" \
  '.tasks += [$task] | .updated_at = $now' \
  "$QUEUE")
echo "$UPDATED" > "$QUEUE"
echo "Enqueued: $TASK_ID ($PRIORITY/$TYPE)"

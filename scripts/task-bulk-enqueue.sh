#!/usr/bin/env bash
# Enqueue multiple tasks from a JSON file (or stdin).
# Input: JSON array of task objects, each with the same fields as task-enqueue.
# Usage: task-bulk-enqueue.sh [<file.json>]  (omit file to read from stdin)
#
# Minimum task object: {"id":"t1","description":"do X"}
# Optional fields: priority, type, files, depends_on, jira_issue, jira_url,
#                  story_points, max_retries
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

INPUT_FILE="${1:-}"

if [[ -n "$INPUT_FILE" ]]; then
  [[ -f "$INPUT_FILE" ]] || { echo "ERROR: File not found: $INPUT_FILE" >&2; exit 1; }
  TASKS=$(jq '.' "$INPUT_FILE")
else
  TASKS=$(jq '.')
fi

# Validate it's an array
TYPE=$(echo "$TASKS" | jq -r 'type')
[[ "$TYPE" == "array" ]] || { echo "ERROR: Input must be a JSON array of task objects" >&2; exit 1; }

TOTAL=$(echo "$TASKS"   | jq 'length')
ENQUEUED=0
SKIPPED=0
NOW=$(now_iso)

if [[ "$TOTAL" -eq 0 ]]; then
  echo "Done: 0 enqueued, 0 skipped (of 0 total)"
  exit 0
fi

for i in $(seq 0 $(( TOTAL - 1 ))); do
  TASK=$(echo "$TASKS" | jq ".[$i]")
  TASK_ID=$(echo "$TASK" | jq -r '.id // empty')
  DESCRIPTION=$(echo "$TASK" | jq -r '.description // empty')

  if [[ -z "$TASK_ID" || -z "$DESCRIPTION" ]]; then
    echo "SKIP [$i]: missing id or description" >&2
    (( SKIPPED++ )) || true
    continue
  fi

  EXISTS=$(jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .id' "$QUEUE")
  if [[ -n "$EXISTS" ]]; then
    echo "SKIP: $TASK_ID (already exists)"
    (( SKIPPED++ )) || true
    continue
  fi

  PRIORITY=$(   echo "$TASK" | jq -r '.priority    // "medium"')
  TYPE=$(        echo "$TASK" | jq -r '.type        // "implementation"')
  FILES_JSON=$(  echo "$TASK" | jq -r '.files       // []')
  DEPS_JSON=$(   echo "$TASK" | jq -r '.depends_on  // []')
  JIRA_ISSUE=$(  echo "$TASK" | jq -r '.jira_issue  // ""')
  JIRA_URL=$(    echo "$TASK" | jq -r '.jira_url    // ""')
  STORY_POINTS=$(echo "$TASK" | jq -r '.story_points // ""')
  MAX_RETRIES=$( echo "$TASK" | jq -r '.max_retries // 0')

  META=$(jq -n \
    --arg jira "$JIRA_ISSUE" \
    --arg url "$JIRA_URL" \
    --arg sp "$STORY_POINTS" \
    --argjson mr "$MAX_RETRIES" \
    '{retry_count:0, max_retries:$mr} |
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
      id: $id, description: $desc, status: "pending",
      priority: $priority, type: $type, assigned_to: null,
      files: $files, depends_on: $deps,
      created_at: $now, updated_at: $now,
      claimed_at: null, completed_at: null,
      metadata: $meta
    }')

  UPDATED=$(jq \
    --arg now "$NOW" \
    --argjson task "$NEW_TASK" \
    '.tasks += [$task] | .updated_at = $now' \
    "$QUEUE")
  echo "$UPDATED" > "$QUEUE"
  echo "Enqueued: $TASK_ID ($PRIORITY/$TYPE)"
  (( ENQUEUED++ )) || true
done

echo ""
echo "Done: $ENQUEUED enqueued, $SKIPPED skipped (of $TOTAL total)"

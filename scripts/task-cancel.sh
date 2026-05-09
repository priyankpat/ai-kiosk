#!/usr/bin/env bash
# Cancel a pending or blocked task.
# Usage: task-cancel.sh <task_id>
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

TASK_ID="${1:-}"

[[ -z "$TASK_ID" ]] && { echo "Usage: task-cancel.sh <task_id>" >&2; exit 1; }

STATUS=$(jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .status' "$QUEUE")
[[ -z "$STATUS" ]] && { echo "ERROR: Task '$TASK_ID' not found" >&2; exit 1; }
case "$STATUS" in
  pending|blocked) ;;
  in_progress) echo "ERROR: Cannot cancel in-progress task; use /task-complete --status failed" >&2; exit 1 ;;
  completed)   echo "ERROR: Task is already completed" >&2; exit 1 ;;
  failed)      echo "ERROR: Task already failed; enqueue a replacement if needed" >&2; exit 1 ;;
  cancelled)   echo "ERROR: Task is already cancelled" >&2; exit 1 ;;
  *)           echo "ERROR: Cannot cancel task with status '$STATUS'" >&2; exit 1 ;;
esac

NOW=$(now_iso)

UPDATED=$(jq \
  --arg id "$TASK_ID" \
  --arg now "$NOW" \
  '(.tasks[] | select(.id==$id)) |= (
    .status = "cancelled" |
    .completed_at = $now |
    .updated_at = $now
  ) | .updated_at = $now' \
  "$QUEUE")

echo "$UPDATED" > "$QUEUE"
echo "Cancelled: $TASK_ID"

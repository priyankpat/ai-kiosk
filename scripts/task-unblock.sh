#!/usr/bin/env bash
# Move a blocked task back to pending.
# Usage: task-unblock.sh <task_id> ["note"]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

TASK_ID="${1:-}"
NOTE="${2:-}"

[[ -z "$TASK_ID" ]] && { echo "Usage: task-unblock.sh <task_id> [\"note\"]" >&2; exit 1; }

STATUS=$(jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .status' "$QUEUE")
[[ -z "$STATUS" ]] && { echo "ERROR: Task '$TASK_ID' not found" >&2; exit 1; }
[[ "$STATUS" != "blocked" ]] && { echo "ERROR: Task is '$STATUS', not blocked" >&2; exit 1; }

NOW=$(now_iso)

UPDATED=$(jq \
  --arg id "$TASK_ID" \
  --arg now "$NOW" \
  --arg note "$NOTE" \
  '(.tasks[] | select(.id==$id)) |= (
    .status = "pending" |
    .assigned_to = null |
    .claimed_at = null |
    .updated_at = $now |
    if $note != "" then .metadata.unblock_note = $note else . end
  ) | .updated_at = $now' \
  "$QUEUE")

echo "$UPDATED" > "$QUEUE"
echo "Unblocked: $TASK_ID → pending"

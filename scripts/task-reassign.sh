#!/usr/bin/env bash
# Reassign an in-progress task to a different agent (dead agent recovery).
# Usage: task-reassign.sh <task_id> <new_agent_id>
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

TASK_ID="${1:-}"
NEW_AGENT="${2:-}"

[[ -z "$TASK_ID" || -z "$NEW_AGENT" ]] && {
  echo "Usage: task-reassign.sh <task_id> <new_agent_id>" >&2; exit 1
}

STATUS=$(jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .status' "$QUEUE")
[[ -z "$STATUS" ]] && { echo "ERROR: Task '$TASK_ID' not found" >&2; exit 1; }
[[ "$STATUS" != "in_progress" ]] && {
  echo "ERROR: Task is '$STATUS'; only in_progress tasks can be reassigned" >&2; exit 1
}

OLD_AGENT=$(jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .assigned_to // ""' "$QUEUE")
NOW=$(now_iso)

# Update queue: change assigned_to, reset claimed_at
QUEUE_UPDATED=$(jq \
  --arg id "$TASK_ID" \
  --arg agent "$NEW_AGENT" \
  --arg now "$NOW" \
  '(.tasks[] | select(.id==$id)) |= (
    .assigned_to = $agent |
    .claimed_at  = $now |
    .updated_at  = $now
  ) | .updated_at = $now' \
  "$QUEUE")
echo "$QUEUE_UPDATED" > "$QUEUE"

# Clear current_task from old agent in registry (if still present)
if [[ -n "$OLD_AGENT" ]]; then
  OLD_EXISTS=$(jq -r --arg id "$OLD_AGENT" '.agents[] | select(.agent_id==$id) | .agent_id' "$REGISTRY")
  if [[ -n "$OLD_EXISTS" ]]; then
    REG_UPDATED=$(jq \
      --arg id "$OLD_AGENT" \
      --arg now "$NOW" \
      '(.agents[] | select(.agent_id==$id)) |= (
        .current_task = null |
        .status = "idle" |
        .updated_at = $now
      ) | .updated_at = $now' \
      "$REGISTRY")
    echo "$REG_UPDATED" > "$REGISTRY"
  fi
fi

# Set current_task on new agent in registry (if registered)
NEW_EXISTS=$(jq -r --arg id "$NEW_AGENT" '.agents[] | select(.agent_id==$id) | .agent_id' "$REGISTRY")
if [[ -n "$NEW_EXISTS" ]]; then
  REG_UPDATED=$(jq \
    --arg id "$NEW_AGENT" \
    --arg task "$TASK_ID" \
    --arg now "$NOW" \
    '(.agents[] | select(.agent_id==$id)) |= (
      .current_task = $task |
      .status = "working" |
      .updated_at = $now
    ) | .updated_at = $now' \
    "$REGISTRY")
  echo "$REG_UPDATED" > "$REGISTRY"
else
  echo "Warning: '$NEW_AGENT' not in registry — run /agent-register first" >&2
fi

echo "Reassigned: $TASK_ID  $OLD_AGENT → $NEW_AGENT"

#!/usr/bin/env bash
# Register an agent in the registry.
# Usage: agent-register.sh <agent_id> <role> [tmux_session] [tmux_window]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

AGENT_ID="${1:?Usage: agent-register.sh <agent_id> <role> [tmux_session] [tmux_window]}"
ROLE="${2:-$AGENT_ROLE}"
SESSION="${3:-$TMUX_SESSION}"
WINDOW="${4:-$TMUX_WINDOW}"
NOW=$(now_iso)

# Build new agent entry
NEW_AGENT=$(jq -n \
  --arg id "$AGENT_ID" \
  --arg role "$ROLE" \
  --arg session "$SESSION" \
  --arg window "$WINDOW" \
  --arg now "$NOW" \
  '{
    agent_id: $id,
    role: $role,
    status: "idle",
    current_task: null,
    locked_files: [],
    registered_at: $now,
    last_heartbeat: $now,
    tmux_session: $session,
    tmux_window: $window
  }')

# Remove any stale entry for this agent_id, then append
UPDATED=$(jq \
  --arg id "$AGENT_ID" \
  --arg now "$NOW" \
  --argjson agent "$NEW_AGENT" \
  '.agents = ([.agents[] | select(.agent_id != $id)] + [$agent]) | .updated_at = $now' \
  "$REGISTRY")

echo "$UPDATED" > "$REGISTRY"
echo "Registered: $AGENT_ID (role=$ROLE)"

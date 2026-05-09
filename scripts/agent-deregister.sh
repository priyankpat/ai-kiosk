#!/usr/bin/env bash
# Deregister an agent and release all its locks.
# Usage: agent-deregister.sh <agent_id>
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

AGENT_ID="${1:?Usage: agent-deregister.sh <agent_id>}"
NOW=$(now_iso)

# Release any locks held by this agent
for lockfile in "${LOCKS_DIR}"/*.lock; do
  [[ -f "$lockfile" ]] || continue
  HOLDER=$(jq -r '.agent_id' "$lockfile" 2>/dev/null)
  if [[ "$HOLDER" == "$AGENT_ID" ]]; then
    rm -f "$lockfile"
    echo "Released lock: $(basename "$lockfile")"
  fi
done

# Remove from registry
UPDATED=$(jq \
  --arg id "$AGENT_ID" \
  --arg now "$NOW" \
  '.agents = [.agents[] | select(.agent_id != $id)] | .updated_at = $now' \
  "$REGISTRY")

echo "$UPDATED" > "$REGISTRY"
echo "Deregistered: $AGENT_ID"

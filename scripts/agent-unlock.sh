#!/usr/bin/env bash
# Release a file lock held by this agent.
# Usage: agent-unlock.sh <resource> <agent_id>
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

RESOURCE="${1:?Usage: agent-unlock.sh <resource> <agent_id>}"
AGENT_ID="${2:?}"
NOW=$(now_iso)

LOCKFILE="${LOCKS_DIR}/$(lock_filename "$RESOURCE")"

if [[ ! -f "$LOCKFILE" ]]; then
  echo "INFO: No lock found for '$RESOURCE' (already released)"
  exit 0
fi

HOLDER=$(jq -r '.agent_id' "$LOCKFILE" 2>/dev/null || echo "unknown")
if [[ "$HOLDER" != "$AGENT_ID" ]]; then
  echo "WARN: Lock on '$RESOURCE' is held by $HOLDER, not $AGENT_ID — skipping" >&2
  exit 1
fi

rm -f "$LOCKFILE"

# Update registry: remove from locked_files
REGISTRY_UPDATED=$(jq \
  --arg id "$AGENT_ID" \
  --arg res "$RESOURCE" \
  --arg now "$NOW" \
  '.agents |= map(if .agent_id == $id then .locked_files = [.locked_files[] | select(. != $res)] else . end) | .updated_at = $now' \
  "$REGISTRY")
echo "$REGISTRY_UPDATED" > "$REGISTRY"
echo "Released lock: '$RESOURCE'"

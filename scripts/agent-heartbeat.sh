#!/usr/bin/env bash
# Update heartbeat timestamp and reap dead agents.
# Usage: agent-heartbeat.sh <agent_id>
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

AGENT_ID="${1:?Usage: agent-heartbeat.sh <agent_id>}"
NOW=$(now_iso)
NOW_EPOCH=$(date +%s)

# Update heartbeat for this agent
UPDATED=$(jq \
  --arg id "$AGENT_ID" \
  --arg now "$NOW" \
  '.agents |= map(if .agent_id == $id then .last_heartbeat = $now else . end) | .updated_at = $now' \
  "$REGISTRY")
echo "$UPDATED" > "$REGISTRY"

# Reap agents whose heartbeat is expired
DEAD_AGENTS=$(jq -r \
  --argjson timeout "$HEARTBEAT_TIMEOUT" \
  --argjson now "$NOW_EPOCH" \
  '.agents[] | select(
    .status != "dead" and
    ((.last_heartbeat | gsub("Z$";"") | strptime("%Y-%m-%dT%H:%M:%S") | mktime) < ($now - $timeout))
  ) | .agent_id' \
  "$REGISTRY" 2>/dev/null || true)

for dead_id in $DEAD_AGENTS; do
  echo "WARN: Agent $dead_id has not sent a heartbeat in ${HEARTBEAT_TIMEOUT}s — marking dead"

  # Release locks
  for lockfile in "${LOCKS_DIR}"/*.lock; do
    [[ -f "$lockfile" ]] || continue
    HOLDER=$(jq -r '.agent_id' "$lockfile" 2>/dev/null)
    if [[ "$HOLDER" == "$dead_id" ]]; then
      RESOURCE=$(jq -r '.resource' "$lockfile")
      TASK=$(jq -r '.task_id' "$lockfile")
      rm -f "$lockfile"
      echo "  Released lock on '$RESOURCE' (held for task $TASK)"
    fi
  done

  # Return its task to pending
  TASK_ID=$(jq -r --arg id "$dead_id" '.agents[] | select(.agent_id==$id) | .current_task' "$REGISTRY")
  if [[ -n "$TASK_ID" && "$TASK_ID" != "null" ]]; then
    QUEUE_UPDATED=$(jq \
      --arg tid "$TASK_ID" \
      --arg now "$NOW" \
      '(.tasks[] | select(.id == $tid)) |= (. + {status: "pending", assigned_to: null, claimed_at: null}) | .updated_at = $now' \
      "$QUEUE")
    echo "$QUEUE_UPDATED" > "$QUEUE"
    echo "  Requeued task $TASK_ID"
  fi

  # Mark agent dead
  REGISTRY_UPDATED=$(jq \
    --arg id "$dead_id" \
    --arg now "$NOW" \
    '.agents |= map(if .agent_id == $id then .status = "dead" else . end) | .updated_at = $now' \
    "$REGISTRY")
  echo "$REGISTRY_UPDATED" > "$REGISTRY"
done

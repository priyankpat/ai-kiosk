#!/usr/bin/env bash
# Acquire a file lock. Polls until acquired or timeout.
# Usage: agent-lock.sh <resource> <agent_id> <task_id>
# Exit: 0=acquired  1=held by other  2=timeout
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

RESOURCE="${1:?Usage: agent-lock.sh <resource> <agent_id> <task_id>}"
AGENT_ID="${2:?}"
TASK_ID="${3:?}"

LOCKFILE="${LOCKS_DIR}/$(lock_filename "$RESOURCE")"
DEADLINE=$(( $(date +%s) + LOCK_TIMEOUT ))

while true; do
  NOW=$(now_iso)
  NOW_EPOCH=$(date +%s)

  # Check if lock file exists and is still valid
  if [[ -f "$LOCKFILE" ]]; then
    HOLDER=$(jq -r '.agent_id' "$LOCKFILE" 2>/dev/null || echo "unknown")
    EXPIRES=$(jq -r '.expires_at' "$LOCKFILE" 2>/dev/null || echo "")

    # Reap expired lock
    if [[ -n "$EXPIRES" ]]; then
      EXPIRES_EPOCH=$(date -d "$EXPIRES" +%s 2>/dev/null || echo 0)
      if (( NOW_EPOCH > EXPIRES_EPOCH )); then
        echo "INFO: Lock on '$RESOURCE' expired (was held by $HOLDER) — reaping"
        rm -f "$LOCKFILE"
        # fall through to acquire
      elif [[ "$HOLDER" == "$AGENT_ID" ]]; then
        echo "INFO: Already hold lock on '$RESOURCE'"
        exit 0
      else
        if (( NOW_EPOCH >= DEADLINE )); then
          echo "ERROR: Timeout waiting for lock on '$RESOURCE' (held by $HOLDER)" >&2
          exit 2
        fi
        echo "INFO: Waiting for lock on '$RESOURCE' (held by $HOLDER)..."
        sleep 5
        continue
      fi
    fi
  fi

  # Atomically acquire: write to temp then move (POSIX rename is atomic on same filesystem)
  TMPFILE="${LOCKFILE}.${AGENT_ID}.tmp"
  EXPIRES_AT=$(date -u -d "+${LOCK_TTL} seconds" +"%Y-%m-%dT%H:%M:%SZ" 2>/dev/null \
    || date -u -v "+${LOCK_TTL}S" +"%Y-%m-%dT%H:%M:%SZ" 2>/dev/null \
    || echo "$NOW")

  jq -n \
    --arg resource "$RESOURCE" \
    --arg agent "$AGENT_ID" \
    --arg task "$TASK_ID" \
    --arg acquired "$NOW" \
    --arg expires "$EXPIRES_AT" \
    '{resource:$resource, agent_id:$agent, task_id:$task, acquired_at:$acquired, expires_at:$expires}' \
    > "$TMPFILE"

  # mv is atomic on same filesystem — if another agent raced us, we'll see their file on next loop
  if mv -n "$TMPFILE" "$LOCKFILE" 2>/dev/null; then
    # Verify we actually own it
    ACTUAL_HOLDER=$(jq -r '.agent_id' "$LOCKFILE" 2>/dev/null || echo "")
    if [[ "$ACTUAL_HOLDER" == "$AGENT_ID" ]]; then
      # Update registry: add to locked_files
      REGISTRY_UPDATED=$(jq \
        --arg id "$AGENT_ID" \
        --arg res "$RESOURCE" \
        --arg now "$NOW" \
        '(.agents[] | select(.agent_id==$id) | .locked_files) += [$res] | .updated_at=$now' \
        "$REGISTRY")
      echo "$REGISTRY_UPDATED" > "$REGISTRY"
      echo "Acquired lock: '$RESOURCE'"
      rm -f "$TMPFILE"
      exit 0
    fi
  fi

  rm -f "$TMPFILE"

  if (( NOW_EPOCH >= DEADLINE )); then
    echo "ERROR: Timeout acquiring lock on '$RESOURCE'" >&2
    exit 2
  fi
  sleep 2
done

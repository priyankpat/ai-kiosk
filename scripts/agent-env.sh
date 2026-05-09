#!/usr/bin/env bash
# Shared environment — source this in every agent script
set -euo pipefail

export STATE_DIR="${STATE_DIR:-.agent-state}"
export LOCK_TTL="${LOCK_TTL:-300}"
export LOCK_TIMEOUT="${LOCK_TIMEOUT:-120}"
export HEARTBEAT_TIMEOUT="${HEARTBEAT_TIMEOUT:-90}"
export HEARTBEAT_INTERVAL="${HEARTBEAT_INTERVAL:-30}"
export AGENT_ROLE="${AGENT_ROLE:-engineer}"
export TMUX_SESSION="${TMUX_SESSION:-cortex-swarm}"
export TMUX_WINDOW="${TMUX_WINDOW:-0}"

# Generate stable agent ID for this shell session if not already set
if [[ -z "${AGENT_ID:-}" ]]; then
  export AGENT_ID="${AGENT_ROLE}-${TMUX_WINDOW}-$(date +%s)"
fi

REGISTRY="${STATE_DIR}/registry.json"
QUEUE="${STATE_DIR}/task-queue.json"
LOCKS_DIR="${STATE_DIR}/locks"
REPORTS_DIR="${STATE_DIR}/reports"

now_iso() { date -u +"%Y-%m-%dT%H:%M:%SZ"; }

lock_filename() {
  local resource="$1"
  echo "${resource//\//__}" | tr ':' '-' | sed 's/$/.lock/'
}

require_jq() {
  command -v jq >/dev/null 2>&1 || { echo "ERROR: jq is required. Install with: apt-get install jq"; exit 1; }
}

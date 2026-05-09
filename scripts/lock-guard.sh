#!/usr/bin/env bash
# PreToolUse hook: block Write/Edit if the agent doesn't hold the lock for the target file.
# Reads Claude hook JSON from stdin, writes {"decision":"block","reason":"..."} to stdout if blocking.
# Exit 0 = allow, exit 1 = block.

set -euo pipefail

block() {
  jq -n --arg reason "$1" '{"decision":"block","reason":$reason}'
  exit 1
}

# Require jq — without it the hook cannot parse or emit JSON safely
command -v jq >/dev/null 2>&1 || { echo "ERROR: lock-guard.sh requires jq" >&2; exit 1; }

# No AGENT_ID means we're not in a multi-agent session — allow all writes
[[ -z "${AGENT_ID:-}" ]] && exit 0

STATE_DIR="${STATE_DIR:-.agent-state}"
LOCKS_DIR="${STATE_DIR}/locks"

# Read stdin into a variable (hook payload is JSON)
INPUT=$(cat)

# Extract file_path from tool_input (handles both file_path and path keys)
FILE_PATH=$(printf '%s' "$INPUT" | jq -r '.tool_input.file_path // .tool_input.path // empty' 2>/dev/null || true)

# No file path in payload — allow
[[ -z "$FILE_PATH" ]] && exit 0

# Locks dir doesn't exist yet — allow (swarm not initialized)
[[ ! -d "$LOCKS_DIR" ]] && exit 0

# Derive lock filename: replace / with __ and : with - then append .lock
LOCK_FILENAME="${FILE_PATH//\//__}"
LOCK_FILENAME="${LOCK_FILENAME//:/-}.lock"
LOCK_FILE="${LOCKS_DIR}/${LOCK_FILENAME}"

[[ ! -f "$LOCK_FILE" ]] && block "No lock held for '${FILE_PATH}'. Acquire it first with /lock-acquire."

LOCK_AGENT=$(jq -r '.agent_id // empty' "$LOCK_FILE" 2>/dev/null || echo "")
LOCK_EXPIRES=$(jq -r '.expires_at // empty' "$LOCK_FILE" 2>/dev/null || echo "")

if [[ "$LOCK_AGENT" != "$AGENT_ID" ]]; then
  block "File '${FILE_PATH}' is locked by ${LOCK_AGENT}, not ${AGENT_ID}."
fi

if [[ -n "$LOCK_EXPIRES" ]]; then
  EXPIRES_EPOCH=$(date -d "$LOCK_EXPIRES" +%s 2>/dev/null || echo 0)
  NOW_EPOCH=$(date +%s)
  if (( NOW_EPOCH > EXPIRES_EPOCH )); then
    block "Lock on '${FILE_PATH}' has expired. Re-acquire with /lock-acquire."
  fi
fi

exit 0

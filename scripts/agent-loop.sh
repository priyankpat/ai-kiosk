#!/usr/bin/env bash
# Continuous agent work loop — claim tasks and hand off to Claude Code.
# Must be run after agent-register.sh has set AGENT_ID.
# Usage: agent-loop.sh [--max-tasks N] [--idle-sleep SECONDS]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

[[ -z "${AGENT_ID:-}" ]] && { echo "ERROR: AGENT_ID not set. Run agent-register.sh first." >&2; exit 1; }

MAX_TASKS=0  # 0 = unlimited
IDLE_SLEEP=30

while [[ $# -gt 0 ]]; do
  case "$1" in
    --max-tasks)   MAX_TASKS="$2";  shift 2 ;;
    --idle-sleep)  IDLE_SLEEP="$2"; shift 2 ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done
TASKS_DONE=0

# Trap: deregister on exit
cleanup() {
  echo ""
  echo "Agent $AGENT_ID exiting. Deregistering..."
  bash "${SCRIPT_DIR}/agent-deregister.sh" "$AGENT_ID" 2>/dev/null || true
}
trap cleanup EXIT INT TERM

echo "Agent $AGENT_ID starting loop (max_tasks=${MAX_TASKS:-unlimited})"

while true; do
  # Heartbeat
  bash "${SCRIPT_DIR}/agent-heartbeat.sh" "$AGENT_ID" >/dev/null

  # Claim next task
  TASK=$(bash "${SCRIPT_DIR}/task-claim.sh" "$AGENT_ID")

  if [[ -z "$TASK" ]]; then
    echo "[$(date +%H:%M:%S)] No tasks available. Sleeping ${IDLE_SLEEP}s..."
    sleep "$IDLE_SLEEP"
    continue
  fi

  TASK_ID=$(echo "$TASK" | jq -r '.id')
  TASK_DESC=$(echo "$TASK" | jq -r '.description')
  TASK_FILES=$(echo "$TASK" | jq -r '.files | join(" ")')
  TASK_TYPE=$(echo "$TASK" | jq -r '.type')

  echo ""
  echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
  echo "Claimed: $TASK_ID ($TASK_TYPE)"
  echo "Desc:    $TASK_DESC"
  echo "Files:   $TASK_FILES"
  echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"

  # Acquire locks on all task files
  LOCKED_FILES=()
  LOCK_FAILED=false
  for f in $TASK_FILES; do
    if bash "${SCRIPT_DIR}/agent-lock.sh" "$f" "$AGENT_ID" "$TASK_ID"; then
      LOCKED_FILES+=("$f")
    else
      echo "WARN: Could not lock '$f' — returning task to queue"
      LOCK_FAILED=true
      break
    fi
  done

  if $LOCK_FAILED; then
    # Release acquired locks
    for f in "${LOCKED_FILES[@]+"${LOCKED_FILES[@]}"}"; do
      bash "${SCRIPT_DIR}/agent-unlock.sh" "$f" "$AGENT_ID" 2>/dev/null || true
    done
    bash "${SCRIPT_DIR}/task-complete.sh" "$TASK_ID" "$AGENT_ID" --status blocked \
      --error "Could not acquire required file locks"
    continue
  fi

  # ── Hand off to Claude Code ────────────────────────────────────────────────
  # Build a prompt from the task. In practice you'd pipe this to `claude --print`
  # or invoke Claude Code programmatically.
  JIRA_CTX=""
  JIRA_ISSUE=$(echo "$TASK" | jq -r '.metadata.jira_issue // ""')
  JIRA_URL=$(echo "$TASK" | jq -r '.metadata.jira_url // ""')
  [[ -n "$JIRA_ISSUE" ]] && JIRA_CTX="Jira: $JIRA_ISSUE ($JIRA_URL)"

  PROMPT="You are agent $AGENT_ID. Complete the following task.
Task ID: $TASK_ID
Type: $TASK_TYPE
${JIRA_CTX}

$TASK_DESC

Files to work on: $TASK_FILES

When done, call: bash ${SCRIPT_DIR}/task-complete.sh $TASK_ID $AGENT_ID --status completed --summary \"<brief summary>\" --files-modified $TASK_FILES"

  SAFE_TASK_ID="${TASK_ID//[^a-zA-Z0-9._-]/_}"
  PROMPT_FILE=$(mktemp "/tmp/agent-prompt-${SAFE_TASK_ID}-XXXXXX.txt")
  echo "$PROMPT" > "$PROMPT_FILE"
  echo ""
  echo "Prompt saved to $PROMPT_FILE"
  echo "Run: claude --print \"\$(cat $PROMPT_FILE)\""
  echo ""

  # Uncomment to run Claude Code non-interactively:
  # claude --print "$PROMPT"

  # For interactive use, pause and let the engineer drive Claude in this window.
  # The engineer calls task-complete.sh manually when done.

  (( TASKS_DONE++ ))
  [[ "$MAX_TASKS" -gt 0 && "$TASKS_DONE" -ge "$MAX_TASKS" ]] && break

  sleep 2
done

echo "Agent $AGENT_ID completed $TASKS_DONE task(s)."

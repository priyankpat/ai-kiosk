#!/usr/bin/env bash
# Launch a multi-agent tmux swarm.
# Usage: tmux-swarm.sh [--session NAME] [--agents N] [--role ROLE] [--project DIR]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"

SESSION="${TMUX_SESSION:-cortex-swarm}"
NUM_AGENTS=3
ROLE="${AGENT_ROLE:-engineer}"
PROJECT_DIR="${PWD}"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --session) SESSION="$2";     shift 2 ;;
    --agents)  NUM_AGENTS="$2";  shift 2 ;;
    --role)    ROLE="$2";        shift 2 ;;
    --project) PROJECT_DIR="$2"; shift 2 ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

command -v tmux >/dev/null 2>&1 || { echo "ERROR: tmux is required" >&2; exit 1; }

# Kill existing session with same name if present
tmux kill-session -t "$SESSION" 2>/dev/null || true

echo "Launching swarm: session=$SESSION agents=$NUM_AGENTS role=$ROLE project=$PROJECT_DIR"

# ── Window 0: Status dashboard ────────────────────────────────────────────────
tmux new-session -d -s "$SESSION" -n "status" -c "$PROJECT_DIR"
tmux send-keys -t "${SESSION}:status" \
  "watch -n 5 'bash ${SCRIPT_DIR}/agent-status.sh'" Enter

# ── Windows 1..N: Agent loops ─────────────────────────────────────────────────
for (( i=1; i<=NUM_AGENTS; i++ )); do
  WIN_NAME="agent-$(( i - 1 ))"
  tmux new-window -t "$SESSION" -n "$WIN_NAME" -c "$PROJECT_DIR"

  AGENT_CMD=$(cat <<EOF
export AGENT_ROLE="${ROLE}"
export TMUX_WINDOW="${WIN_NAME}"
export TMUX_SESSION="${SESSION}"
export STATE_DIR="${STATE_DIR}"
export AGENT_ID="${ROLE}-$(( i - 1 ))-\$(date +%s)"
bash ${SCRIPT_DIR}/agent-register.sh "\$AGENT_ID" "${ROLE}" "${SESSION}" "${WIN_NAME}"
echo ""
echo "Agent \$AGENT_ID ready. Run task-claim or agent-loop to start work."
echo "  bash ${SCRIPT_DIR}/agent-loop.sh"
EOF
)
  tmux send-keys -t "${SESSION}:${WIN_NAME}" "$AGENT_CMD" Enter
done

# ── Select status window ───────────────────────────────────────────────────────
tmux select-window -t "${SESSION}:status"

echo ""
echo "Swarm launched. Attach with:"
echo "  tmux attach -t ${SESSION}"
echo ""
echo "Windows:"
echo "  0: status dashboard (auto-refreshes every 5s)"
for (( i=1; i<=NUM_AGENTS; i++ )); do
  echo "  ${i}: agent-$(( i - 1 )) (${ROLE})"
done

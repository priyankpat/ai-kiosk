#!/usr/bin/env bash
# Initialize this framework in a target project directory.
# Usage: agent-init-project.sh [--overlay] [--target DIR]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
FRAMEWORK_DIR="$(dirname "$SCRIPT_DIR")"

OVERLAY=false
TARGET="${PWD}"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --overlay) OVERLAY=true; shift ;;
    --target)  TARGET="$2"; shift 2 ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

echo "Initializing agentic framework in: $TARGET"

# Create state directories
mkdir -p "${TARGET}/.agent-state/locks"
mkdir -p "${TARGET}/.agent-state/reports"
mkdir -p "${TARGET}/scripts"
mkdir -p "${TARGET}/schemas"

# Copy scripts
cp "${SCRIPT_DIR}"/*.sh "${TARGET}/scripts/"
chmod +x "${TARGET}/scripts/"*.sh

# Copy schemas (optional — only if present in the skill directory)
if compgen -G "${FRAMEWORK_DIR}/schemas/"*.json >/dev/null 2>&1; then
  cp "${FRAMEWORK_DIR}/schemas/"*.json "${TARGET}/schemas/"
fi

# Initialize state files (don't overwrite existing)
QUEUE="${TARGET}/.agent-state/task-queue.json"
REGISTRY="${TARGET}/.agent-state/registry.json"
NOW=$(date -u +"%Y-%m-%dT%H:%M:%SZ")

[[ -f "$QUEUE" ]]    || echo '{"version":"1.0","updated_at":"'"$NOW"'","tasks":[]}' > "$QUEUE"
[[ -f "$REGISTRY" ]] || echo '{"version":"1.0","updated_at":"'"$NOW"'","agents":[]}' > "$REGISTRY"

# Add .gitignore entries
GITIGNORE="${TARGET}/.gitignore"
IGNORE_BLOCK="
# Agentic framework — runtime state (never commit)
.agent-state/locks/
.agent-state/registry.json
.agent-state/reports/
/tmp/agent-prompt-*.txt
"

if [[ -f "$GITIGNORE" ]]; then
  if ! grep -q "agent-state/locks" "$GITIGNORE"; then
    echo "$IGNORE_BLOCK" >> "$GITIGNORE"
    echo "Updated .gitignore"
  fi
else
  echo "$IGNORE_BLOCK" > "$GITIGNORE"
  echo "Created .gitignore"
fi

# Copy CLAUDE.md only if it exists in the framework and isn't already present
if [[ -f "${FRAMEWORK_DIR}/CLAUDE.md" ]]; then
  if ! $OVERLAY || [[ ! -f "${TARGET}/CLAUDE.md" ]]; then
    cp "${FRAMEWORK_DIR}/CLAUDE.md" "${TARGET}/CLAUDE.md"
    echo "Copied CLAUDE.md"
  fi
fi

echo ""
echo "Framework initialized. Quick start:"
echo ""
echo "  # Launch 3-agent tmux swarm"
echo "  bash scripts/tmux-swarm.sh --session my-swarm --agents 3"
echo ""
echo "  # Enqueue a task"
echo "  bash scripts/task-enqueue.sh --id task-001 --description 'Build X' --files src/x.js"
echo ""
echo "  # Check status"
echo "  bash scripts/agent-status.sh"

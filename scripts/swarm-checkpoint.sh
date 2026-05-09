#!/usr/bin/env bash
# Snapshot full swarm state (registry, queue, locks) to a timestamped archive.
# Usage: swarm-checkpoint.sh [--output <path>] [--restore <archive>]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

MODE="save"
OUTPUT=""
RESTORE_FILE=""

while [[ $# -gt 0 ]]; do
  case "$1" in
    --output)  OUTPUT="$2";       shift 2 ;;
    --restore) RESTORE_FILE="$2"; MODE="restore"; shift 2 ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

CHECKPOINT_DIR="${STATE_DIR}/checkpoints"

if [[ "$MODE" == "restore" ]]; then
  [[ -f "$RESTORE_FILE" ]] || { echo "ERROR: Archive not found: $RESTORE_FILE" >&2; exit 1; }
  echo "Restoring from: $RESTORE_FILE"
  tar -xzf "$RESTORE_FILE" -C "$(dirname "$STATE_DIR")"
  echo "Restored. Run /swarm-status to verify."
  exit 0
fi

# ── Save ──────────────────────────────────────────────────────────────────────
mkdir -p "$CHECKPOINT_DIR"
TIMESTAMP=$(date -u +"%Y%m%dT%H%M%SZ")
[[ -z "$OUTPUT" ]] && OUTPUT="${CHECKPOINT_DIR}/checkpoint-${TIMESTAMP}.tar.gz"

# Summarise what we're snapshotting
AGENT_COUNT=$( jq '[.agents[] | select(.status != "dead")] | length' "$REGISTRY")
TASK_COUNT=$(  jq '[.tasks[]  | select(.status == "pending" or .status == "in_progress")] | length' "$QUEUE")
LOCK_COUNT=$(  find "$LOCKS_DIR" -name '*.lock' 2>/dev/null | wc -l)

tar -czf "$OUTPUT" -C "$(dirname "$STATE_DIR")" "$(basename "$STATE_DIR")"

echo "Checkpoint saved: $OUTPUT"
echo "  agents (live): $AGENT_COUNT"
echo "  tasks (active): $TASK_COUNT"
echo "  locks: $LOCK_COUNT"
echo ""
echo "Restore with: bash \"${SCRIPT_DIR}/swarm-checkpoint.sh\" --restore \"$OUTPUT\""

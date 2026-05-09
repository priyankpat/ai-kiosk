#!/usr/bin/env bash
# Reset stale swarm state: reap dead agents, remove expired locks, reset failed tasks.
# Usage: swarm-reset.sh [--agents] [--locks] [--tasks] [--all] [--dry-run]
# With no flags, resets everything (equivalent to --all).
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

DO_AGENTS=false
DO_LOCKS=false
DO_TASKS=false
DRY_RUN=false

if [[ $# -eq 0 ]]; then
  DO_AGENTS=true; DO_LOCKS=true; DO_TASKS=true
fi

while [[ $# -gt 0 ]]; do
  case "$1" in
    --agents)  DO_AGENTS=true; shift ;;
    --locks)   DO_LOCKS=true;  shift ;;
    --tasks)   DO_TASKS=true;  shift ;;
    --all)     DO_AGENTS=true; DO_LOCKS=true; DO_TASKS=true; shift ;;
    --dry-run) DRY_RUN=true;   shift ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

NOW_EPOCH=$(date +%s)
NOW=$(now_iso)
CHANGED=0

# ── Agents ────────────────────────────────────────────────────────────────────
if $DO_AGENTS; then
  DEAD=$(jq '[.agents[] | select(.status=="dead")] | length' "$REGISTRY")
  echo "Agents: $DEAD dead entries"
  if [[ "$DEAD" -gt 0 ]]; then
    if ! $DRY_RUN; then
      UPDATED=$(jq --arg now "$NOW" \
        '.agents = [.agents[] | select(.status != "dead")] | .updated_at = $now' \
        "$REGISTRY")
      echo "$UPDATED" > "$REGISTRY"
    fi
    (( CHANGED++ )) || true
  fi
fi

# ── Locks ─────────────────────────────────────────────────────────────────────
if $DO_LOCKS; then
  REMOVED=0
  for lockfile in "${LOCKS_DIR}"/*.lock; do
    [[ -f "$lockfile" ]] || continue
    EXPIRES=$(jq -r '.expires_at' "$lockfile" 2>/dev/null || echo "")
    if [[ -n "$EXPIRES" ]]; then
      EXP_EPOCH=$(date -d "$EXPIRES" +%s 2>/dev/null || echo 0)
      if (( EXP_EPOCH <= NOW_EPOCH )); then
        RESOURCE=$(jq -r '.resource' "$lockfile")
        echo "Locks: removing expired lock on '$RESOURCE'"
        $DRY_RUN || rm -f "$lockfile"
        (( REMOVED++ )) || true
      fi
    fi
  done
  [[ "$REMOVED" -eq 0 ]] && echo "Locks: none expired"
  (( REMOVED > 0 )) && (( CHANGED++ )) || true
fi

# ── Tasks ─────────────────────────────────────────────────────────────────────
if $DO_TASKS; then
  FAILED=$(jq '[.tasks[] | select(.status=="failed")] | length' "$QUEUE")
  echo "Tasks: $FAILED failed tasks → reset to pending"
  if [[ "$FAILED" -gt 0 ]]; then
    if ! $DRY_RUN; then
      UPDATED=$(jq --arg now "$NOW" \
        '(.tasks[] | select(.status=="failed")) |= (
          .status = "pending" |
          .assigned_to = null |
          .claimed_at = null |
          .updated_at = $now
        ) | .updated_at = $now' \
        "$QUEUE")
      echo "$UPDATED" > "$QUEUE"
    fi
    (( CHANGED++ )) || true
  fi
fi

$DRY_RUN && echo "(dry-run: no changes written)" || echo "Reset complete ($CHANGED state file(s) updated)"

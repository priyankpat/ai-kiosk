#!/usr/bin/env bash
# Print a live status dashboard of all agents, queue, and locks.
# Usage: agent-status.sh [--reports] [--summary] [--json]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

SHOW_REPORTS=false
SUMMARY_ONLY=false
JSON_OUTPUT=false

while [[ $# -gt 0 ]]; do
  case "$1" in
    --reports) SHOW_REPORTS=true; shift ;;
    --summary) SUMMARY_ONLY=true; shift ;;
    --json)    JSON_OUTPUT=true;  shift ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

NOW_EPOCH=$(date +%s)
TIMESTAMP=$(date -u +"%Y-%m-%d %H:%M:%S UTC")

# ── Counts ────────────────────────────────────────────────────────────────────
Q_PENDING=$(jq '[.tasks[] | select(.status=="pending")]    | length' "$QUEUE")
Q_INPROG=$( jq '[.tasks[] | select(.status=="in_progress")]| length' "$QUEUE")
Q_DONE=$(   jq '[.tasks[] | select(.status=="completed")]  | length' "$QUEUE")
Q_BLOCKED=$(jq '[.tasks[] | select(.status=="blocked")]    | length' "$QUEUE")
Q_FAILED=$( jq '[.tasks[] | select(.status=="failed")]     | length' "$QUEUE")

A_TOTAL=$(  jq '[.agents[] | select(.status != "dead")]    | length' "$REGISTRY")
A_WORKING=$(jq '[.agents[] | select(.status=="working")]   | length' "$REGISTRY")
A_IDLE=$(   jq '[.agents[] | select(.status=="idle")]      | length' "$REGISTRY")

if $JSON_OUTPUT; then
  jq -n \
    --argjson agents "$(jq '.agents' "$REGISTRY")" \
    --argjson tasks  "$(jq '.tasks'  "$QUEUE")" \
    --arg timestamp "$TIMESTAMP" \
    '{timestamp:$timestamp, agents:$agents, tasks:$tasks}'
  exit 0
fi

if $SUMMARY_ONLY; then
  echo "=== SWARM SUMMARY [$TIMESTAMP] ==="
  echo "Agents: ${A_TOTAL} total (${A_WORKING} working, ${A_IDLE} idle)"
  echo "Queue:  pending=${Q_PENDING} in_progress=${Q_INPROG} completed=${Q_DONE} blocked=${Q_BLOCKED} failed=${Q_FAILED}"
  exit 0
fi

echo ""
echo "=== CORTEX SWARM STATUS [$TIMESTAMP] ==="
echo ""

# ── Agents ────────────────────────────────────────────────────────────────────
echo "AGENTS (${A_TOTAL} registered)"
jq -r '.agents[] | select(.status != "dead") |
  "  \(.agent_id | .[0:28] | . + (" " * (28 - length)))  \(.status | ascii_upcase | .[0:10] | . + (" " * (10 - length)))  \(.current_task // "—" | .[0:24])  locks: \(.locked_files | join(", ") | if length > 40 then .[0:37]+"..." else . end)"' \
  "$REGISTRY"
echo ""

# ── Queue ─────────────────────────────────────────────────────────────────────
echo "QUEUE"
echo "  pending: ${Q_PENDING}  in_progress: ${Q_INPROG}  completed: ${Q_DONE}  blocked: ${Q_BLOCKED}  failed: ${Q_FAILED}"
echo ""

# ── Active Locks ──────────────────────────────────────────────────────────────
LOCK_COUNT=0
LOCK_LINES=""
for lockfile in "${LOCKS_DIR}"/*.lock; do
  [[ -f "$lockfile" ]] || continue
  RESOURCE=$(jq -r '.resource'  "$lockfile" 2>/dev/null || echo "?")
  HOLDER=$(  jq -r '.agent_id' "$lockfile" 2>/dev/null || echo "?")
  EXPIRES=$( jq -r '.expires_at' "$lockfile" 2>/dev/null || echo "")
  REMAINING="?"
  if [[ -n "$EXPIRES" ]]; then
    EXP_EPOCH=$(date -d "$EXPIRES" +%s 2>/dev/null || echo 0)
    SECS=$(( EXP_EPOCH - NOW_EPOCH ))
    if (( SECS > 0 )); then
      REMAINING="${SECS}s"
    else
      REMAINING="EXPIRED"
    fi
  fi
  LOCK_LINES+=$(printf "  %-40s → %-20s (expires in %s)\n" "$RESOURCE" "$HOLDER" "$REMAINING")
  (( LOCK_COUNT++ ))
done

echo "LOCKS (${LOCK_COUNT} active)"
[[ -n "$LOCK_LINES" ]] && echo "$LOCK_LINES"
echo ""

# ── Recent Completions ────────────────────────────────────────────────────────
echo "RECENT COMPLETIONS"
RECENT=$(ls -t "${REPORTS_DIR}"/*.json 2>/dev/null | head -5 || true)
if [[ -z "$RECENT" ]]; then
  echo "  (none yet)"
else
  for report in $RECENT; do
    RTASK=$(   jq -r '.task_id'          "$report")
    RAGENT=$(  jq -r '.agent_id'         "$report" | cut -c1-16)
    RSTATUS=$( jq -r '.status'           "$report")
    RDUR=$(    jq -r '.duration_seconds' "$report")
    RSUMMARY=$(jq -r '.summary // ""'    "$report" | cut -c1-40)
    MARK="✓"; [[ "$RSTATUS" != "completed" ]] && MARK="✗"
    printf "  %-24s  %-16s  %5ss  %s %s\n" "$RTASK" "$RAGENT" "$RDUR" "$MARK" "$RSUMMARY"
  done
fi
echo ""

if $SHOW_REPORTS; then
  echo "ALL REPORTS"
  for report in "${REPORTS_DIR}"/*.json; do
    [[ -f "$report" ]] || continue
    jq '.' "$report"
    echo "---"
  done
fi

#!/usr/bin/env bash
# List all currently held locks with holder, resource, and time remaining.
# Usage: lock-list.sh [--expired] [--json]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

EXPIRED_ONLY=false
JSON_OUTPUT=false

while [[ $# -gt 0 ]]; do
  case "$1" in
    --expired) EXPIRED_ONLY=true; shift ;;
    --json)    JSON_OUTPUT=true;  shift ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

NOW_EPOCH=$(date +%s)
LOCKS=()

for lockfile in "${LOCKS_DIR}"/*.lock; do
  [[ -f "$lockfile" ]] || continue
  RESOURCE=$(jq -r '.resource'   "$lockfile" 2>/dev/null || echo "?")
  HOLDER=$(  jq -r '.agent_id'  "$lockfile" 2>/dev/null || echo "?")
  TASK=$(    jq -r '.task_id'   "$lockfile" 2>/dev/null || echo "?")
  EXPIRES=$( jq -r '.expires_at' "$lockfile" 2>/dev/null || echo "")
  REMAINING="unknown"
  EXPIRED=false
  if [[ -n "$EXPIRES" ]]; then
    EXP_EPOCH=$(date -d "$EXPIRES" +%s 2>/dev/null || echo 0)
    SECS=$(( EXP_EPOCH - NOW_EPOCH ))
    if (( SECS > 0 )); then
      REMAINING="${SECS}s"
    else
      REMAINING="EXPIRED"
      EXPIRED=true
    fi
  fi
  $EXPIRED_ONLY && ! $EXPIRED && continue
  LOCKS+=("$(jq -n \
    --arg resource "$RESOURCE" \
    --arg holder "$HOLDER" \
    --arg task "$TASK" \
    --arg expires "$EXPIRES" \
    --arg remaining "$REMAINING" \
    --argjson expired "$EXPIRED" \
    '{resource:$resource,holder:$holder,task:$task,expires_at:$expires,remaining:$remaining,expired:$expired}')")
done

COUNT=${#LOCKS[@]}

if $JSON_OUTPUT; then
  printf '%s\n' "${LOCKS[@]+"${LOCKS[@]}"}" | jq -s '.'
  exit 0
fi

echo "LOCKS ($COUNT active)"
if [[ "$COUNT" -eq 0 ]]; then
  echo "  (none)"
  exit 0
fi

printf "  %-38s  %-22s  %-16s  %s\n" "RESOURCE" "HOLDER" "TASK" "REMAINING"
for entry in "${LOCKS[@]+"${LOCKS[@]}"}"; do
  RES=$(  echo "$entry" | jq -r '.resource'  | cut -c1-38)
  HOL=$(  echo "$entry" | jq -r '.holder'    | cut -c1-22)
  TSK=$(  echo "$entry" | jq -r '.task'      | cut -c1-16)
  REM=$(  echo "$entry" | jq -r '.remaining')
  printf "  %-38s  %-22s  %-16s  %s\n" "$RES" "$HOL" "$TSK" "$REM"
done

#!/usr/bin/env bash
# List live agents with role, status, and current task.
# Usage: agent-list.sh [--all] [--json]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

JSON_OUTPUT=false
SHOW_ALL=false

while [[ $# -gt 0 ]]; do
  case "$1" in
    --json) JSON_OUTPUT=true; shift ;;
    --all)  SHOW_ALL=true;    shift ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

if $SHOW_ALL; then
  FILTER='.agents[]'
else
  FILTER='.agents[] | select(.status != "dead")'
fi

if $JSON_OUTPUT; then
  jq "[${FILTER}]" "$REGISTRY"
  exit 0
fi

COUNT=$(jq "[${FILTER}] | length" "$REGISTRY")
echo "AGENTS ($COUNT live)"
jq -r "${FILTER} |
  \"  \" + (.agent_id | .[0:24] | . + (\" \" * (24 - length))) +
  \"  \" + (.role // \"engineer\" | .[0:12] | . + (\" \" * (12 - length))) +
  \"  \" + (.status | ascii_upcase | .[0:10] | . + (\" \" * (10 - length))) +
  \"  \" + (.current_task // \"—\")" \
  "$REGISTRY"

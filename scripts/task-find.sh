#!/usr/bin/env bash
# Search tasks by keyword across id and description.
# Usage: task-find.sh <keyword> [--status <status>] [--type <type>] [--json]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

KEYWORD=""
STATUS_FILTER=""
TYPE_FILTER=""
JSON_OUTPUT=false

while [[ $# -gt 0 ]]; do
  case "$1" in
    --status) STATUS_FILTER="$2"; shift 2 ;;
    --type)   TYPE_FILTER="$2";   shift 2 ;;
    --json)   JSON_OUTPUT=true;   shift ;;
    -*) echo "Unknown option: $1" >&2; exit 1 ;;
    *)  KEYWORD="$1"; shift ;;
  esac
done

[[ -z "$KEYWORD" ]] && { echo "Usage: task-find.sh <keyword> [--status S] [--type T] [--json]" >&2; exit 1; }

RESULTS=$(jq \
  --arg kw "$KEYWORD" \
  --arg status "$STATUS_FILTER" \
  --arg type "$TYPE_FILTER" \
  '[.tasks[]
    | select(
        (.id | ascii_downcase | contains($kw | ascii_downcase)) or
        (.description | ascii_downcase | contains($kw | ascii_downcase))
      )
    | select(if $status != "" then .status == $status else true end)
    | select(if $type   != "" then .type   == $type   else true end)
  ]' \
  "$QUEUE")

COUNT=$(echo "$RESULTS" | jq 'length')

if $JSON_OUTPUT; then
  echo "$RESULTS"
  exit 0
fi

echo "Found $COUNT task(s) matching '$KEYWORD'"
if [[ "$COUNT" -eq 0 ]]; then exit 0; fi

echo "$RESULTS" | jq -r '.[] |
  "  [\(.status | ascii_upcase | .[0:11])]  \(.id | .[0:24] | . + (" " * (24 - length)))  [\(.priority)/\(.type)]  \(.description | .[0:60])"'

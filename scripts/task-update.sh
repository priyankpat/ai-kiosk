#!/usr/bin/env bash
# Update fields on a pending or blocked task.
# Usage: task-update.sh --id <id> [--description <desc>] [--priority P] [--type T]
#                       [--files f1 f2 ...] [--depends-on t1 t2 ...]
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

TASK_ID=""
DESCRIPTION=""
PRIORITY=""
TYPE=""
FILES_JSON="null"
DEPS_JSON="null"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --id)          TASK_ID="$2";      shift 2 ;;
    --description) DESCRIPTION="$2"; shift 2 ;;
    --priority)    PRIORITY="$2";     shift 2 ;;
    --type)        TYPE="$2";         shift 2 ;;
    --files)
      shift; _files=()
      while [[ $# -gt 0 && "$1" != --* ]]; do _files+=("$1"); shift; done
      FILES_JSON=$(printf '%s\n' "${_files[@]+"${_files[@]}"}" | jq -R . | jq -s .) ;;
    --depends-on)
      shift; _deps=()
      while [[ $# -gt 0 && "$1" != --* ]]; do _deps+=("$1"); shift; done
      DEPS_JSON=$(printf '%s\n' "${_deps[@]+"${_deps[@]}"}" | jq -R . | jq -s .) ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

[[ -z "$TASK_ID" ]] && { echo "ERROR: --id is required" >&2; exit 1; }

STATUS=$(jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .status // empty' "$QUEUE")
[[ -z "$STATUS" ]] && { echo "ERROR: Task '$TASK_ID' not found" >&2; exit 1; }
case "$STATUS" in
  in_progress)             echo "ERROR: Cannot update in-progress task" >&2; exit 1 ;;
  completed|failed|cancelled) echo "ERROR: Task is already $STATUS" >&2; exit 1 ;;
esac

NOW=$(now_iso)

UPDATED=$(jq \
  --arg id "$TASK_ID" \
  --arg now "$NOW" \
  --arg desc "$DESCRIPTION" \
  --arg priority "$PRIORITY" \
  --arg type "$TYPE" \
  --argjson files "$FILES_JSON" \
  --argjson deps "$DEPS_JSON" \
  '(.tasks[] | select(.id==$id)) |= (
    .updated_at = $now |
    if $desc     != "" then .description = $desc     else . end |
    if $priority != "" then .priority    = $priority  else . end |
    if $type     != "" then .type        = $type      else . end |
    if $files    != null then .files      = $files    else . end |
    if $deps     != null then .depends_on = $deps     else . end
  ) | .updated_at = $now' \
  "$QUEUE")

echo "$UPDATED" > "$QUEUE"
echo "Updated: $TASK_ID"

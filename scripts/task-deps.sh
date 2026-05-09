#!/usr/bin/env bash
# Show dependency relationships for a task: what it depends on and what depends on it.
# Usage: task-deps.sh <task_id>
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

TASK_ID="${1:-}"
[[ -z "$TASK_ID" ]] && { echo "Usage: task-deps.sh <task_id>" >&2; exit 1; }

TASK=$(jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id)' "$QUEUE")
[[ -z "$TASK" ]] && { echo "ERROR: Task '$TASK_ID' not found" >&2; exit 1; }

STATUS=$(   echo "$TASK" | jq -r '.status')
PRIORITY=$( echo "$TASK" | jq -r '.priority')
DESC=$(     echo "$TASK" | jq -r '.description | .[0:72]')

echo ""
echo "  $TASK_ID  [$STATUS / $PRIORITY]"
echo "  $DESC"
echo ""

# ── Upstream: what this task depends on ───────────────────────────────────────
DEPS=$(echo "$TASK" | jq -r '.depends_on[]?' 2>/dev/null || true)
DEP_COUNT=$(echo "$TASK" | jq '.depends_on | length')
echo "DEPENDS ON ($DEP_COUNT)"
if [[ "$DEP_COUNT" -eq 0 ]]; then
  echo "  (none)"
else
  for dep in $DEPS; do
    DEP_STATUS=$(jq -r --arg id "$dep" '.tasks[] | select(.id==$id) | .status // "not found"' "$QUEUE")
    DEP_DESC=$(  jq -r --arg id "$dep" '.tasks[] | select(.id==$id) | .description // "" | .[0:50]' "$QUEUE")
    printf "  %-28s  [%-12s]  %s\n" "$dep" "$DEP_STATUS" "$DEP_DESC"
  done
fi
echo ""

# ── Downstream: what depends on this task ─────────────────────────────────────
DEPENDENTS=$(jq -r --arg id "$TASK_ID" \
  '[.tasks[] | select(.depends_on | index($id) != null)]' "$QUEUE")
DEP_ON_COUNT=$(echo "$DEPENDENTS" | jq 'length')
echo "DEPENDED ON BY ($DEP_ON_COUNT)"
if [[ "$DEP_ON_COUNT" -eq 0 ]]; then
  echo "  (none)"
else
  echo "$DEPENDENTS" | jq -r '.[] |
    "  " + (.id | .[0:28] | . + (" " * (28 - length))) +
    "  [" + (.status | .[0:12]) + "]" +
    "  " + (.description | .[0:50])'
fi
echo ""

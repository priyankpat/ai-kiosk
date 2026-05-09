#!/usr/bin/env bash
# Atomically claim the highest-priority available task for an agent.
# Prints the full task JSON on stdout, or nothing if no tasks are available.
# Usage: task-claim.sh <agent_id>
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "${SCRIPT_DIR}/agent-env.sh"
require_jq

AGENT_ID="${1:?Usage: task-claim.sh <agent_id>}"
NOW=$(now_iso)

# Priority ordering: critical > high > medium > low
PRIORITY_ORDER='{"critical":0,"high":1,"medium":2,"low":3}'

# Get IDs of all completed tasks (for dependency checking)
COMPLETED_IDS=$(jq -r '[.tasks[] | select(.status=="completed") | .id]' "$QUEUE")

# Select candidate: pending, dependencies met, files not currently locked
CANDIDATE=$(jq -r \
  --argjson completed "$COMPLETED_IDS" \
  --argjson porder "$PRIORITY_ORDER" \
  '[.tasks[]
    | select(.status == "pending")
    | select((.depends_on // []) | all(. as $dep | $completed | index($dep) != null))
  ]
  | sort_by($porder[.priority] // 99)
  | first // empty' \
  "$QUEUE")

if [[ -z "$CANDIDATE" ]]; then
  exit 0
fi

TASK_ID=$(echo "$CANDIDATE" | jq -r '.id')

# Check that none of the task's files are currently locked by another agent
TASK_FILES=$(echo "$CANDIDATE" | jq -r '.files[]' 2>/dev/null || true)
for f in $TASK_FILES; do
  LOCKFILE="${LOCKS_DIR}/$(lock_filename "$f")"
  if [[ -f "$LOCKFILE" ]]; then
    HOLDER=$(jq -r '.agent_id' "$LOCKFILE" 2>/dev/null || echo "unknown")
    if [[ "$HOLDER" != "$AGENT_ID" ]]; then
      # Check if lock is expired
      EXPIRES_EPOCH=$(jq -r '.expires_at' "$LOCKFILE" | xargs -I{} date -d "{}" +%s 2>/dev/null || echo 0)
      NOW_EPOCH=$(date +%s)
      if (( NOW_EPOCH <= EXPIRES_EPOCH )); then
        echo "INFO: Skipping $TASK_ID — file '$f' locked by $HOLDER" >&2
        exit 0
      fi
    fi
  fi
done

# Atomically claim: update status and assigned_to
UPDATED=$(jq \
  --arg id "$TASK_ID" \
  --arg agent "$AGENT_ID" \
  --arg now "$NOW" \
  '(.tasks[] | select(.id == $id)) |= (. + {status: "in_progress", assigned_to: $agent, claimed_at: $now, updated_at: $now}) | .updated_at = $now' \
  "$QUEUE")

# Verify claim wasn't stolen by a racing agent
CLAIMANT=$(echo "$UPDATED" | jq -r --arg id "$TASK_ID" '.tasks[] | select(.id==$id) | .assigned_to')
if [[ "$CLAIMANT" != "$AGENT_ID" ]]; then
  echo "INFO: Race condition — task $TASK_ID claimed by $CLAIMANT" >&2
  exit 0
fi

flock -x "${QUEUE}.lock" bash -c "echo \"\$1\" > \"$QUEUE\"" _ "$UPDATED"

# Update registry: set current_task and status
REGISTRY_UPDATED=$(jq \
  --arg id "$AGENT_ID" \
  --arg task "$TASK_ID" \
  --arg now "$NOW" \
  '(.agents[] | select(.agent_id == $id)) |= (. + {current_task: $task, status: "working"}) | .updated_at = $now' \
  "$REGISTRY")
echo "$REGISTRY_UPDATED" > "$REGISTRY"

echo "$UPDATED" | jq --arg id "$TASK_ID" '.tasks[] | select(.id == $id)'

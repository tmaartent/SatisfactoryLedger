#!/usr/bin/env bash
# Takes the in-progress label off a finished spec and its tickets, so the session-start note stops listing them as started.
# worktree-setup.sh adds the label when a branch claims an issue; nothing else takes it off.
# Usage: scripts/agent/unclaim.sh <spec>
set -euo pipefail
spec=${1:?usage: unclaim.sh <spec>}
tickets=$(gh issue list --state all --limit 300 --search "$spec in:body" --json number,body \
  --jq ".[] | select(.body | test(\"## Parent\\\\s+#$spec\\\\b\")) | .number")
for n in $spec $tickets; do
  labels=$(gh issue view "$n" --json labels --jq '[.labels[].name] | join(",")')
  case ",$labels," in
    *,in-progress,*) gh issue edit "$n" --remove-label in-progress > /dev/null && echo "#$n unclaimed" ;;
  esac
done

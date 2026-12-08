#!/usr/bin/env bash
# Merges a ticket branch into the integration branch on origin, in a throwaway worktree, and pushes it.
# Fast-forward when it can, else a merge commit. On a conflict it changes nothing, lists the files and exits 2.
# Usage: scripts/agent/merge-ticket.sh <ticket-branch> <integration-branch>
set -euo pipefail
branch=${1:?usage: merge-ticket.sh <ticket-branch> <integration-branch>}
target=${2:?usage: merge-ticket.sh <ticket-branch> <integration-branch>}

repo=$(git rev-parse --show-toplevel)
git fetch -q origin
tmp="$(mktemp -d)/merge"
git worktree add -q --detach "$tmp" "origin/$target"
cleanup() { cd "$repo" && git worktree remove --force "$tmp"; }
trap cleanup EXIT

cd "$tmp"
if ! git merge -q --ff-only "$branch" 2> /dev/null; then
  if ! git merge -q --no-ff -m "Merge branch '$branch' into $target" "$branch" > /dev/null; then
    echo "conflict merging $branch into $target:"
    git diff --name-only --diff-filter=U
    git merge --abort
    exit 2
  fi
fi
git push -q origin "HEAD:$target"
echo "$target -> $(git log -1 --oneline)"

#!/usr/bin/env bash
# Removes a merged ticket branch's worktree and deletes the branch, with the worktree-agent-<id> branch an isolated
# agent's worktree was made on. Slow on a built worktree (minutes): run it in the background.
# The branch must be in origin/<integration-branch>; git branch -d can't tell, as it compares with HEAD or the branch's
# upstream, so the ancestry is checked here and the ref deleted only then. Anything not merged is refused, exit 1.
# Usage: scripts/agent/remove-ticket.sh <ticket-branch> <integration-branch>
set -euo pipefail
branch=${1:?usage: remove-ticket.sh <ticket-branch> <integration-branch>}
target=${2:?usage: remove-ticket.sh <ticket-branch> <integration-branch>}

git fetch -q origin
if ! git merge-base --is-ancestor "refs/heads/$branch" "origin/$target"; then
  echo "$branch is not merged into origin/$target; left as it is" >&2
  exit 1
fi
path=$(git worktree list --porcelain | awk -v ref="branch refs/heads/$branch" '/^worktree /{p=substr($0,10)} $0==ref{print p}')
if [ -n "$path" ]; then
  # An agent's isolation locks its worktree, and remove refuses a locked one.
  git worktree unlock "$path" 2> /dev/null || true
  git worktree remove --force "$path"
  echo "removed worktree $path"
  isolation="worktree-$(basename "$path")"
  if git show-ref -q --verify "refs/heads/$isolation" && git merge-base --is-ancestor "refs/heads/$isolation" "origin/$target"; then
    git update-ref -d "refs/heads/$isolation"
    echo "deleted $isolation"
  fi
fi
git update-ref -d "refs/heads/$branch"
echo "deleted $branch"

#!/usr/bin/env bash
# Makes a PR ready for review only once it merges cleanly with main and every CI check is green.
# Merges origin/main into the PR's branch in a throwaway worktree (exit 2 with the conflicting files if it can't), pushes
# that, waits for the checks, and marks the PR ready when they pass (exit 1 with the failing checks when they don't).
# GitHub runs no pull_request checks while a PR conflicts with main, so a conflict looks like CI that never starts.
# Usage: scripts/agent/pr-ready.sh <pr>
set -euo pipefail
pr=${1:?usage: pr-ready.sh <pr>}
cd "$(git rev-parse --show-toplevel)"
branch=$(gh pr view "$pr" --json headRefName --jq .headRefName)
git fetch -q origin

tree=$(mktemp -d)
git worktree add -q --detach "$tree" "origin/$branch"
trap 'git worktree remove --force "$tree"' EXIT
if ! git -C "$tree" merge -q --no-edit origin/main > /dev/null 2>&1; then
  echo "conflicts with main; merge origin/main into $branch and resolve:"
  git -C "$tree" diff --name-only --diff-filter=U
  git -C "$tree" merge --abort
  exit 2
fi
if [ "$(git -C "$tree" rev-parse HEAD)" != "$(git rev-parse "origin/$branch")" ]; then
  git -C "$tree" push -q origin "HEAD:$branch"
  echo "merged main into $branch: $(git -C "$tree" log -1 --format=%h)"
  sleep 15
fi

# gh's exit code alone won't do: it's 0 when a check was cancelled, which is how a job past its timeout-minutes ends.
watched=0
gh pr checks "$pr" --watch --interval 30 > /dev/null 2>&1 || watched=$?
checks=$(gh pr checks "$pr" --json name,bucket,link --jq '.[] | [.bucket, .name, .link] | @tsv') || true
not_green=$(grep -v -E '^(pass|skipping)\s' <<< "$checks" || true)
if [ $watched -ne 0 ] || [ -z "$checks" ] || [ -n "$not_green" ]; then
  echo "checks not green on #$pr:"
  echo "${not_green:-gh pr checks exited $watched}"
  exit 1
fi
gh pr ready "$pr" > /dev/null 2>&1 || true
echo "#$pr ready: merges with main, every check green"

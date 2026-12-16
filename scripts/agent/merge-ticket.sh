#!/usr/bin/env bash
# Merges a ticket branch into the integration branch on origin, in a throwaway worktree, and pushes it.
# Always a merge commit, so run-state.sh can tell from the history which tickets are merged.
# On a conflict it changes nothing, lists the files and exits 2.
# When both sides changed .NET code (src/, tests/) or web code (web/) since they parted, a clean merge can still break
# the build, so it builds that side first (dotnet build; web: typecheck). On a failure it pushes nothing, prints the
# failing lines and exits 3.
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
if ! git merge -q --no-ff -m "Merge branch '$branch' into $target" "$branch" > /dev/null; then
  echo "conflict merging $branch into $target:"
  git diff --name-only --diff-filter=U
  git merge --abort
  exit 2
fi

base=$(git merge-base HEAD^1 HEAD^2)
both() { [ -n "$(git diff --name-only "$base" HEAD^1 -- "$@")" ] && [ -n "$(git diff --name-only "$base" HEAD^2 -- "$@")" ]; }
broken() {
  echo "$branch merges into $target without a conflict, but $1 fails; nothing pushed:"
  grep -E -i 'error' "$2" | sort -u | head -30
  exit 3
}
if both src tests; then
  git submodule update --init -q
  log=$(mktemp)
  dotnet build SatisfactoryLedger.slnx -nologo -v q > "$log" 2>&1 || broken "dotnet build" "$log"
fi
if both web; then
  log=$(mktemp)
  (cd web && npm ci --no-audit --no-fund --loglevel=error && npm run -s generate:api && npm run -s typecheck) > "$log" 2>&1 ||
    broken "the web typecheck" "$log"
fi

git push -q origin "HEAD:$target"
echo "$target -> $(git log -1 --oneline)"

#!/usr/bin/env bash
# Puts this worktree on a fresh branch from origin/<base> and makes it ready to build and test. A branch named
# <kind>/<issue>-<slug> claims that issue with the in-progress label, which the SessionStart hook reads.
# Usage: scripts/agent/worktree-setup.sh <branch> <base>
set -euo pipefail
branch=${1:?usage: worktree-setup.sh <branch> <base>}
base=${2:?usage: worktree-setup.sh <branch> <base>}

cd "$(git rev-parse --show-toplevel)"
git fetch -q origin
# A branch tracks only its own name on origin, set by its first push: one made from origin/main and tracking it pulls
# main on `git pull`, so its owner runs main's code believing it's the branch's. In the shared config, so a branch made
# by hand in any checkout gets it too.
git config branch.autoSetupMerge simple
git config push.autoSetupRemote true
git switch -q -C "$branch" --no-track "origin/$base"
git submodule update --init -q
git config core.hooksPath .githooks
cd web
[ -d node_modules ] || npm ci --no-audit --no-fund --loglevel=error > /dev/null
npm run -s generate:api > /dev/null
cd ..
if [[ $branch =~ ^[^/]+/([0-9]+)- ]]; then
  issue=${BASH_REMATCH[1]}
  if gh issue edit "$issue" --add-label in-progress > /dev/null 2>&1 < /dev/null; then
    echo "#$issue labelled in-progress"
  else
    echo "#$issue not labelled in-progress: gh failed" >&2
  fi
fi
echo "$branch on $(git log -1 --oneline)"

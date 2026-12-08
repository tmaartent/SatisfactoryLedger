#!/usr/bin/env bash
# Puts this worktree on a fresh branch from origin/<base> and makes it ready to build and test.
# Usage: scripts/agent/worktree-setup.sh <branch> <base>
set -euo pipefail
branch=${1:?usage: worktree-setup.sh <branch> <base>}
base=${2:?usage: worktree-setup.sh <branch> <base>}

cd "$(git rev-parse --show-toplevel)"
git fetch -q origin
git switch -q -C "$branch" "origin/$base"
git submodule update --init -q
git config core.hooksPath .githooks
cd web
[ -d node_modules ] || npm ci --no-audit --no-fund --loglevel=error > /dev/null
npm run -s generate:api > /dev/null
cd ..
echo "$branch on $(git log -1 --oneline)"

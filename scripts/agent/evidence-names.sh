#!/usr/bin/env bash
# Prints the names of this branch's screenshots, one a line: the evidence() calls under web/e2e that its merge base with
# origin/main doesn't have, plus any names given. A call may span lines, as the formatter splits a long one. Used by
# pr-evidence.sh and check.sh e2e.
# Usage: scripts/agent/evidence-names.sh [name...]
set -euo pipefail
root=$(git rev-parse --show-toplevel)
cd "$root"
names() { perl -0777 -ne "print \"\$1\n\" while /evidence\(\s*page,\s*'([^']+)'/g"; }
base=$(git merge-base origin/main HEAD)
before=$(git ls-tree -r --name-only "$base" -- web/e2e | grep '\.ts$' | while read -r f; do git show "$base:$f"; done | names | sort -u)
{
  printf '%s\n' "$@"
  git ls-files --cached --others --exclude-standard -- 'web/e2e/*.ts' | while read -r f; do cat "$f"; done | names | sort -u | comm -23 - <(printf '%s\n' "$before")
} | { grep -v '^$' || true; } | sort -u

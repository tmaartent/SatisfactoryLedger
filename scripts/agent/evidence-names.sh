#!/usr/bin/env bash
# Prints the names of this branch's screenshots, one a line: the evidence() calls its diff against origin/main adds
# under web/e2e, plus any names given. Used by pr-evidence.sh and check.sh e2e.
# Usage: scripts/agent/evidence-names.sh [name...]
set -euo pipefail
root=$(git rev-parse --show-toplevel)
{
  printf '%s\n' "$@"
  git diff origin/main...HEAD -- "$root/web/e2e" | { grep -E "^\+.*evidence\(page, '" || true; } | sed -E "s/.*evidence\(page, '([^']+)'.*/\1/"
} | { grep -v '^$' || true; } | sort -u

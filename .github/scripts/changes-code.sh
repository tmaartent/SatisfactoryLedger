#!/usr/bin/env bash
# Whether a PR changes anything but docs. Reads the changed files on stdin, one per line; prints "true" when at least
# one can change what is built or tested, "false" when all are docs. No files at all counts as code, so a mistake in the
# list runs too much, never too little. Docs are docs/, Markdown anywhere but in web/ (Prettier checks it there), and the
# list of untested rules, which goes with docs/domain/business-rules.md.
#   git diff --name-only --no-renames origin/main...HEAD | .github/scripts/changes-code.sh
set -euo pipefail

files=$(cat)
if [ -z "$files" ]; then
  echo true
  exit 0
fi
while IFS= read -r file; do
  case "$file" in
    web/*) echo true; exit 0 ;;
    docs/* | *.md | tests/SatisfactoryLedger.ArchitectureTests/untested-rules.txt) ;;
    *) echo true; exit 0 ;;
  esac
done <<< "$files"
echo false

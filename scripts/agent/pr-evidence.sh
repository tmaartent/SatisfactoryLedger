#!/usr/bin/env bash
# Publishes the screenshots of this PR from the last e2e run (web/e2e/evidence/<project>/<name>.png, from evidence()
# in web/e2e/test.ts) to the pr-evidence branch under <pr>/, and prints a markdown table for the PR's Evidence section.
# This PR's screenshots are the evidence() calls its diff against origin/main adds under web/e2e, plus any names given.
# The branch only ever gains commits; no worktree or local branch is made.
# Shots that look nearly the same are refused (web/e2e/evidence-alike.mjs).
# Usage: scripts/agent/pr-evidence.sh <pr number> [name...]
set -euo pipefail
pr=${1:?usage: pr-evidence.sh <pr number> [name...]}
shift
root=$(git rev-parse --show-toplevel)
shots="$root/web/e2e/evidence"

git fetch -q origin
names=$( { printf '%s\n' "$@"; git diff origin/main...HEAD -- "$root/web/e2e" | { grep -E "^\+.*evidence\(page, '" || true; } | sed -E "s/.*evidence\(page, '([^']+)'.*/\1/"; } | grep -v '^$' | sort -u)
[ -n "$names" ] || { echo "this PR adds no evidence() call under web/e2e; name the screenshots to publish" >&2; exit 1; }
for name in $names; do
  [ -n "$(find "$shots" -name "$name.png" 2> /dev/null)" ] || { echo "no screenshot $name.png in $shots: run check.sh e2e first" >&2; exit 1; }
done
# A near-duplicate is refused: one shot per view that looks different (skill page-evidence). The limit is the share of
# pixels that must differ on at least one device, inside the boxes of the elements evidence() was given (else the whole
# screen); calibrated on PR #210's shots, EVIDENCE_ALIKE_LIMIT overrides it.
if ! alike=$(cd "$root/web" && node e2e/evidence-alike.mjs "$shots" "${EVIDENCE_ALIKE_LIMIT:-7}" $names); then
  echo "near-duplicate screenshots; merge each pair into one evidence() call, or give it a view that differs:" >&2
  echo "$alike" >&2
  exit 1
fi

export GIT_INDEX_FILE
GIT_INDEX_FILE=$(mktemp)
trap 'rm -f "$GIT_INDEX_FILE"' EXIT
parent=$(git rev-parse -q --verify origin/pr-evidence || true)
if [ -n "$parent" ]; then git read-tree "$parent"; else git read-tree --empty; fi
git rm -r -q --cached --ignore-unmatch "$pr" > /dev/null
for name in $names; do
  while IFS= read -r file; do
    blob=$(git hash-object -w "$file")
    git update-index --add --cacheinfo "100644,$blob,$pr/${file#"$shots"/}"
  done < <(find "$shots" -name "$name.png" | sort)
done
tree=$(git write-tree)
commit=$(git commit-tree "$tree" ${parent:+-p "$parent"} -m "chore: screenshots for PR #$pr")
git push -q origin "$commit:refs/heads/pr-evidence"

repo=$(gh repo view --json nameWithOwner --jq .nameWithOwner)
projects=(phone-android phone-iphone tablet desktop)
echo "| | Android | iPhone | Tablet | Mouse and keyboard |"
echo "|---|---|---|---|---|"
for name in $names; do
  row="| $name |"
  for project in "${projects[@]}"; do
    if [ -f "$shots/$project/$name.png" ]; then
      row="$row <img src=\"https://raw.githubusercontent.com/$repo/$commit/$pr/$project/$name.png\" width=\"220\"> |"
    else
      row="$row – |"
    fi
  done
  echo "$row"
done

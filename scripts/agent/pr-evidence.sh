#!/usr/bin/env bash
# Publishes the screenshots the last e2e run took (web/e2e/evidence/<project>/<name>.png, from evidence() in
# web/e2e/test.ts) to the pr-evidence branch under <pr>/, and prints a markdown table for the PR's Evidence section.
# The branch only ever gains commits; no worktree or local branch is made.
# Usage: scripts/agent/pr-evidence.sh <pr number>
set -euo pipefail
pr=${1:?usage: pr-evidence.sh <pr number>}
root=$(git rev-parse --show-toplevel)
shots="$root/web/e2e/evidence"
[ -d "$shots" ] && [ -n "$(find "$shots" -name '*.png')" ] || { echo "no screenshots in $shots: run check.sh e2e first" >&2; exit 1; }

git fetch -q origin
export GIT_INDEX_FILE
GIT_INDEX_FILE=$(mktemp)
trap 'rm -f "$GIT_INDEX_FILE"' EXIT
parent=$(git rev-parse -q --verify origin/pr-evidence || true)
if [ -n "$parent" ]; then git read-tree "$parent"; else git read-tree --empty; fi
git rm -r -q --cached --ignore-unmatch "$pr" > /dev/null
while IFS= read -r file; do
  blob=$(git hash-object -w "$file")
  git update-index --add --cacheinfo "100644,$blob,$pr/${file#"$shots"/}"
done < <(find "$shots" -name '*.png' | sort)
tree=$(git write-tree)
commit=$(git commit-tree "$tree" ${parent:+-p "$parent"} -m "chore: screenshots for PR #$pr")
git push -q origin "$commit:refs/heads/pr-evidence"

repo=$(gh repo view --json nameWithOwner --jq .nameWithOwner)
projects=(phone-android phone-iphone tablet desktop)
echo "| | Android | iPhone | Tablet | Mouse and keyboard |"
echo "|---|---|---|---|---|"
for name in $(find "$shots" -name '*.png' -exec basename {} .png \; | sort -u); do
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

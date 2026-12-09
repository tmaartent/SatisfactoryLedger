#!/usr/bin/env bash
# Where an /implement-spec run stands, from git and GitHub, so a resumed run reads it instead of piecing it together.
# Prints the PR and integration branch, each ticket (merged, on a branch, or not started), and every branch or worktree
# holding work the integration branch doesn't have yet.
# Usage: scripts/agent/run-state.sh <spec> [integration-branch]   (the branch is read from the PR that closes the spec)
set -euo pipefail
spec=${1:?usage: run-state.sh <spec> [integration-branch]}
cd "$(git rev-parse --show-toplevel)"
git fetch -q --prune origin

closes='[.[] | select(.body | test("(?i)(close[sd]?|fix(e[sd])?|resolve[sd]?) #'$spec'\\b"))] | first // empty'
pr=$(gh pr list --state all --search "$spec in:body" --json number,headRefName,state,isDraft,body,mergeCommit \
  --jq "$closes"' | "\(.number) \(.headRefName) \(.state) \(if .isDraft then "draft" else "ready" end) \(.mergeCommit.oid // "")"')
read -r pr_number pr_branch pr_state pr_draft pr_merge <<< "${pr:-}"
target=${2:-${pr_branch:-}}
if [ -z "$target" ]; then
  echo "spec #$spec: no PR closes it yet; pass the integration branch as the second argument"
  exit 1
fi
ref="origin/$target"
git rev-parse -q --verify "$ref" > /dev/null || ref=$target
# A merged PR's branch may be deleted: its merge commit holds the same history.
git rev-parse -q --verify "$ref" > /dev/null || ref=${pr_merge:-$target}
git rev-parse -q --verify "$ref" > /dev/null || { echo "$target exists neither on origin nor here"; exit 1; }
echo "spec #$spec  integration branch $target  $(git rev-list --count "origin/main..$ref") commits ahead of main"
[ -n "${pr_number:-}" ] && echo "PR #$pr_number  $pr_state  $pr_draft"

tickets=$(gh issue list --state all --limit 300 --search "$spec in:body" --json number,state,title,body \
  --jq ".[] | select(.body | test(\"## Parent\\\\s+#$spec\\\\b\")) | \"\(.number)\t\(.state)\t\(.title)\"" | sort -n)
numbers=$(cut -f1 <<< "$tickets" | paste -sd'|')

# merge-ticket.sh always writes a merge commit naming the ticket branch (feat/<n>-<slug>); a branch still here can say so itself.
echo
echo "tickets"
merged_log=$(git log "$ref" -n 1000 --merges --format=%s)
while IFS=$'\t' read -r n state title; do
  [ -n "$n" ] || continue
  branch=$(git for-each-ref --format='%(refname:short)' "refs/heads/*/$n-*" "refs/remotes/origin/*/$n-*" | head -1)
  if grep -q -E "/$n-" <<< "$merged_log" || { [ -n "$branch" ] && git merge-base --is-ancestor "$branch" "$ref"; }; then
    where="merged"
  elif [ -n "$branch" ]; then
    where="on $branch, $(git rev-list --count "$ref..$branch") commits not merged"
  else
    where="not started, or merged without a merge commit"
  fi
  printf '  #%-5s %-7s %-45s %s\n' "$n" "$state" "$where" "$title"
done <<< "$tickets"

# A branch belongs to the run when its name carries the spec's or a ticket's number,
# or when it shares commits with the integration branch that main doesn't have.
echo
echo "branches with work not on $target"
found=0
while read -r branch; do
  [ "$branch" = "$target" ] || [ "$branch" = main ] && continue
  base=$(git merge-base "$branch" "$ref" 2> /dev/null) || continue
  if git merge-base --is-ancestor "$base" origin/main && ! grep -q -E "(^|[/-])($spec${numbers:+|$numbers})([-/]|$)" <<< "$branch"; then continue; fi
  ahead=$(git rev-list --count "$ref..$branch")
  [ "$ahead" -eq 0 ] && continue
  if ! git rev-parse -q --verify "origin/$branch" > /dev/null; then
    pushed="never pushed"
  elif [ "$(git rev-parse "$branch")" = "$(git rev-parse "origin/$branch")" ]; then
    pushed="pushed"
  else
    pushed="differs from origin"
  fi
  echo "  $branch  $ahead commits  $pushed"
  found=1
done < <(git for-each-ref --format='%(refname:short)' refs/heads)
[ $found -eq 1 ] || echo "  none"

echo
echo "worktrees"
while IFS=$'\t' read -r path branch; do
  echo "  $path  $branch  $(git -C "$path" status --porcelain 2> /dev/null | grep -c . || true) changed files"
done < <(git worktree list --porcelain | awk '
  /^worktree / { path = substr($0, 10) }
  /^branch / { sub("refs/heads/", "", $2); print path "\t" $2 }
  /^detached/ { print path "\t(detached)" }')

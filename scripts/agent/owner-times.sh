#!/usr/bin/env bash
# Times the map answer, the foundations answer and the slabs alone on a big save, with the size of each answer as sent
# (brotli) and unpacked: one line each, for a step log's before and after. Built in Release, asked in the test's process.
# The save is imported into the Testcontainers database (Docker), never the owner's own. Run it on each branch to compare.
# With a folder, the two answers are kept there as map.json and foundations.json, for scripts/agent/owner-drawing.sh.
# Usage: scripts/agent/owner-times.sh <save> [folder]
#   <save>     a copy of the owner's save, with their permission; never commit it
#   [folder]   outside the repository: the answers are the owner's world, never commit them either
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
. scripts/agent/heavy-run.sh

save=${1:-}
[ -f "$save" ] || { echo "no save: pass the path of a copy"; exit 1; }
answers=""
if [ -n "${2:-}" ]; then
  mkdir -p "$2"
  answers=$(cygpath -am "$2")
  case "$answers/" in "$(cygpath -am .)"/*) echo "keep the answers outside the repository: $answers"; exit 1 ;; esac
fi

out=$(mktemp)
log="$(git rev-parse --absolute-git-dir)/check-logs/owner-times.log"
mkdir -p "$(dirname "$log")"
start_heavy_run owner-times 2 >&2
if ! OWNER_SAVE="$save" OWNER_TIMES_OUT="$out" OWNER_ANSWERS="$answers" dotnet test --project tests/SatisfactoryLedger.Api.IntegrationTests -c Release -v q --nologo \
  --filter-class '*.OwnerWorldTimes' --explicit only > "$log" 2>&1 || [ ! -s "$out" ]; then
  echo "FAIL owner-times  (full log: $log)"
  grep -E -i -m 20 'error|fail|exception' "$log"
  exit 1
fi
cat "$out"
rm -f "$out"

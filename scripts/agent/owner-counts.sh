#!/usr/bin/env bash
# Counts each pipe design risk, rail design risk and train risk kind on the owner's world: one line per kind, for a step
# log's before and after.
# The save is imported into the Testcontainers database (Docker), never the owner's own. Run it on each branch to compare.
# Usage: scripts/agent/owner-counts.sh [save]   (default: the newest save of the owner's world, Desert Start Cleaned)
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
. scripts/agent/heavy-run.sh

saves="${LOCALAPPDATA:-$HOME/AppData/Local}/FactoryGame/Saved/SaveGames"
save=${1:-$(ls -t "$saves"/*/'Desert Start Cleaned'*.sav 2> /dev/null | grep -v '_CALCULATOR' | head -1 || true)}
[ -f "$save" ] || { echo "no save: pass its path"; exit 1; }

out=$(mktemp)
log="$(git rev-parse --absolute-git-dir)/check-logs/owner-counts.log"
mkdir -p "$(dirname "$log")"
start_heavy_run owner-counts 2 >&2
if ! OWNER_SAVE="$save" OWNER_COUNTS_OUT="$out" dotnet test --project tests/SatisfactoryLedger.Api.IntegrationTests -v q --nologo \
  --filter-class '*.OwnerWorldCounts' --explicit only > "$log" 2>&1 || [ ! -s "$out" ]; then
  echo "FAIL owner-counts  (full log: $log)"
  grep -E -i -m 20 'error|fail|exception' "$log"
  exit 1
fi
cat "$out"
rm -f "$out"

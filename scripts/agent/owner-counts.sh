#!/usr/bin/env bash
# Counts each pipe design risk, rail design risk and train risk kind on the owner's world: one line per kind, for a step
# log's before and after.
# The save is imported into the Testcontainers database (Docker), never the owner's own. Run it on each branch to compare.
# Usage: scripts/agent/owner-counts.sh [save]   (default: the newest save of the owner's world, Desert Start Cleaned)
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
. scripts/agent/owner-world.sh

saves="${LOCALAPPDATA:-$HOME/AppData/Local}/FactoryGame/Saved/SaveGames"
save=${1:-$(ls -t "$saves"/*/'Desert Start Cleaned'*.sav 2> /dev/null | grep -v '_CALCULATOR' | head -1 || true)}
[ -f "$save" ] || { echo "no save: pass its path"; exit 1; }

on_owner_world owner-counts OwnerWorldCounts OWNER_COUNTS_OUT "$save"

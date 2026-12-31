#!/usr/bin/env bash
# Times the map, foundations and factories answers and the slabs alone on a big save, with the size of each answer as sent
# (brotli) and unpacked: one line each, for a step log's before and after. Built in Release, asked in the test's process.
# The save is imported into the Testcontainers database (Docker), never the owner's own. Run it on each branch to compare.
# With a folder, the answers are kept there as map.json, foundations.json and factories.json; scripts/agent/owner-drawing.sh
# reads the first two.
# Without a file of factories the factories answer is empty, so its time says nothing.
# Usage: scripts/agent/owner-times.sh <save> [folder] [factories]
#   <save>     a copy of the owner's save, with their permission; never commit it
#   [folder]   outside the repository: the answers are the owner's world, never commit them either
#   [factories] what GET /api/v1/world/factories?world=<session name> answered: they're defined on the imported save
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
. scripts/agent/owner-world.sh

save=${1:-}
[ -f "$save" ] || { echo "no save: pass the path of a copy"; exit 1; }
answers=""
if [ -n "${2:-}" ]; then
  mkdir -p "$2"
  answers=$(cygpath -am "$2")
  case "$answers/" in "$(cygpath -am .)"/*) echo "keep the answers outside the repository: $answers"; exit 1 ;; esac
fi

factories=${3:-}
[ -z "$factories" ] || [ -f "$factories" ] || { echo "no factories: pass the path of the answer"; exit 1; }

export OWNER_ANSWERS="$answers" OWNER_FACTORIES="$factories"
on_owner_world owner-times OwnerWorldTimes OWNER_TIMES_OUT "$save" -c Release

#!/usr/bin/env bash
# Lists a save's trains, each beside the sign nearest it (first line), and the vehicles in no train: to check a test
# world built by sign against the game. It only reads: SatisfactorySaveNet can't write a save, so the owner names or
# moves a train in the game and saves again.
# Usage: scripts/agent/save-trains.sh [save file]   (default: the Rail Test World fixture)
#        scripts/agent/save-trains.sh --game "<session name>"   the newest save of that session, autosaves too
set -euo pipefail
root=$(git rev-parse --show-toplevel)
if [ "${1:-}" = "--game" ]; then
  save=$(ls -t "${LOCALAPPDATA:?}"/FactoryGame/Saved/SaveGames/*/"${2:?usage: save-trains.sh --game <session name>}"*.sav 2> /dev/null | head -1)
  [ -n "$save" ] || { echo "no save named $2 under $LOCALAPPDATA/FactoryGame/Saved/SaveGames" >&2; exit 1; }
  echo "$save ($(date -r "$save" '+%H:%M'))"
else
  save=${1:-$root/tests/SatisfactoryLedger.World.SaveFile.Tests/Fixtures/RailTestWorld.sav}
fi
dotnet build "$root/tools/SatisfactoryLedger.SaveTrains" -v q -nologo > /dev/null
dotnet run --project "$root/tools/SatisfactoryLedger.SaveTrains" --no-build -- "$save"

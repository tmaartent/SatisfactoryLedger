#!/usr/bin/env bash
# Prints a save's truck stations (name, fuel slot, per-vehicle records) and vehicles (name, stops, autopilot, error,
# fuel): to check a test world against the game. It only reads: SatisfactorySaveNet can't write a save.
# Usage: scripts/agent/save-trucks.sh <save file> [--all] [--paths]
#        scripts/agent/save-trucks.sh --game "<session name>" [--all] [--paths]   the newest save of that session, its autosaves too
set -euo pipefail
root=$(git rev-parse --show-toplevel)
if [ "${1:-}" = "--game" ]; then
  session=${2:?usage: save-trucks.sh --game <session name>}
  shift 2
  save=$( { ls -t "${LOCALAPPDATA:?}"/FactoryGame/Saved/SaveGames/*/"$session".sav "$LOCALAPPDATA"/FactoryGame/Saved/SaveGames/*/"$session".sav.sav "$LOCALAPPDATA"/FactoryGame/Saved/SaveGames/*/"$session"_autosave_*.sav 2> /dev/null || true; } | head -1)
  [ -n "$save" ] || { echo "no save of session $session under $LOCALAPPDATA/FactoryGame/Saved/SaveGames" >&2; exit 1; }
  echo "$save ($(date -r "$save" '+%H:%M'))"
else
  save=${1:?usage: save-trucks.sh <save file> [--all] [--paths]}
  shift
fi
built=$(dotnet build "$root/tools/SatisfactoryLedger.SaveTrucks" -v q -nologo 2>&1) || { echo "$built" >&2; exit 1; }
dotnet run --project "$root/tools/SatisfactoryLedger.SaveTrucks" --no-build -- "$save" "$@"

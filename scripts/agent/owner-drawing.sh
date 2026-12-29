#!/usr/bin/env bash
# Times the map drawing a big world, with and without its foundations: the main thread's work per pan and per zoom step,
# and the longest frame. The page is the running app's (skill apphost), on a snapshot it holds, whose map and foundations
# answers are swapped in the browser for the ones scripts/agent/owner-times.sh kept: nothing is imported or changed.
# Chromium runs without a window, on the graphics card; compare the columns rather than read them as the owner's own.
# Usage: scripts/agent/owner-drawing.sh <folder with map.json and foundations.json> [folder for two screenshots]
#   BASE=http://localhost:4200    the app
set -euo pipefail
root=$(git rev-parse --show-toplevel)
base=${BASE:-http://localhost:4200}
folder=${1:-}
[ -f "$folder/map.json" ] && [ -f "$folder/foundations.json" ] || { echo "no answers: run scripts/agent/owner-times.sh <save> <folder> first"; exit 1; }
folder=$(cygpath -am "$folder")
shots=${2:+$(cygpath -am "$2")}
cd "$root/web"
node e2e/map-drawing.mjs "${base%/}" "$folder" "$shots"

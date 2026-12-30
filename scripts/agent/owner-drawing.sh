#!/usr/bin/env bash
# Times the web app drawing a big world, with and without its foundations, on the map and in the 3D view of large areas:
# the main thread's work, the longest frame and, in 3D, the draw calls. It builds and serves this checkout's app on a port of its own, and answers every request in the browser:
# the map and the foundations from the answers scripts/agent/owner-times.sh kept, the rest from the page tests' recording.
# No AppHost, no database. Chromium runs without a window, on the graphics card; compare the columns rather than read
# them as the owner's own.
# Usage: scripts/agent/owner-drawing.sh <folder with map.json and foundations.json> [folder for screenshots]
#   BASE=http://localhost:4200    an app that already runs, instead of building this checkout's
#   VIEWS=scene                   only the 3D view, or only the map
#   VIEWS=floors                  a factory's 3D view with all floors, and with every other middle floor hidden;
#                                 needs factories.json with floors (web/e2e/floors-drawing.mjs)
#   VIEWS=map-floors              each floor chosen on the map in turn, for the two factories with the most floors;
#                                 needs factories.json with floors (web/e2e/map-floors-drawing.mjs)
set -euo pipefail
root=$(git rev-parse --show-toplevel)
folder=${1:-}
[ -f "$folder/map.json" ] && [ -f "$folder/foundations.json" ] || { echo "no answers: run scripts/agent/owner-times.sh <save> <folder> first"; exit 1; }
folder=$(cygpath -am "$folder")
shots=${2:+$(cygpath -am "$2")}
cd "$root/web"
if [ -z "${BASE:-}" ]; then
  port=${PORT:-4390}
  npx ng build --output-path dist/drawing > /dev/null
  node serve.mjs dist/drawing/browser "$port" &
  trap 'kill %1' EXIT
  BASE=http://localhost:$port
fi
for view in ${VIEWS:-map scene}; do
  node "e2e/$view-drawing.mjs" "${BASE%/}" "$folder" "$shots"
done

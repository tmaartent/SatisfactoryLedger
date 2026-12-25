#!/usr/bin/env bash
# Opens a page of the running app (skill apphost) as a phone on a slow connection, on whatever world it holds, and lists
# each API answer: what was sent, its size unpacked and how long after the first call it was in. Only reads. Exit 1 on an
# answer over 100 kB that isn't compressed, one that never comes in, or a raw id on the page. With a button's name it
# taps that button as soon as it shows, so the view is seen while the rest loads. Screenshots go to .git/slow-phone.
# Usage: scripts/agent/slow-phone.sh [path] [button]   (default path: the newest snapshot's map)
#   MBIT=10                       the connection's speed
#   BASE=http://localhost:4200    the app
set -euo pipefail
root=$(git rev-parse --show-toplevel)
base=${BASE:-http://localhost:4200}
base=${base%/}
known=$(curl -s -f "$base/api/v1/world/snapshots") || { echo "no app at $base: start the AppHost first (skill apphost)" >&2; exit 1; }
path=${1:-}
if [ -z "$path" ]; then
  # The ids are version 7: the highest is the newest.
  newest=$(grep -o '"id":"[^"]*","sessionName"' <<< "$known" | cut -d'"' -f4 | sort | tail -1 || true)
  [ -n "$newest" ] || { echo "the app holds no snapshot: import a save, or pass a path" >&2; exit 1; }
  path=snapshots/$newest/map
fi
shots="$(git rev-parse --absolute-git-dir)/slow-phone"
echo "$base/${path#/} as a phone at ${MBIT:-10} Mbit/s"
cd "$root/web"
node e2e/slow-phone.mjs "$base/${path#/}" "${MBIT:-10}" "$shots" "${2:-}"

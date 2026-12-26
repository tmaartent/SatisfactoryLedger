#!/usr/bin/env bash
# Records the e2e tests' answers anew (web/e2e/fixtures/api.json): imports the catalog, the node table and the four test
# worlds into the running AppHost, waits until each world's stored results answer (stopping at one that failed), runs web/e2e/record.mjs, and names
# the answers that changed, ids and dates aside (web/e2e/recording-diff.mjs). Test worlds an earlier recording left in
# the database are deleted first; any other world stops it, and so does an app on 4200 that isn't this checkout's: run
# it against a worktree's own AppHost (skill apphost), never the owner's checkout.
# Usage: scripts/agent/record-e2e.sh [base url]   (default http://localhost:4200)
set -euo pipefail
root=$(git rev-parse --show-toplevel)
base=${1:-http://localhost:4200}
base=${base%/}
api=$base/api/v1
saves=$root/tests/SatisfactoryLedger.World.SaveFile.Tests/Fixtures
catalog=$root/tests/SatisfactoryLedger.Catalog.Tests/Fixtures
# The game version the recorded catalog has always been imported under.
catalog_version=1.1

known=$(curl -s -f "$api/world/snapshots") || { echo "no app at $base: start this checkout's AppHost first (skill apphost)" >&2; exit 1; }
# The app's server answers a path it doesn't proxy with its page, which names no world either.
[ "${known:0:1}" = "[" ] || { echo "$api/world/snapshots answered with no list of snapshots: is $base the app?" >&2; exit 1; }
# Another worktree's AppHost can hold the port with only test worlds in its database; recording there changes its data
# and records its code, not this checkout's.
if [[ $base =~ ^https?://(localhost|127\.0\.0\.1):4200$ ]]; then
  holder=$(cd "$root" && powershell.exe -NoProfile -File "$(cygpath -w "$root/scripts/agent/checkout-processes.ps1")" holder 4200 | tr -d '\r') || true
  own=$(cygpath -w "$root")
  [ "${holder,,}" = "${own,,}" ] || { echo "the app at $base is ${holder:-not a checkout}'s, not this checkout's: stop it there and start this one's (skill apphost)" >&2; exit 1; }
fi
# Only the test worlds may be there, from an earlier recording: they're deleted after the catalog imports and imported again, from the saves as
# they are now. Any other world is the owner's.
others=$(grep -o '"sessionName":"[^"]*"' <<< "$known" | grep -v -E '"(Development|Pipe Test World|Train Test World|Truck Test World)"' || true)
[ -z "$others" ] || { echo "the database at $base holds other worlds than the test worlds ($others): record in a worktree's own database" >&2; exit 1; }
upload() {
  local what=$1 url=$2
  shift 2
  local answer
  answer=$(curl -s -w '\n%{http_code}' "$@" "$url")
  [ "$(tail -1 <<< "$answer")" = 201 ] || { echo "the $what import failed: $answer" >&2; exit 1; }
  head -n -1 <<< "$answer"
}
upload catalog "$api/catalog/imports" -F "file=@$catalog/en-US.json" -F "gameVersion=$catalog_version" > /dev/null
upload "node table" "$api/catalog/resource-node-imports" -F "file=@$catalog/resource-nodes.json" > /dev/null
# Deleted only once the catalog has imported, so a failed import leaves the earlier recording's worlds in place.
for id in $(grep -o '"id":"[^"]*","sessionName"' <<< "$known" | cut -d'"' -f4); do
  curl -s -f -o /dev/null -X DELETE "$api/world/snapshots/$id" || { echo "snapshot $id couldn't be deleted" >&2; exit 1; }
done
id_of() { grep -o '"id":"[^"]*"' | head -1 | cut -d'"' -f4; }
rails=$(upload "Rail Test World" "$api/world/snapshots" -F "file=@$saves/RailTestWorld.sav" | id_of)
development=$(upload Development "$api/world/snapshots" -F "file=@$saves/Development.sav" | id_of)
pipes=$(upload "Pipe Test World" "$api/world/snapshots" -F "file=@$saves/PipeTestWorld.sav" | id_of)
trucks=$(upload "Truck Test World" "$api/world/snapshots" -F "file=@$saves/TruckTestWorld.sav" | id_of)
echo "imported  Development $development, Pipe Test World $pipes, Rail Test World $rails, Truck Test World $trucks"

waiting=""
for _ in $(seq 1 60); do
  waiting=""
  for id in "$development" "$pipes" "$rails" "$trucks"; do
    for result in analysis design-risks rails rail-design-risks vehicles vehicle-path-design-risks drones; do
      answer=$(curl -s -w '\n%{http_code}' "$api/world/snapshots/$id/$result")
      case $(tail -1 <<< "$answer") in
        200) ;;
        202) waiting="$waiting $id/$result" ;;
        *) echo "$id/$result failed: $answer" >&2; exit 1 ;;
      esac
    done
  done
  [ -z "$waiting" ] && break
  sleep 5
done
[ -z "$waiting" ] || { echo "still not worked out after 5 minutes:$waiting" >&2; exit 1; }

before=$(mktemp)
trap 'rm -f "$before"' EXIT
cp "$root/web/e2e/fixtures/api.json" "$before"
(cd "$root/web" && node e2e/record.mjs "$development" "$pipes" "$rails" "$trucks" "$base")
(cd "$root/web" && node e2e/recording-diff.mjs "$before" e2e/fixtures/api.json)

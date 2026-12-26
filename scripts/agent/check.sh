#!/usr/bin/env bash
# Runs the checks quietly: one line per check, and only the failing lines when one fails. The full log stays on disk.
# Usage: scripts/agent/check.sh <target> [arg]
#   spec <path>       one web spec, e.g. src/app/world/map/map-page.spec.ts
#   web               npm test, lint, typecheck, production build, format
#   e2e [args]        the Playwright page tests on recorded answers, then the near-duplicate check pr-evidence.sh
#                     makes on this branch's screenshots; with arguments for `playwright test` (pipe-design, a
#                     <spec>:<line>, --project=<project>) only those tests
#   dotnet [filter]   build (a note when it changes the API contract in api/), then, once it builds, dotnet test (with
#                     --filter when given; the integration tests need Docker)
#   all               web, dotnet, and the page tests in the spec files changed since origin/main; CI runs them all
#   stop              stop this worktree's own test processes (a stuck or killed run), never a neighbour's or the AppHost
set -uo pipefail
root=$(git rev-parse --show-toplevel)
logs="$(git rev-parse --absolute-git-dir)/check-logs"
mkdir -p "$logs"
status=0
# shellcheck source=scripts/agent/heavy-run.sh
. "$root/scripts/agent/heavy-run.sh"

run() {
  local name=$1
  shift
  local log="$logs/$name.log"
  if (cd "$root" && "$@") > "$log" 2>&1; then
    # dotnet test passes with a filter that matches nothing: --ignore-exit-code 8 lets the other projects run none.
    if grep -q -E '^ *succeeded: 0[[:space:]]*$' "$log"; then
      echo "FAIL $name  no test ran and passed: check the filter  (full log: $log)"
      status=1
      return 1
    fi
    echo "ok   $name  $(grep -E -o 'Tests +[0-9]+ passed[^|]*|(succeeded|skipped): [0-9]+|[0-9]+ passed|[0-9]+ skipped' "$log" | tr '\n' ' ' | head -c 160)"
  elif grep -q 'The file is locked by: ' "$log"; then
    echo "FAIL $name  the files to write are locked by $(grep -o 'The file is locked by: "[^"]*"' "$log" | cut -d'"' -f2 | sort -u | paste -sd, | sed 's/,/, /g'): stop this checkout's AppHost (skill apphost), or its test processes with check.sh stop  (full log: $log)"
    status=1
    return 1
  else
    echo "FAIL $name  (full log: $log)"
    grep -E -v '^\[[0-9]+/[0-9]+\]' "$log" | grep -E -i -n 'fail|error|expected|received|^ +[0-9]+\) ' | grep -v -E 'Failed: +0|0 failed' | head -40
    status=1
    return 1
  fi
}

# What a directory's uncommitted changes look like, to tell whether a step changed files in it.
fingerprint() { (cd "$root" && { git diff -- "$1"; git status --porcelain -- "$1"; } 2> /dev/null | cksum); }

web() {
  run web-test bash -c 'cd web && npm test --silent -- --watch=false'
  run web-lint bash -c 'cd web && npm run -s lint'
  run web-typecheck bash -c 'cd web && npm run -s typecheck'
  run web-build bash -c 'cd web && npm run -s build'
  local before
  before=$(fingerprint web)
  run web-format bash -c 'cd web && npm run -s format'
  [ "$before" = "$(fingerprint web)" ] || echo "note format changed files in web; commit them"
}

port_in_use() { (exec 3<>"/dev/tcp/localhost/$1") 2>/dev/null; }

e2e() {
  # A run of some tests keeps the other tests' screenshots.
  [ $# -gt 0 ] || rm -rf "$root/web/e2e/evidence"
  # A port of this worktree's own, from its path, and the next free one if that's taken.
  local port=$((4400 + $(printf '%s' "$root" | cksum | cut -d' ' -f1) % 500))
  start_heavy_run e2e 3
  while port_in_use $port; do port=$((port + 1)); done
  local before=$status
  run e2e env E2E_PORT=$port bash -c 'cd web && npx playwright test --reporter=line "$@"' e2e "$@"
  end_heavy_run
  [ $status = "$before" ] && evidence_alike
}

# Playwright sees which spec files changed, not which pages: no spec imports web/src.
e2e_of_the_branch() {
  local base
  base=$(cd "$root" && git merge-base origin/main HEAD)
  e2e --only-changed="$base" --pass-with-no-tests
  [ -z "$(cd "$root" && git diff --name-only "$base" -- web/src)" ] ||
    echo "note e2e ran only the changed spec files, and web/src changed too: run check.sh e2e <spec files> for those pages, unless that was done"
}

# A near-duplicate pair pr-evidence.sh would refuse shows now, not after another run; only after a passing one, once
# all their screenshots are there. EVIDENCE_ALIKE_LIMIT overrides the limit there too.
evidence_alike() {
  local names alike
  (cd "$root" && git fetch -q origin 2> /dev/null) || true
  names=$("$root/scripts/agent/evidence-names.sh" | tr '\n' ' ')
  [ -n "${names// /}" ] || return 0
  # A run of some tests may not have taken them all.
  local name
  for name in $names; do
    [ -n "$(find "$root/web/e2e/evidence" -name "$name.png" 2> /dev/null)" ] || return 0
  done
  # shellcheck disable=SC2086
  if alike=$(cd "$root/web" && node e2e/evidence-alike.mjs e2e/evidence "${EVIDENCE_ALIKE_LIMIT:-7}" $names 2>&1); then
    echo "ok   evidence-alike  $names"
  else
    echo "FAIL evidence-alike  merge each pair into one evidence() call, or give it a view that differs:"
    echo "$alike"
    status=1
  fi
}

docker_up() { docker info > /dev/null 2>&1; }

# The integration tests need Docker: start Docker Desktop when it's installed and down, and wait for it.
start_docker() {
  docker_up && return 0
  local desktop
  for desktop in "${LOCALAPPDATA:-}/Programs/DockerDesktop/Docker Desktop.exe" "/c/Program Files/Docker/Docker/Docker Desktop.exe"; do
    [ -f "$desktop" ] || continue
    echo "wait docker  starting Docker Desktop"
    powershell.exe -NoProfile -Command "Start-Process -FilePath '$(cygpath -w "$desktop")'" > /dev/null 2>&1
    local waited=0
    until docker_up || [ $waited -ge 180 ]; do
      sleep 5
      waited=$((waited + 5))
    done
    docker_up && return 0
  done
  return 1
}

dotnet_checks() {
  # A filter is the red-green loop: small, so it never waits.
  [ -n "${1:-}" ] || start_heavy_run dotnet 2
  local before
  before=$(fingerprint api)
  # After a failed build the tests would run on the build before it.
  run dotnet-build dotnet build SatisfactoryLedger.slnx -v q -nologo || { end_heavy_run; return; }
  [ "$before" = "$(fingerprint api)" ] || echo "note the build changed the API contract in api/; commit it, or undo what changed it"
  local filter=${1:-}
  if ! start_docker; then
    echo "FAIL docker  not running and couldn't be started: the integration tests are left out"
    status=1
    filter="${filter:+($filter)&}FullyQualifiedName!~IntegrationTests"
  fi
  if [ -n "$filter" ]; then
    run dotnet-test dotnet test SatisfactoryLedger.slnx --no-build -v q --nologo --filter "$filter" --ignore-exit-code 8
  else
    run dotnet-test dotnet test SatisfactoryLedger.slnx --no-build -v q --nologo
  fi
  end_heavy_run
}

# Also what a run killed for low memory leaves behind: its e2e server and Playwright with their browsers. Only test
# processes: the AppHost has `apphost.ps1 stop`.
stop() {
  (cd "$root" && powershell.exe -NoProfile -File "$(cygpath -w "$root/scripts/agent/checkout-processes.ps1")" stop-tests)
}

case "${1:-}" in
  spec) run spec bash -c "cd web && npx ng test --include '${2:?spec path}' --watch=false" ;;
  web) web ;;
  e2e) shift; e2e "$@" ;;
  dotnet) dotnet_checks "${2:-}" ;;
  all) web; dotnet_checks; e2e_of_the_branch ;;
  stop) stop ;;
  *) sed -n '2,13p' "$0"; exit 2 ;;
esac
exit $status

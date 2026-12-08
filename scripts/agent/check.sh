#!/usr/bin/env bash
# Runs the checks quietly: one line per check, and only the failing lines when one fails. The full log stays on disk.
# Usage: scripts/agent/check.sh <target> [arg]
#   spec <path>       one web spec, e.g. src/app/world/map/map-page.spec.ts
#   web               npm test, lint, typecheck, format
#   e2e               the Playwright page tests on recorded answers
#   dotnet [filter]   build, then dotnet test (with --filter when given; the integration tests need Docker)
#   all               web, dotnet, e2e
set -uo pipefail
root=$(git rev-parse --show-toplevel)
logs="$(git rev-parse --absolute-git-dir)/check-logs"
mkdir -p "$logs"
status=0

run() {
  local name=$1
  shift
  local log="$logs/$name.log"
  if (cd "$root" && "$@") > "$log" 2>&1; then
    echo "ok   $name  $(grep -E -o 'Tests +[0-9]+ passed[^|]*|Passed! +- Failed: +[0-9]+, Passed: +[0-9]+|[0-9]+ passed|[0-9]+ skipped' "$log" | tr '\n' ' ' | head -c 160)"
  else
    echo "FAIL $name  (full log: $log)"
    grep -E -v '^\[[0-9]+/[0-9]+\]' "$log" | grep -E -i -n 'fail|error|expected|received|^ +[0-9]+\) ' | grep -v -E 'Failed: +0|0 failed' | head -40
    status=1
  fi
}

web() {
  run web-test bash -c 'cd web && npm test --silent -- --watch=false'
  run web-lint bash -c 'cd web && npm run -s lint'
  run web-typecheck bash -c 'cd web && npm run -s typecheck'
  local before after
  before=$(cd "$root" && git diff --stat -- web | tail -1)
  run web-format bash -c 'cd web && npm run -s format'
  after=$(cd "$root" && git diff --stat -- web | tail -1)
  [ "$before" = "$after" ] || echo "note format changed files in web; commit them"
}

e2e() {
  rm -rf "$root/web/e2e/evidence"
  run e2e bash -c 'cd web && npm run -s e2e -- --reporter=line'
}

dotnet_checks() {
  run dotnet-build dotnet build SatisfactoryLedger.slnx -v q -nologo
  if [ -n "${1:-}" ]; then
    run dotnet-test dotnet test SatisfactoryLedger.slnx --no-build -v q --nologo --filter "$1" --ignore-exit-code 8
  else
    run dotnet-test dotnet test SatisfactoryLedger.slnx --no-build -v q --nologo
  fi
}

case "${1:-}" in
  spec) run spec bash -c "cd web && npx ng test --include '${2:?spec path}' --watch=false" ;;
  web) web ;;
  e2e) e2e ;;
  dotnet) dotnet_checks "${2:-}" ;;
  all) web; dotnet_checks; e2e ;;
  *) sed -n '2,9p' "$0"; exit 2 ;;
esac
exit $status

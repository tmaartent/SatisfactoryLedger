# Sourced by the scripts that ask an explicit integration test about the owner's world (owner-counts.sh, owner-times.sh).
#   on_owner_world <name> <test class> <variable for the output file> <save> [dotnet test argument...]
#     imports the save into the Testcontainers database (Docker), never the owner's own, and prints what the test wrote.
#     On a failure it prints the lines that say why, names the full log, and ends the script.

. scripts/agent/heavy-run.sh

on_owner_world() {
  local name=$1 class=$2 out_variable=$3 save=$4 out log
  shift 4
  out=$(mktemp)
  log="$(git rev-parse --absolute-git-dir)/check-logs/$name.log"
  mkdir -p "$(dirname "$log")"
  start_heavy_run "$name" 2 >&2
  if ! env OWNER_SAVE="$save" "$out_variable=$out" dotnet test --project tests/SatisfactoryLedger.Api.IntegrationTests "$@" -v q --nologo \
    --filter-class "*.$class" --explicit only > "$log" 2>&1 || [ ! -s "$out" ]; then
    echo "FAIL $name  (full log: $log)"
    grep -E -i -m 20 'error|fail|exception' "$log"
    exit 1
  fi
  cat "$out"
  rm -f "$out"
}

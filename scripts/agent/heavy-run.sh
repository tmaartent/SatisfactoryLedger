# Sourced by the scripts that run something heavy: the e2e tests, all .NET tests, the owner's-world counts.
# Heavy runs go side by side, whichever worktree they're in, as long as there is memory for them.
#   start_heavy_run <name> <GB>   starts at once, unless another heavy run is going and either less than <GB> of memory is
#                                 free or it's e2e too: two of those starve each other's browsers of WebGL. With nothing
#                                 to wait for it starts anyway, and says when memory is low and what holds it.
#   end_heavy_run                 lets a waiting one start (also when the script ends)

heavy_root=$(git rev-parse --show-toplevel)
# One file per run, named by its pid, that says what it is; its time is when the run started.
heavy_runs="$(cd "$heavy_root" && git rev-parse --path-format=absolute --git-common-dir)/heavy-runs"

# A build leaves no idle MSBuild workers behind (about 1 GB, for 10 to 15 minutes). The compiler server stays warm.
export MSBUILDDISABLENODEREUSE=1

start_heavy_run() {
  local reason said=''
  mkdir -p "$heavy_runs"
  trap end_heavy_run EXIT
  while :; do
    # One at a time decides, so two runs that start together don't both count the same free memory.
    until mkdir "$heavy_runs/deciding" 2> /dev/null; do
      [ -z "$(find "$heavy_runs/deciding" -maxdepth 0 -mmin +1 2> /dev/null)" ] || rmdir "$heavy_runs/deciding" 2> /dev/null || true
      sleep 1
    done
    reason=$(reason_to_wait "$1" "$2")
    [ -n "$reason" ] || echo "$1 of $(basename "$heavy_root")" > "$heavy_runs/$$"
    rmdir "$heavy_runs/deciding" 2> /dev/null || true
    [ -n "$reason" ] || break
    [ -n "$said" ] || echo "wait $1  $reason"
    said=yes
    sleep 15
  done
  note_low_memory "$1" "$2"
}

end_heavy_run() { rm -f "$heavy_runs/$$"; }

reason_to_wait() {
  local file others='' starting=''
  for file in "$heavy_runs"/[0-9]*; do
    [ -f "$file" ] && [ "${file##*/}" != $$ ] || continue
    # A dead run, or one that has been going for 45 minutes, is no reason to wait.
    if ! kill -0 "${file##*/}" 2> /dev/null || [ -n "$(find "$file" -mmin +45)" ]; then
      rm -f "$file"
      continue
    fi
    others="$others${others:+, }$(cat "$file")"
    [ -z "$(find "$file" -mmin -1)" ] || starting=yes
    if [ "$1" = e2e ] && grep -q '^e2e ' "$file"; then
      echo "$(cat "$file") is going"
      return
    fi
  done
  [ -n "$others" ] || return 0
  # What just started hasn't taken its memory yet.
  if [ -n "$starting" ]; then
    echo "$others just started: its memory use isn't known yet"
  elif [ "$(free_memory)" -lt $(($2 * 1024)) ]; then
    echo "too little memory beside $others"
  fi
}

# In MB; plenty when it can't be read.
free_memory() {
  local free
  free=$(powershell.exe -NoProfile -Command '[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1KB)' 2> /dev/null | tr -d '\r' || true)
  echo "${free:-999999}"
}

note_low_memory() {
  local free running
  free=$(free_memory)
  [ "$free" -lt $(($2 * 1024)) ] || return 0
  running=$(cd "$heavy_root" && powershell.exe -NoProfile -File "$(cygpath -w "$heavy_root/scripts/agent/checkout-processes.ps1")" running | tr -d '\r' || true)
  echo "low  memory  $((free / 1024)).$((free % 1024 * 10 / 1024)) GB free, $1 takes about $2 GB: it can fail or be stopped"
  [ -z "$running" ] || echo "$running" | sed 's/^/     could be stopped: /'
}

# Heavy runs share the memory

A tooling step for #327: the laptop (15 GB) kept running out of memory during checks. The owner asked for a way that doesn't make everything wait in line, so the runs got smaller, and waiting is the last resort.

## What was measured

| What | Memory |
|---|---|
| AppHost, from off to up | free memory from 5.4 to 0.7 GB; its Angular dev server holds about 2 GB, Docker 1.2 GB more than idle |
| Left behind by one `dotnet build` | about 1.6 GB: 15 to 20 MSBuild workers, and the compiler server's 0.6 GB |
| All .NET tests | about 1.7 GB at the lowest point |

| The same 88 page tests | Time | Lowest free memory |
|---|---|---|
| on `ng serve` | 73 s | 0.6 GB |
| on the production build, its 9 s build included | 58 s | 2.7 GB |

A full rebuild takes 27 s as it was, 31 s without lingering workers, 42 s without the compiler server too.

With all of it in place, the desktop page tests and all .NET tests ran side by side and passed, with 3.9 GB free afterwards and no idle workers.

## What was built

- **Page tests run on the production build.** Playwright builds the app into `dist/e2e` and serves it with `web/e2e/serve.mjs`, locally and in CI.
- **The full page test run is CI's.** Locally the spec files of the changed pages run, on all four devices, which also takes the PR's screenshots. `check.sh all` runs the spec files the branch changed, and says so when `web/src` changed too, because Playwright can't tell which pages that touches.
- **`scripts/agent/heavy-run.sh`**, sourced by `check.sh` and `owner-counts.sh`. `start_heavy_run <name> <GB>` waits only beside another heavy run, and only when that leaves too little memory, started under a minute ago, or both are e2e. When memory is low with nothing to wait for, it starts and says `low  memory`, with what could be stopped.
- **No idle MSBuild workers** after a build by these scripts or by `apphost.ps1`. The compiler server stays warm.
- **Fixed on the way:** `owner-counts.sh` failed since the rail and train risk kinds lost `checked` in the API; it reads `notCheckedBecause` now.

## .NET points worth noticing

- **A build outlives its command.** MSBuild keeps its worker processes, and Roslyn its compiler server, for the next build, as the Gradle daemon does. `MSBUILDDISABLENODEREUSE=1` is Gradle's `--no-daemon` for the workers only.
- **An explicit test rots unseen.** `[Fact(Explicit = true)]` is JUnit's `@Disabled` that can still be asked for by name. It compiles with the rest, but JSON read by property name breaks only at run time.

## Design

`heavy-run.sh` owns whether something heavy may start. Its callers name themselves and what they need; the list of runs, a dead run and the memory query stay inside. Deletion test: without it, `check.sh` and `owner-counts.sh` each carry a copy.

## Shortcuts

None.

## Technical choices to overrule

- **Page test runs still take turns with each other:** two at once starve each other's browsers of WebGL.
- **A heavy run waits up to a minute for one that just started,** also with memory to spare: what that one will take doesn't show yet.
- **The journeys keep `ng serve`:** they run only in CI after a merge, and need its proxy to the API.
- **Low memory is said, not refused,** because the figures are rough and a smaller run may fit.
- **The levels:** 3 GB for e2e, 2 GB for .NET and the owner's-world counts.
- **A filtered `dotnet` run never waits.**
- **A run counts for 45 minutes at most,** so a hung one doesn't hold up the rest.
- **Playwright never reuses a server that already runs:** it would serve an older build.

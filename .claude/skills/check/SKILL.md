---
name: check
description: Run this repo's tests, lint, typecheck or e2e through one quiet script. Use whenever you run a check in this repo, in a red-green loop or before a commit.
---

Run `scripts/agent/check.sh <target>` from the repo or worktree root (the Bash tool):

| Target | When |
|---|---|
| `spec <path>` | the red-green loop on a web spec, e.g. `spec src/app/world/map/map-page.spec.ts` |
| `dotnet <filter>` | the red-green loop on .NET tests, e.g. `dotnet FullyQualifiedName~DesignRisks` |
| `web` | before a commit that touches `web/`: test, lint, typecheck, production build (the only step that checks the stylesheet budgets), format |
| `e2e <args>` | the red-green loop on page tests, with `playwright test`'s arguments, e.g. `e2e pipe-design`, `e2e pipe-design.spec.ts:445 --project=desktop` |
| `e2e <spec files>` | before a commit that changes what a page calls or shows: the spec files of the pages it touches, on all devices; it retakes their `evidence()` screenshots |
| `e2e` | a change every page shares (the shell, the theme, the recorded answers); otherwise the full run is CI's |
| `dotnet` | before a commit that touches `src/` or `tests/` (starts Docker Desktop for the integration tests, or says it left them out) |
| `all` | `web`, `dotnet` and the page tests in the spec files the branch changed (a `note` says when `web/src` changed too: run those pages' spec files yourself): once per spec run, on the integration branch after the review's fixes are merged (`spec-run`); a branch outside a spec run: once, before reporting it done |
| `stop` | a test run that hangs, or one Claude Code killed for low memory: stops this worktree's own test hosts, e2e server and Playwright with its browsers, and leaves the other worktrees' runs and the AppHost going |

Each worktree runs e2e on a port of its own. Heavy runs (e2e, `dotnet` without a filter, `owner-counts.sh`, `owner-times.sh`) go side by side; one says `wait` only beside another that leaves too little memory or has just started, and e2e also waits for e2e. `low  memory` means the run may be stopped or fail on resources: it names what could be stopped, such as this checkout's AppHost; ask the owner before stopping theirs, and leave another worktree's e2e server alone: its run may be going. Each check prints one `ok` or `FAIL` line, and after a `FAIL` only the failing lines. When those lines don't explain the failure, read the log it names, starting with a `grep` or a `tail` rather than the whole file. A `note` after `web` means format changed files: commit them.

An e2e `FAIL` that a second run passes is a **flake** or a starved machine, never nothing. Tell them apart before going on: run only that test, `scripts/agent/check.sh e2e <spec>:<line> --project=<project> --retries=0 --repeat-each=12 --workers=6`. Any failure in the twelve is a flake: fix it, or open an issue with the failure and its trace (`test-results/<test>/trace.zip`). Twelve passes, while the full run failed on resources (WebGL context, a font from the network) with memory short: the machine; say so with the twelve passes.

## Outside check.sh

```bash
dotnet build SatisfactoryLedger.slnx
dotnet test SatisfactoryLedger.slnx   # the integration tests need Docker Desktop running (Testcontainers)
cd web && npm test | npm run build | npm run lint | npm run format
cd web && npm start   # the dev server with live reload, on 4200 while the AppHost is stopped; the app itself: skill apphost
cd web && npm run typecheck   # templates, specs and e2e: tsc --noEmit alone skips the templates
npm run e2e:stack   # the journeys, against the running AppHost's API; they build the web app themselves
```

**The test worlds' stored analyses** are written anew only after a deliberate change to the solver or the analysis version, and then the diff is read: `REGENERATE_ANALYSIS_FIXTURES=1 dotnet test tests/SatisfactoryLedger.World.Simulation.Tests`. Never to make a failing test pass.

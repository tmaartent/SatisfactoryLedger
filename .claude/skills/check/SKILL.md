---
name: check
description: Run this repo's tests, lint, typecheck or e2e through one quiet script. Use whenever you run a check in this repo, in a red-green loop or before a commit.
---

Run `scripts/agent/check.sh <target>` from the repo or worktree root (the Bash tool):

| Target | When |
|---|---|
| `spec <path>` | the red-green loop on a web spec, e.g. `spec src/app/world/map/map-page.spec.ts` |
| `dotnet <filter>` | the red-green loop on .NET tests, e.g. `dotnet FullyQualifiedName~DesignRisks` |
| `web` | before a commit that touches `web/`: test, lint, typecheck, format |
| `e2e` | before a commit that changes what a page calls or shows; it clears and retakes the `evidence()` screenshots |
| `dotnet` | before a commit that touches `src/` or `tests/` (starts Docker Desktop for the integration tests, or says it left them out) |
| `all` | once per spec run, on the integration branch after the review's fixes are merged (`spec-run`); a branch outside a spec run: once, before reporting it done |
| `stop` | a test run that hangs: stops this worktree's own `dotnet` and test host processes, and leaves the other worktrees' runs going |

Each worktree runs e2e on a port of its own, and one e2e run on the machine at a time (`wait e2e` while another holds it), so an e2e failure is real, not a neighbour's. Each check prints one `ok` or `FAIL` line, and after a `FAIL` only the failing lines. When those lines don't explain the failure, read the log it names, starting with a `grep` or a `tail` rather than the whole file. A `note` after `web` means format changed files: commit them.

## Outside check.sh

```bash
dotnet build SatisfactoryLedger.slnx
dotnet test SatisfactoryLedger.slnx   # the integration tests need Docker Desktop running (Testcontainers)
cd web && npm start | npm test | npm run build | npm run lint | npm run format
cd web && npm run typecheck   # templates, specs and e2e: tsc --noEmit alone skips the templates
npm run e2e:stack   # the journeys, against the running AppHost
```

**The test worlds' stored analyses** are written anew only after a deliberate change to the solver or the analysis version, and then the diff is read: `REGENERATE_ANALYSIS_FIXTURES=1 dotnet test tests/SatisfactoryLedger.World.Simulation.Tests`. Never to make a failing test pass.

# Working agreement for Claude

This is a **learning project**. The owner's goal is to learn how .NET, ASP.NET Core and C# differ from Java/Spring and TypeScript. Claude does most of the implementation; the owner decides the domain and reviews the work.

## Workflow: Matt Pocock's skills

Work follows the `mattpocock-skills` plugin, and its skills are the reference: `grill-with-docs → to-spec → to-tickets → implement` (or `implement-spec`) `→ code-review → retro`. Where this file and a skill differ, the skill wins; this file only adds what the project needs on top.

- **The owner decides the domain:** business rules, modelling choices and ADR decisions, settled through `/grill-with-docs`. Technical choices with a sensible default may be made, but are named in the step log so the owner can overrule them.
- **Seams in an `/implement-spec` run** are the ones named in the spec or its tickets; they count as agreed for `tdd`.
- **An `/implement-spec` run** follows the `spec-run` skill for its mechanics (set-up, implementer prompts, merges); every check goes through the `check` skill.
- **Repeatable work gets a script.** When a task repeats across runs, script it under `scripts/agent/` and point a skill at it, so no run works it out again.
- **Reviews** run `/code-review`, which reads `CODING_STANDARDS.md`, on any PR that changes code: its spec reviewer on the main model, its standards reviewer on `model: sonnet`. A docs-only or test-only PR goes without one.
- **Pull requests** are opened with `/pr`: call the Skill tool with it every time, for each PR, even when the user doesn't type it. A visible change follows the `page-evidence` skill: features asserted in a Playwright journey test, one screenshot per view that looks different as the PR's evidence.
- **`/improve-codebase-architecture`** runs every ten step logs, or sooner when one concept spreads over more than three files. Its cards go into `docs/architecture/reviews/<date>.md`; the step that does a card updates its **Status:** line (its step log, branch: GitHub links the branch to its PR).
- **A run that stops partway** ends with `/handoff`.

## Explaining .NET

- **Owner's background:** experienced with DDD, TDD, Java/Spring, Python, databases and unit testing; new to .NET. Explain .NET by mapping it to the Java/Spring equivalent (see `docs/guide/from-java-spring.md`), and don't re-explain DDD or TDD.
- **Each step gets a log**, `docs/guide/log/<YYYY-MM-DD>-<step>.md` named by the day it starts (the numbered logs are older steps), summarised in the reply: what was built, how, which files, and the .NET / ASP.NET Core / C# points worth noticing, each mapped to Java/Spring (and TypeScript where useful). Its **Design** section names the module that owns the concept, whether its interface changes, and what the deletion test says about anything new. A docs-only or test-only step gets a short log: what changed and why.
- **Quirks go into `docs/guide/primer.md`:** anything that surprises someone coming from Java or TypeScript, and every new term, pointing to exact file and section names.

## Project conventions

- Architecture: modular monolith, see `docs/architecture/overview.md` and the ADRs in `docs/adr/`.
- Commits: Conventional Commits. No AI co-author lines.
- Pull requests: no AI attribution in the description: no "Generated with Claude Code" line and no Claude session link.

## Commands

```bash
scripts/agent/check.sh spec <path> | dotnet [filter] | web | e2e | all   # quiet: one line per check, failing lines only
dotnet build SatisfactoryLedger.slnx
dotnet test SatisfactoryLedger.slnx   # the integration tests need Docker Desktop running (Testcontainers)
dotnet run --project src/SatisfactoryLedger.AppHost
powershell -NoProfile -File scripts/agent/apphost.ps1 start | stop | status   # the AppHost of this checkout, outside Claude Code's shell: prints the app, the dashboard link and the log
# After a deliberate change to the solver or the analysis version: write the test worlds' stored analyses anew, then read the diff
REGENERATE_ANALYSIS_FIXTURES=1 dotnet test tests/SatisfactoryLedger.World.Simulation.Tests
# The Assistant's eval set (ADR-0035): Docker with the GPU, the AppHost's Ollama volume; --case writes a trial to the git-ignored trials/
dotnet run --project tools/SatisfactoryLedger.Assistant.Evals -- [--case <name>] [--baseline]
# After a change to the checks only: grade a committed run anew, without the model
dotnet run --project tools/SatisfactoryLedger.Assistant.Evals -- --regrade evals/explain-a-finding/runs/<run>.json [--baseline]
cd web && npm start | npm test | npm run build | npm run lint | npm run format
cd web && npm run typecheck   # templates, specs and e2e: tsc --noEmit alone skips the templates
npx ng test --include src/app/<path>.spec.ts --watch=false   # one web spec
npm run e2e | npm run e2e:stack   # pages on recorded answers | journeys, against the running AppHost
```

A clone needs `git config core.hooksPath .githooks` once: its `commit-msg` hook refuses a commit with AI attribution, as CI does. A new git worktree needs `git submodule update --init` before it builds; removing one takes `git worktree remove --force`, once its submodule shows no changes. To put a worktree's branch on the integration branch, use `git switch -C <branch> <integration-branch>`: a global git guardrail blocks `reset --hard`, `branch -D`, `push --force` and a push to a branch whose PR is merged.

Claude may stop and restart the AppHost whenever a step needs it, through `scripts/agent/apphost.ps1`: Claude Code stops its own background commands when memory runs low, and an AppHost started by the script outlives that.

## Agent skills

### Issue tracker

Issues live in GitHub Issues on `tmaartent/SatisfactoryLedger`, through the `gh` CLI. See `docs/agents/issue-tracker.md`. From PowerShell, shape `gh` output with `--template`, or run `gh … --jq` in the Bash tool: PowerShell 5.1 breaks the quotes inside a `--jq` filter.

### Triage labels

The five default labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` at the root and the ADRs in `docs/adr/`. See `docs/agents/domain.md`.

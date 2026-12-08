# Step 170 · Scripts for the repeated work of a run

## What changed

- `scripts/agent/check.sh` runs a check quietly: one `ok`/`FAIL` line per check, and only the failing lines, with the full log under the worktree's git dir. Targets: one web spec, .NET tests with a filter, the whole web app, e2e, all.
- `scripts/agent/worktree-setup.sh` puts a worktree on a new branch from the integration branch: submodule, hooks, `npm ci` when needed, the generated client.
- `scripts/agent/merge-ticket.sh` merges a ticket branch into the integration branch in a throwaway worktree and pushes it. It fast-forwards when it can, and on a conflict it changes nothing and exits 2.
- Two skills point to them. `check` covers every check. `spec-run` covers the mechanics of an `/implement-spec` run: one implementer for tickets on the same files, the prompt template, merging without an agent, cleanup.
- `CLAUDE.md` points to both skills and to scripting repeatable work.

## Why

The spec #204 run spent most of its subagent tokens on start-up, full test output and working out the same git steps each time. The #205 merger agent used about 40k tokens for two git commands. The scripts make those steps deterministic, and the skills make agents reach for them.

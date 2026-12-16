# 2026-12-16 · What the arrangement-run spec's run taught the next one

Tooling and standards only. These come from the retro of spec #319 (PR #323), approved by the owner.

- **`check.sh stop`:** stops the test hosts whose command line names a file under this worktree's path. Run from the main checkout, it leaves out the paths under `.claude/worktrees`, and it leaves the AppHost to `apphost.ps1 stop`. In #319, one implementer force-killed a `dotnet.exe` without checking whose it was, while another worktree's tests were running. The `check` skill and `spec-run`'s implementer prompt now name `stop` for a stuck test run.
- **`spec-run`, exploration:** a `general-purpose` agent writes the notes file itself and reports only the path. An `Explore` agent can't write files, so its notes came back through the orchestrator's context and were written out a second time.
- **`spec-run`, review:** the fixed point is `origin/main`. #319's review was pinned past its docs commit, and the standards reviewer then reported the glossary and ADR text as missing.
- **`spec-run`, evidence:** `check.sh all` runs once the review's fixes are merged, with no agent beside it. #319's first full run was stopped for low memory next to the two reviewers.
- **`CODING_STANDARDS.md`, a new *Messages* section:** a state change starts from the state it expects. #319's tickets each held alone, but together a late proposal could turn a run failed as *interrupted twice* back into a ready one.

## Technical choices to overrule

- **Only test hosts, matched by path.** A test host's command line carries its test assembly's path, so it matches. The path ends in a separator, so `agent-a1` doesn't match `agent-a10`. `dotnet test` itself carries no path and ends once its host is stopped. The AppHost and the shared build servers are left running.
- **The new rule is a judgement call for the reviewer.** No linter can tell which state a handler expects.

## What changed after review

- `stop` matched a path with no separator at its end, so `agent-a1` stopped `agent-a10`'s runs too. It also matched every `dotnet` process, so from the main checkout it would have stopped the AppHost. It now matches test hosts only, under the path with a separator, and says how many it stopped.

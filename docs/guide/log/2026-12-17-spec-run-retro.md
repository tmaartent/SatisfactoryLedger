# 2026-12-17 · What the arrangement-run spec's run taught the next one

Tooling and standards only. These come from the retro of spec #319 (PR #323), approved by the owner.

- **`check.sh stop`:** stops the `dotnet` and test host processes whose command line names this worktree's path. Run from the main checkout, it leaves out the paths under `.claude/worktrees`. In #319, one implementer force-killed a `dotnet.exe` without checking whose it was, while another worktree's tests were running. The `check` skill and `spec-run`'s implementer prompt now name `stop` for a stuck test run.
- **`spec-run`, exploration:** a `general-purpose` agent writes the notes file itself and reports only the path. An `Explore` agent can't write files, so its notes came back through the orchestrator's context and were written out a second time.
- **`spec-run`, review:** the fixed point is `origin/main`. #319's review was pinned past its docs commit, and the standards reviewer then reported the glossary and ADR text as missing.
- **`spec-run`, evidence:** `check.sh all` runs once the review's fixes are merged, with no agent beside it. #319's first full run was stopped for low memory next to the two reviewers.
- **`CODING_STANDARDS.md`, a new *Messages* section:** a state change starts from the state it expects. #319's tickets each held alone, but together a late proposal could turn a run failed as *interrupted twice* back into a ready one.

## Technical choices to overrule

- **A process is the worktree's when its command line names the worktree's path.** Test hosts carry their test assembly's path, so they match. The shared MSBuild and Roslyn build servers don't carry it, so they're left running. This was checked with no stuck run to stop, so the first real use is the test.
- **The new rule is a judgement call for the reviewer.** No linter can tell which state a handler expects.

---
name: spec-run
description: This repo's mechanics for an /implement-spec run: the integration branch, implementer prompts, merging ticket branches, cleanup. Use alongside implement-spec, from its first step.
---

The plugin's `implement-spec` decides what happens; this skill fixes how, so a run spends no tokens working it out. All scripts run with the Bash tool.

## Resuming

When the spec already has an integration branch or a PR, start from `scripts/agent/run-state.sh <spec>`: it prints each ticket as merged, on a branch or not started, and every branch and worktree holding work not yet merged, pushed or not. Carry on from there, then go to **Implementers**, **Merging** or **Evidence**, whichever comes next.

## Set-up

1. Read the spec and its tickets with `gh issue view <n> --json title,body --jq '.title, .body'`. The tickets list the spec under **Parent**; blockers are in each ticket's **Blocked by** or GitHub's dependencies.
2. Create the integration branch `feat/<spec>-<slug>` from `origin/main` (or from a docs branch the spec names) with `git switch -c <branch> --no-track origin/main`, and push it with `git push -u origin <branch>`, so it tracks itself and the owner's `git pull` brings the run's merges. The spec's number in its name makes the session-start note list the spec as in progress for every other session.
3. Explore once: one `general-purpose` agent that writes its notes, with line numbers, to `<scratchpad>/notes/<spec>-exploration.md` itself and reports only the path and five lines. Every implementer reads them instead of exploring again.

## Implementers

Give tickets that extend the same module (CLAUDE.md, *Deep modules*), or edit the same large files (for example a page's component, template and spec), to **one** implementer, one ticket after the other; run tickets in parallel only when their files differ. Each implementer runs with `isolation: worktree` in the background, with a prompt of pointers.

Pick the model per ticket. `model: sonnet` when the ticket follows a pattern the code already has, named in the notes: docs-only, a fixture or test-only change, a tile, chip or text beside existing ones, a mechanical refactor. The main model when it needs judgement the code doesn't show yet: a new domain rule or graph walk, 3D rendering, a contract that crosses layers, a ticket whose acceptance criteria leave room to read the spec wrongly, a ticket whose tests **move** to a new home. Unsure: the main model.

An implementer cut off partway (a session limit, a crash) is resumed with `SendMessage`, which keeps its context and worktree; a fresh agent would redo its work.

```text
Implement ticket #<n> of spec #<spec>, repo tmaartent/SatisfactoryLedger (`gh issue view <n>`, `gh issue view <spec>`).
Read CLAUDE.md, CODING_STANDARDS.md and the notes at <notes path>. Read code by `Grep` and line ranges (`Read` with offset/limit), never a whole large file; keep command output to the failing lines.
Change files with Edit and Write, a commit message too (Write it, then `git commit -F <file>`); run each command from the worktree root, without `cd`, one `git` command a call: the isolation refuses what it can't prove stays in the worktree (skill `worktrees`).
1. `scripts/agent/worktree-setup.sh feat/<n>-<slug> <integration branch>`
2. Skill `mattpocock-skills:tdd`. In the loop use skill `check` (`check.sh spec <path>` / `check.sh dotnet <filter>`), never the full suites. A stuck test run: `check.sh stop`, which stops this worktree's processes and leaves the other worktrees' runs going.
3. A visible change: skill `page-evidence` (features asserted in one journey test per page, a screenshot per view that looks different).
4. Step log docs/guide/log/<today, YYYY-MM-DD>-<slug>.md; quirks into docs/guide/primer.md. Name technical choices under "Technical choices to overrule".
5. Run only the checks the ticket's changes touch: `check.sh dotnet` for .NET, `check.sh web` for web/src, `check.sh e2e <spec files>` for the pages it changes; none for docs only. Each worktree gets its own e2e port, and e2e runs wait for each other, so a failure is real: fix it, don't rerun it away. Then commit (Conventional Commits, no AI attribution).
6. `git fetch origin && git merge origin/<integration branch>`; if the merge brought code, rerun the checks of step 5.
Report in under 15 lines: branch, commits, check results, choices named, each test moved (old name → new file), and each user story the ticket names: met, or why not.
```

## Merging

When an implementer reports done, merge it yourself, with no merger agent:

```bash
scripts/agent/merge-ticket.sh <ticket branch> <integration branch>
```

Exit 0 prints the new tip. Exit 2 lists the conflicting files and changes nothing: send the implementer back (`SendMessage`) to merge the integration branch and resolve them. Exit 3: the merge is clean but the side both branches changed (.NET or web) no longer builds; it pushes nothing and prints the errors, so send the implementer back the same way. After the first merge, open the draft PR with skill `mattpocock-skills:pr`, closing the spec, every ticket, and the issue the spec came from (its "From #n" line).

## Review

Review the whole PR: the fixed point is `origin/main`, so a docs commit the integration branch started from is part of the diff. Give the spec reviewer the decisions made during the run (the owner's answers, a ticket line set aside for a standard), so it doesn't report them as missing.

## Evidence

Once the review's fixes are merged, run `scripts/agent/check.sh all` once on the integration branch, with no agent running beside it. The full page test run is CI's, on the PR.

When the spec asks for the owner's-world counts, take them after the last merge with `scripts/agent/owner-counts.sh <save>` (Docker; one line per kind), in a worktree on `origin/main` for before and on the integration branch for after, and record both in the last ticket's step log. Copy the save to the scratchpad first and pass that copy both times: the game rotates its autosaves, so the newest one can change between the two runs.

When a spec or ticket asks how long an answer takes on the owner's world, `scripts/agent/owner-times.sh <copy of the save>` (Docker, about 2 minutes) times the map and foundations answers and the slabs alone, with each answer's size as sent. Run it on each branch for before and after, on a copy the owner allowed, and never commit the save. With a folder in the scratchpad as second argument it keeps the two answers there, and `scripts/agent/owner-drawing.sh <folder>` then times the map drawing them, with and without foundations, in this checkout's app on the page tests' recorded answers: no AppHost needed (about 3 minutes).

For a visible change, after the last merge, follow skill `page-evidence`, **The PR's evidence**, on the integration branch.

The owner runs the app from the main checkout: keep it on the integration branch itself (`git switch <integration branch>`, `git pull --ff-only`), so their `git pull` brings the latest merge.

Last, `scripts/agent/pr-ready.sh <pr>`: it merges `main` in (exit 2 names the conflicts to resolve), waits for every CI check and marks the PR ready only when they pass (exit 1 names the failing ones: fix them, then run it again). The run is done when it prints the PR ready.

## Cleanup

Once a ticket branch is merged, `scripts/agent/remove-ticket.sh <ticket branch> <integration branch>`, in the background (removing a built worktree takes minutes): it removes the worktree and deletes the ticket branch and the `worktree-agent-<id>` branch its isolation made, only when they're in the integration branch. Once the PR is merged, `scripts/agent/unclaim.sh <spec>` takes the `in-progress` label off the spec and its tickets.

---
name: spec-run
description: This repo's mechanics for an /implement-spec run: the integration branch, implementer prompts, merging ticket branches, cleanup. Use alongside implement-spec, from its first step.
---

The plugin's `implement-spec` decides what happens; this skill fixes how, so a run spends no tokens working it out. All scripts run with the Bash tool.

## Set-up

1. Read the spec and its tickets with `gh issue view <n> --json title,body --jq '.title, .body'`. The tickets list the spec under **Parent**; blockers are in each ticket's **Blocked by** or GitHub's dependencies.
2. Create the integration branch `feat/<slug>` from `origin/main` (or from a docs branch the spec names) and push it.
3. Explore once: one `Explore` agent, whose notes you save to `<scratchpad>/notes/<spec>-exploration.md` with line numbers. Every implementer reads them instead of exploring again.
4. Number the step logs: the next free `docs/guide/log/NN-*.md` on `origin/main`, one per ticket, given to each implementer.

## Implementers

Give tickets that edit the same large files (for example a page's component, template and spec) to **one** implementer, one ticket after the other; run tickets in parallel only when their files differ. Each implementer runs with `isolation: worktree` in the background, with a prompt of pointers:

```text
Implement ticket #<n> of spec #<spec>, repo tmaartent/SatisfactoryLedger (`gh issue view <n>`, `gh issue view <spec>`).
Read CLAUDE.md, CODING_STANDARDS.md and the notes at <notes path>; read only the file ranges the notes point to.
1. `scripts/agent/worktree-setup.sh feat/<n>-<slug> <integration branch>`
2. Skill `mattpocock-skills:tdd`. In the loop use skill `check` (`check.sh spec <path>` / `check.sh dotnet <filter>`), never the full suites.
3. A visual change: one e2e page test per feature the owner can see (a list, a toggle, a popup, a phone layout), each calling `evidence(page, '<feature>')` (web/e2e/test.ts) at the moment that shows it; the e2e run saves a screenshot per device.
4. Step log docs/guide/log/<NN>-<slug>.md; quirks into docs/guide/primer.md. Name technical choices under "Technical choices to overrule".
5. `scripts/agent/check.sh all`, then commit (Conventional Commits, no AI attribution; from PowerShell `git commit -F <file>`).
6. `git fetch origin && git merge origin/<integration branch>`, then `check.sh all` again if the merge brought anything.
Report in under 15 lines: branch, commits, check results, choices named.
```

## Merging

When an implementer reports done, merge it yourself, with no merger agent:

```bash
scripts/agent/merge-ticket.sh <ticket branch> <integration branch>
```

Exit 0 prints the new tip. Exit 2 lists the conflicting files and changes nothing: send the implementer back (`SendMessage`) to merge the integration branch and resolve them. After the first merge, open the draft PR with skill `mattpocock-skills:pr`, closing the spec and every ticket.

## Evidence

For a visual change, run `scripts/agent/check.sh e2e` on the integration branch after the last merge. Then run `scripts/agent/pr-evidence.sh <pr>`: it publishes the screenshots whose `evidence()` call the PR adds. Add names after the PR number for a page the PR changes whose test already calls `evidence()`. Put the table it prints in the PR's **Evidence** section, as the After: one column per device (Android, iPhone, tablet, mouse and keyboard).

## Cleanup

Remove each implementer worktree with `git worktree remove --force <path>` once its branch is merged, then delete its local branch with `git branch -d`.

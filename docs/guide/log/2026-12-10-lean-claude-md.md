# A lean CLAUDE.md

A docs-only step: `CLAUDE.md` is loaded into every conversation, so it keeps only what applies to every turn, and the rest moved into skills, which load when their task comes up. It went from 882 words to about 320.

| What moved | Where to |
|---|---|
| The step log, the primer, the owner's background, the architecture review every ten logs | new skill `step-log` |
| The commands outside `check.sh` and the rule for writing the stored analyses anew | skill `check`, **Outside check.sh** |
| The Assistant's eval commands | new skill `assistant-evals` |
| Worktrees, the hooks path, the git guardrail | new skill `worktrees` |
| Running the AppHost | skill `apphost` (#296) |
| The PowerShell `--jq` quirk of `gh` | `docs/agents/issue-tracker.md` |

What stays: the learning project and who decides what, the workflow and which skill each part goes through, the conventions on commits and PRs, and the pointers the `mattpocock-skills` read under **Agent skills**. Each moved rule has a one-line pointer left in **Workflow**, so a skill that doesn't load by its description is still named.

The `worktrees` skill names a quirk met while writing it: the global git guardrail matches its blocked commands anywhere in a shell command, so a heredoc that writes a file mentioning them is refused; the Write tool isn't.

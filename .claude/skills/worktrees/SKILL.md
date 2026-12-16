---
name: worktrees
description: Setting up, switching and removing git worktrees and branches in this repo, and what the git guardrail blocks. Use when creating or removing a worktree, moving a branch, or when a git command is refused.
---

- **A new worktree:** `scripts/agent/worktree-setup.sh <branch> <base>` puts it on a fresh branch from `origin/<base>`, initialises the submodule, sets the hooks and installs the web packages. A branch named `<kind>/<n>-<slug>` claims issue `<n>` with the `in-progress` label; name the branch that way for issue work, and leave an issue alone that the session-start note lists as *in progress elsewhere*. By hand: `git submodule update --init` before it builds.
- **A session already isolated in `.claude/worktrees/<name>`:** every git command stays in that worktree, the main checkout included. Run `worktree-setup.sh <branch> main` there before reading or copying anything, and delete the `worktree-<name>` branch the isolation made with `git branch -d`. Main's latest, there: `git fetch origin` and `git switch --detach origin/main`. One git command per shell call: the isolation refuses a compound command it can't verify.
- **A clone** needs `git config core.hooksPath .githooks` once: its `commit-msg` hook refuses a commit with AI attribution, as CI does.
- **Removing a worktree:** `git worktree remove --force <path>`, once its submodule shows no changes; then `git branch -d <branch>`.
- **The git guardrail** (global) blocks a hard reset, deleting an unmerged branch, a forced push and a push to a branch whose PR is merged; it matches those words anywhere in a shell command, even in text written to a file (write such text with the Write tool). To put a worktree's branch on another branch, use `git switch -C <branch> <integration-branch>`. Don't work around a refusal: say what was blocked.

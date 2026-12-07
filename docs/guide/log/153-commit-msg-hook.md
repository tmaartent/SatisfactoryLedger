# Step 153 · A commit hook for AI attribution

CI's "No AI attribution" job only sees a PR's commits and pushes to `main`. A commit on a throwaway branch (the pipe design prototype, 2026-12-07) carried a co-author line and a session link, which a harness reminder had asked for and CLAUDE.md forbids. Nothing caught it, since that branch never gets a PR.

**What changed:** `.githooks/commit-msg` runs the same `.github/scripts/no-ai-attribution.sh` on the message before the commit exists, leaving out git's own `#` comment lines. One rule, in one script, checked in two places. It's turned on once per clone with `git config core.hooksPath .githooks`; CLAUDE.md and `07-quality-and-delivery.md` say so.

**Checked:** a message with `Co-Authored-By: Claude …` is refused (`git commit` exits 1, nothing committed); one with the same line as a `#` comment passes.

| Git | Java / Spring world |
|---|---|
| **`core.hooksPath`**: points git at a checked-in hooks folder instead of the untracked `.git/hooks`. It's per clone, never pushed, so each clone opts in once. | The same as in any Java project; Maven and Gradle setups often wire it with a plugin (e.g. a `git-build-hook` plugin) so a build sets it for you. |

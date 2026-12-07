# Step 153 · A commit hook for AI attribution

CI's "No AI attribution" job only sees a PR's commits and pushes to `main`. A commit on a throwaway branch (the pipe design prototype, 2026-12-07) carried a co-author line and a session link, which a harness reminder had asked for and CLAUDE.md forbids. Nothing caught it, since that branch never gets a PR.

**What changed:** `.githooks/commit-msg` runs the same `.github/scripts/no-ai-attribution.sh` on the message before the commit exists, as git will keep it: the diff `git commit -v` adds below the scissors line is cut off, and `git stripspace --strip-comments` drops the comment lines, whatever `core.commentChar` is. One rule, in one script, checked in two places. It's turned on once per clone with `git config core.hooksPath .githooks`; CLAUDE.md and `07-quality-and-delivery.md` say so.

**Checked:** a message with `Co-Authored-By: Claude …` is refused (`git commit` exits 1, nothing committed), with or without a `-v` diff below it; the same line as a comment passes, as does a `-v` diff that contains it and a message of comments only.

## Review

The spec reviewer found that the first version checked the `-v` diff too: committing this very log with `git commit -v` would have been refused, since it quotes a co-author line. It also failed without a word on a message of comment lines only, and ignored `core.commentChar`. All three are fixed above. Left as they are: under `--cleanup=verbatim` git keeps comment lines in the message, and the hook doesn't check them; CI still does.

## Design

- **The module that owns the concept:** the rule lives in one place, `.github/scripts/no-ai-attribution.sh`. Its interface doesn't change: text on stdin, exit 1 with the lines that break the rule.
- **Deletion test:** delete the hook and the rule is checked only in CI, on PRs and pushes to `main`, which is how the prototype commit got through. It earns its place. It holds no rule of its own, only what git's message format needs (the scissors line and comments).

| Git | Java / Spring world |
|---|---|
| **`core.hooksPath`**: points git at a checked-in hooks folder instead of the untracked `.git/hooks`. It's per clone, never pushed, so each clone opts in once. | The same as in any Java project; Maven and Gradle setups often wire it with a plugin (e.g. a `git-build-hook` plugin) so a build sets it for you. |

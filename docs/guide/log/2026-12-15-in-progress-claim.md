# 2026-12-15 · A session sees which issues another one has started

Tooling only. The session-start note listed issues another session was already working on (#310 to #314, on draft PR #315) as ready to start.

- **The claim:** `scripts/agent/worktree-setup.sh` labels the issue a `<kind>/<n>-<slug>` branch names `in-progress` (new label). A failed `gh` call only warns.
- **The hook** (`.claude/hooks/session-start.ps1`) lists a ready issue as *in progress elsewhere*, with the sign it found, when it has the label, a branch on GitHub named `<kind>/<n>-…` (`git ls-remote`), or an open PR closing it. Branches and PRs come from GitHub, so sessions on another machine or in the cloud count too, and so do sessions that started before the label existed. It now takes about 4 s of its 20 s timeout.
- **Docs:** the label in `docs/agents/triage-labels.md`, the branch naming in skill `worktrees`.

## Technical choices to overrule

- **A label, not an assignee:** every session works as the same GitHub user, so an assignee says nothing a label doesn't.
- **The label isn't removed when work stops:** the PR's merge closes the issue. An abandoned branch keeps an issue *in progress* until the branch is deleted and the label taken off.
- **`/grill-with-docs` claims nothing:** only a branch does, since that is when work starts.

## What changed after review

- A failed or stalled `git ls-remote` (no credential prompt, `GIT_TERMINAL_PROMPT=0`) only loses the branch sign; before, under `$ErrorActionPreference = 'Stop'`, it dropped the whole note. Checked with an unreachable remote: the note prints, the PR sign still holds.
- The issue this checkout's branch names is listed as *this checkout's branch works on*, not as in progress elsewhere, so a session after `/clear` isn't told to leave its own issue alone.
- Each issue's signs are worked out once.
- Kept: a claimed issue that's also blocked shows only as in progress; a spec-run integration branch without a number claims its spec only once the draft PR closing it is open.

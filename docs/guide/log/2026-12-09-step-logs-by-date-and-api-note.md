# Step logs by date, and a note when the build changes the API contract

From the retro of spec #242, branch `chore/step-logs-and-api-check`.

## What changed

- **Step logs are named by the day they start**: `docs/guide/log/<YYYY-MM-DD>-<step>.md` (`CLAUDE.md`, and the implementer prompt in `.claude/skills/spec-run`). The spec-run step "number the step logs" is gone. The numbered logs keep their names; they are the older steps.
- **`check.sh dotnet` prints a note when the build changes `api/`**, as `check.sh web` does when the formatter changes files: "the build changed the API contract in api/; commit it, or undo what changed it". The build rewrites `api/openapi.json` whenever the API project builds again, and CI fails when `api/` differs from what is committed.

## Why

- **Numbers collided.** Every session took "the next free number", so sessions running side by side took the same one. `origin/main` has two logs each for steps 29, 153 to 161, 188 and 190. A date and a slug need nothing worked out, and two sessions collide only on the same day with the same slug.
- **The contract was checked in CI only.** Ticket #243 had to keep the API answer byte-identical, and its implementer checked `git diff api/` by hand. Now the check says so after every build that changes the contract: expected when the API changes on purpose, a warning when it shouldn't.

## Technical choices to overrule

- **The date the step starts**, not its PR number. An implementer writes its log before the PR exists, and a docs step may have no issue.
- **A note, not a failure.** A ticket that changes the API on purpose sees the note until it commits `api/`, as with the formatter's note. A failure would stop every such check run.
- **The ten-step rhythm of `/improve-codebase-architecture`** now counts step logs.

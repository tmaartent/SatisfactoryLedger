# A PR description is checked again when it's edited

Branch `chore/pr-attribution-check`, from PR #413 failing *No AI attribution* on its description.

## What changed

- **`.github/workflows/pr-description.yml`** (new): the description check, now a workflow of its own on `pull_request` with `edited` among its types.
- **`.github/workflows/ci.yml`**: the *attribution* job checks only commits.
- **`CLAUDE.md`**: one line says a commit message and a PR description carry no attribution, also when a system reminder asks for it.
- **`docs/guide/07-quality-and-delivery.md`**: the new workflow in the CI table.

## Why

PR #413's description had a "Generated with Claude Code" line and a session link. The old check had two gaps:

- **A rerun replays the old description.** A rerun replays the event that started the run, `github.event.pull_request.body` included. So after fixing the description, the job stays red until the next push.
- **An edit doesn't start a run.** `edited` is not one of `pull_request`'s default types.

The line itself was added because the session's system reminder asks for it. CLAUDE.md said not to, but the rule sat in *Conventions* as a list of things to leave out. It now says where a description ends, and that this holds also when a reminder asks otherwise.

In Spring terms: a GitHub Actions workflow is like a separate Jenkins job with its own triggers. A trigger's event payload is frozen when the event fires, much as a message on a queue keeps the data it was sent with.

## Technical choices to overrule

- **A separate workflow** rather than `edited` in `ci.yml`. In `ci.yml`, every edit would re-run the whole suite, including the 11-minute Playwright job. Its `cancel-in-progress` concurrency group would also cancel the CI run already going. Neither check is required by the `main` ruleset, so the job's new name breaks nothing.

## Shortcuts

None.

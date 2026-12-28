# A docs-only PR skips the build and the tests

**Kind:** other

Asked by the owner on 2026-12-28, on a PR of glossary terms and rules that ran everything. Branch `ci/docs-only-prs`.

## What changed

- **`.github/scripts/changes-code.sh`** says whether a list of changed files holds more than docs. When unsure it says code.
- **`.github/workflows/ci.yml`**: a **changes** job asks it, and **backend**, **frontend** and **e2e** run only when the PR changes code. On a docs-only PR a **rules** job runs the one test that reads the docs.
- **`docs/guide/07-quality-and-delivery.md`** describes both jobs.

## Points worth noticing

- A job skipped by its `if:` counts as passed for `gh pr checks` and `pr-ready.sh`. A path filter on the whole workflow (`paths-ignore`) would also have dropped the attribution check and the rules test.

## Shortcuts

None.

## Technical choices to overrule

- A push to `main` still runs everything, docs-only or not. A newer push there cancels the run before it, so a docs merge right after a code merge would leave that code unchecked.
- Markdown in `web/` counts as code, since Prettier checks it.

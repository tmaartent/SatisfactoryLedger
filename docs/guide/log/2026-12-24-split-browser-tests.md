# 2026-12-24 · The browser tests in two CI jobs

The job *Layout (Playwright)* came to its limit of 20 minutes on a slow runner and was cancelled, on pull request #446. `pr-ready.sh` then called that pull request green.

## What was built

- **Two jobs, each half of the tests** (`.github/workflows/ci.yml`): a matrix over Playwright's `--shard=1/2` and `2/2`. One half failing doesn't stop the other, and each uploads its own report.
- **`pr-ready.sh` reads each check's result.** `gh pr checks` exits 0 when a check was cancelled, and a job past its `timeout-minutes` ends as cancelled. The script went by that exit code alone. Now every check has to have passed or been skipped.

## Points worth noticing

- **A matrix** makes one job per value, as a parameterized JUnit test makes one test per argument. `fail-fast` is on by default and would cancel the other half at the first failure.

## Technical choices to overrule

- **Two halves, not one job per device.** Playwright divides by the number of tests, so going to three parts later only takes a longer list.
- **The limit stays at 20 minutes** per half, so a hanging run is still stopped.

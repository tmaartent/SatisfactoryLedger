---
name: page-evidence
description: Every feature the owner can see in the web app gets a Playwright page test that takes its screenshot as PR evidence. Use when building or changing anything visible in web/, and when writing that PR's Evidence.
---

## The rule

Each **feature** the owner can see (a list, a toggle, a popup, a marker, a phone layout) has its own Playwright page test in `web/e2e/`, on recorded answers. The test calls `evidence(page, '<feature>')` from `web/e2e/test.ts` at the moment that shows the feature. One feature, one test, one name. A changed feature gets its test updated, keeping its name.

## Writing the test

- Name the screenshot after the feature in kebab-case: `risk-popup`, `kind-unticked`.
- Bring the page into the state that shows the feature (tab open, kind unticked, marker clicked), assert it, then call `evidence()`.
- Every project (Android, iPhone, tablet, desktop) runs the test and saves its own shot. Gate a test with `phone(page)`, `touch(page)` or `tabLiesOverPage(page)` when the feature exists on some devices only; a skipped project shows as "–" in the table.
- When the recorded answers can't show the feature (a state a fresh import never produces), edit the answer in `web/e2e/fixtures/api.json` so it stays valid against the contract, and name that in the step log.
- Prior art: `web/e2e/layout.spec.ts`.

## The PR's evidence

1. `scripts/agent/check.sh e2e` takes the screenshots, after clearing old ones.
2. `scripts/agent/pr-evidence.sh <pr>` publishes the screenshots whose `evidence()` call the PR adds, and prints a table with a column per device. For a changed feature whose test already existed, add its name after the PR number.
3. Put the table in the PR's **Evidence** section as the After.

# Step 175 · One piece, not one pieces

## What changed

- A design risk's count of one says "piece": `SnapshotDesignRisks.ToResponse` picks "piece" or "pieces" by the count, so the popup reads "pipes only unpowered pumps lift: 1 piece". `DesignRisksTests.A_pump_without_power_says_how_many_pipes_only_it_lifts` now checks the unit. The recorded answers (`web/e2e/fixtures/api.json`) and the e2e test's expectation follow it.
- `scripts/agent/check.sh`:
  - `dotnet <filter>` no longer fails when the filter leaves a test assembly empty (exit code 8, "zero tests ran").
  - A failed e2e run shows its failures without Playwright's progress lines.
  - The format note only appears when format itself changed files.

## Why

The owner saw "1 pieces" in the PR's screenshots. The unit is worded where the API words it, so the web app stays a plain `value unit`.

# 2026-12-15 · The arrangement page's flaky fit test

#300: *shows the area of the run picked from the list, in the middle of the map* (`web/e2e/arrangement.spec.ts`) failed once on `phone-iphone` under load. Test-only step.

## What was found

- **Reproduced once** in the first 80 runs of the test (`--repeat-each=20 --workers=8`, every project), at the check after a run is picked from the list: the map's view didn't hold the west run's area. Not again in over 1,000 runs after it: 12 workers, the whole spec beside the 3D Pipe design tests, Chrome at 6× CPU throttling.
- **The frame doesn't resize after the fit.** A probe logging Leaflet's `resize` and `moveend` after picking a run showed one move (the fit) and no resize on any project, so a refit on resize, as the map page has (`fitAgain`), would answer a cause that isn't there.
- **The first check proved nothing.** The map starts at the whole world (`setView([0, 0], -3)`) before it fits the run, and at that view any area is "in view": the check *the near run's area is in view* passed at once, before the page had fitted it. A check made to fail on purpose with an area near the origin still passed. So the test could pick the west run while the page was still fitting the near one, the likely cause of the failure: two fits racing, the near one landing last.

## What was built

- **`expectFittedTo(page, area)`** replaces the three `expect.poll(within(...))` checks: the area is in view **and** the view is centred on it (within 50 m, as the test already asked of the west run after the pick), so the start view no longer passes. The test now waits for the near fit before it opens the run list.
- **On failure it says what the map was doing:** the error carries the map state (how many maps the page made, Leaflet's size and the frame's, the zoom, the area and the view), so the next failure in an ordinary `check.sh all` names its cause. Checked by making it fail on purpose:
  `map state: {"maps":1,"leafletSize":{"x":859,"y":572},"frame":{"width":859,"height":572,"top":204},"zoom":2.75,...}`
- **Under load:** the whole arrangement spec, `--repeat-each=10 --workers=8` on every project: 550 passed.

## .NET / TypeScript points worth noticing

- **`new Error(message, { cause })`**: ES2022's error cause, which the lint rule `preserve-caught-error` asks for when a caught error is rethrown as another. Java's `new RuntimeException(message, cause)`.

## Design

Test-only: the page is unchanged. `expectFittedTo` lives beside `shown` and `within` in the spec, the only one using them.

## Technical choices to overrule

- **The cause is named as likely, not proven:** the failure didn't come back to be caught with the map state. Should it come back, the error says what the map did.
- **Centred within 50 m**, the margin the test already used for the west run.
- **No change to the page** (no refit on resize), as nothing showed the frame resizing after a fit.

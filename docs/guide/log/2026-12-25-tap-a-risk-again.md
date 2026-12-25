# Tap a risk again

Two gaps left after the pipe risks learned to focus the map on a phone:

- With the sheet at full height, the map moved behind it, so a tap on a risk seemed to do nothing.
- A second tap on the same risk, after moving the map away, didn't bring the map back. Nor did a tap on another risk of the same piece.

## What was built

- **A pick that moves the map lowers a sheet at full height to half** (`SidebarTabs.lowerTheSheet`, called by `mapView`). This holds for everything that moves the map to one thing: a link, a factory, and a chosen train, vehicle or drone or one of their risks. The opening view on the whole world leaves the sheet alone. ADR-0033 has the rule.
- **A link clicked again shows its place again** (`linkedBuildable` in `map-page.ts`). This holds for the pipe risks, *Unused supply* and *Unknown supply*.

No .NET code changed.

## Angular points worth noticing

- **The router skips a navigation to the URL it is already on.** No input changes, so nothing recomputes. It does emit a `NavigationSkipped` event, which the map page listens to (primer, *Frontend*). Spring MVC has no such case: every click there is a new request.
- **A signal can be read only to depend on it.** `linkedBuildable` ignores the value of `linkClickedAgain()`; reading it makes the computed return a new view, and `mapView` shows every view it hasn't seen before.

## Design

- **`mapView`** owns what the map shows, so it also decides when the map must be uncovered. It gets one more ask, `uncover`, and doesn't know that a sheet exists.
- **`SidebarTabs`** owns the sheet's height. Without `lowerTheSheet`, the map page would have to know the heights.
- **The deletion test:** without `uncover`, the page would lower the sheet at every place that moves the map. `linkClickedAgain` can't go either: nothing else says that a link was clicked twice.

## Shortcuts

None.

## Technical choices to overrule

- **The sheet goes to half height, not closed**, so the list stays at hand for the next risk.
- **The rail, train, vehicle and drone risks lower the sheet too**, as they had the same gap. A second tap on one of those still clears the choice, as before.
- **Going back to a tab with a risk still picked lowers a full sheet as well**, because the map moves to that risk again then. The review of the PR pointed this out.

## Tests

- `map-page.spec.ts`: a link clicked again fits the map again and lowers the sheet. It failed before the fix.
- `map-view.spec.ts`, `sidebar-tabs.spec.ts`: when the map is uncovered, and the sheet's height.
- `e2e/pipe-design.spec.ts`: a risk tapped again after the map was dragged away, on a phone from full height.

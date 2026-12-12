# 2026-12-12 · Rails: the window of blocks is gone

The owner, 2026-12-12, on PR #302: the Trains tab's strip *Its route, block by block* (spec #271, ticket #279, the window of 11 blocks along the chosen train's route) served no purpose any more. The map shows the same blocks where they are, with the route outlined, and the risk list is the way into a problem: picking a risk zooms the map to it and draws the stopped train there. The strip's block numbers meant nothing outside it. Removed.

## What went

- **`world/rails/route-window.ts`** and its spec: `routeWindow`, `RouteFocus`, `RoutePart`, `WindowSize`.
- **`TrainsTab`**: the inputs `tracks` and `focus`, the `window` linked signal, `firstRiskAlong`, the wait cycle's marking of the strip (`cycleTracks`, `inCycle`), the strip's markup and styles. The risk list's order along the route stays.
- **`MapPage.routeFocus`**, and the `RailLayer` constructor's callback for a click on a track of the chosen route: a click on the route now does what a click on any track does.
- **Tests**: the four strip tests in `trains-tab.spec.ts`, the strip's check in the wait cycle test, and the window's steps and `route-window` screenshot in the Trains journey of `e2e/rails.spec.ts`.
- **BR-A26 and BR-A27** no longer mention it.

## .NET points worth noticing

None: a web-only change. On the Angular side, removing an `input()` from a component makes a template that still binds it (`[tracks]="…"`) a compile error, unknown property, much as a removed constructor parameter would in Java; the typecheck was what caught the one place a removed variable (`where`) was still read in the Playwright journey.

## Technical choices to overrule

- **Removed outright** rather than hidden behind a toggle.
- **A wait cycle** is still drawn on the map (yellow) and listed; only its marking in the strip went.

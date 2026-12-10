# 2026-12-09 · Rails: review fixes for rails and trains on the map

The code-review findings on the spec *Rails and trains on the map* (#271), PR #294. Branch `fix/271-review`, on the integration branch `feat/rail-map`.

## What changed, and why

- **A. Block boundaries at a switch (#274).** `RailLayout.NetworksOf` cut every join at a track end any signal guarded or observed, so a signal on one branch of a switch cut the other branch off the switch too. A signal now cuts only the joins between its own guarded and observed ends. `BlockTests`: a signal on one branch leaves the other branch in the switch's block, a signal on a switch's single side leaves its branches in one block, and a two-way pair at a switch still splits its branch both ways.
- **B. Rail networks told apart (#274, user story 13).** Since blocks got colours, networks differed only in the track tooltip. A track outside the largest rail network now has a light dashed edge (`#e0e0e0`, dashes `6 4`) instead of the dark one, with its legend entry "Track off the largest rail network (light dashed edge)". Asserted in the rail layer journey (`web/e2e/rails.spec.ts`), on the pipe test world's three rail networks.
- **C. "No route" and the legs not predicted agree (#277).** `TimetableOf` dropped a stop whose train station is gone while `RouteOf` counted it, so a two-stop train with one station gone said "it has no route" and listed a leg not predicted. `TimetableOf` now answers every saved stop, `null` where the train station is gone, and `RouteOf` walks it. The answer's `stops` are `TimetableStopResponse { trainStation: StopResponse | null }`; the Trains tab names a gone stop "a stop no longer built", as the legs already did. Tests: `TrainTests`, `RouteTests`, `RailsTests`, and `trains-tab.spec.ts` (the Ghost Run train).
- **D. The window centres on the visit clicked (#279).** `routeWindow` took the first visit of the clicked track, so a click on a block the route passes twice jumped to its first pass. It now takes the visit nearest the window's current centre (`near`, 0 at first), and answers its `centre`; `TrainsTab.window` is a `linkedSignal` that hands the last centre back in while the same train is shown. Unit spec beside `route-window.ts`.
- **E. Standards.** `RoutePrediction.StationPenaltyMetres`/`TieMetres` are private (no test needs them). `Block.IsPathBlock`, `TrainStation.IsTurnedRound`, `RailLayout.TimetableOf` and `FacingOf` all have callers in `SnapshotRails`. The greedy colouring moved into `BlockColours` (internal), fed from the `blockOf` field instead of a shadowing local. `PointInMetres` gained `Negated()`, `Dot()`, `Normalised()`, replacing the hand-written vector maths in `PlaceOf`, `FacingOf`, `Inward`, `EntryOf` and `IsTurnedRound`. `RailLayout` answers `Blocks` and `BlockOf(track)`, so `SnapshotRails.For` numbers the blocks once.
- **F. The train-route evidence on a tablet.** `clearOfTheLegendAndTheFocus` clicked a fixed corner of the map, which on the tablet held a Water Extractor whose tooltip stayed open. It now hovers a grid of spots from that corner on and clicks the first where nothing is drawn (Leaflet marks the canvas `leaflet-interactive` while the pointer is over a shape).

## Design

The rail layout (`World.Domain/Rails/RailLayout`) still owns blocks, timetables and routes. Its interface changes: `TimetableOf` answers `TrainStation?` per saved stop, and it gains `Blocks` and `BlockOf`. `BlockColours` passes the deletion test only weakly: it is one algorithm, kept apart so `RailLayout` reads as the layout and the colouring can change alone.

## Technical choices to overrule

- **B:** "the largest rail network" is network 0 (the networks are ordered by track count); every other network gets the light dashed edge. Alternatives: a colour per network, or dimming the others.
- **C:** a gone stop is a `TimetableStopResponse` with `trainStation: null` rather than a nullable array item, because the OpenAPI document doesn't mark a `List<T?>` item nullable.
- **D:** "nearest the current focus" is measured in visits from the window's last centre; a tie takes the earlier visit.
- **F:** the empty spot is searched on a 6 × 6 grid of the map.

## Checks

`check.sh dotnet`, `web`, `e2e` green.

## The pipe design journey pans back until the marker is there

The full e2e run on the integration branch failed once on phone-android in `pipe-design.spec.ts`: `panBack` dragged the map once and then only waited for the marker to come back, and the drag landed 2 px short (likely the drag now starting on a track of the rail layer, which is on by default). `panBack` now drags again inside its `toPass` until the marker is within 2 px. Test-only.

## Signals and switches only when zoomed in (the owner's review)

On the owner's world (1,074 signals, 818 switches) the triangles and dots buried the map when zoomed out. `RailLayer` now keeps signals and switches in a layer group of their own (`closeUp`), shown only from zoom `CloseUpFromZoom` (−1, about 2 m a pixel) and switched on `zoomend`; tracks, train stations, platforms and buffer stops stay at every zoom. The rails and markers journeys zoom all the way out and assert no signal or switch is drawn.

Technical choice to overrule: the threshold −1 (the map goes from −4 to 3). The owner found the signals good at a zoom near 0.

The full e2e run failed once on the tablet in `pipe-design.spec.ts:291` (`orangeAtTheFocus` found no orange after the sidebar collapsed). It passed eight times running alone and in the next full run: a timing race under load in re-centring the map after the sidebar collapses, as #276 saw, not this change.

## The rails key folded in the legend (CI's Layout job)

CI's Layout (Playwright) job had failed on every push since the rail markers were merged, always on the desktop project and never locally: the factory journey's click on a building timed out, and the pipe design journey found its popup "under something else". The traces named the culprit 239 times: `<div class="legend"> intercepts pointer events`. On a desktop the legend is always open, capped at 60% of the map's height; the eleven rail rows took it to that cap, and with the Linux fonts on the CI runner it reached over the building and the popup. On Windows it stopped just short, which is why `check.sh e2e` passed here.

The fix is in the page, not the tests, since a legend that covers the map gets in the owner's way as much as the test's: the rail rows sit in a `<details class="rails-key">` headed **Rails**, closed at first (`map-page.html`), so the legend is back to the size it had before the rails. The map page spec checks that it starts closed; the tracks journey opens it and sees the rows (`rails.spec.ts`).

**Technical choice to overrule:** closed at first on every device. Open at first, or remembered per viewer, would bring the cover back on a desktop.

## One tooltip on a train platform (the owner's review)

A freight or fluid platform is two things on the map: a building in the flow (a provider or a consumer, from the save reader's buildings) and a bar in its station's row on the rail layer. Both had a tooltip, and hovering a platform could show either. The owner kept the bar and its rail tooltip ("Freight platform 1 of 3 of Skövde") and dropped the building's: while the rail layer shows, a platform's building gets no tooltip (`map-page.ts`, `platformTooltipsOnTheRailLayer`, `trainPlatform`). With the rail layer off, or in a snapshot that doesn't hold the rails, the building's tooltip is back, since nothing else describes the platform then. The map page spec checks all three; the markers journey checks that hovering a platform shows one tooltip.

Leaflet's `isTooltipOpen()` throws on a shape that has no tooltip (`this._tooltip.isOpen()`), and the map asks every shape when it redraws, so it now asks `getTooltip()?.isOpen()` (primer).

**Technical choices to overrule:** fluid platforms go with freight ones, as they had the same two tooltips. The building's tooltip also said what the platform holds, its factory and its place in metres; the rail tooltip doesn't, yet.

The e2e run had one failure outside this change: `arrangement.spec.ts:282` on the iPhone, which passed four times out of four on its own.

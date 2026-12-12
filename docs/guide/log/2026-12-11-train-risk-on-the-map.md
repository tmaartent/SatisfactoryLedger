# A train risk's place shows it on the map

The owner asked for the coordinates of a risk on the Trains tab to be clickable, focusing the map on it. Added to PR #302.

## What was built

- **The Trains tab** (`trains-tab.*`): a risk with a place shows it as a button ("Signal at -3,080, -1,150"); clicking it sets the tab's new `picked` model, and `aria-pressed` marks the picked one. A risk without a place keeps plain text.
- **The map page** (`map-page.*`): `pickedTrainRisk` is bound two-way to the tab, and is cleared when another train is chosen (a `linkedSignal` on `chosenTrain`). With the Trains tab open, the map highlights it the way the Rail design tab highlights its picked risk: its tracks yellow, the signal it sits at (for a risk at a signal), a yellow ring at its place, and zooms to them.
- **`RailLayer.highlight`** takes a `PickedRisk` (the `tracks`, `signals` and `position` of a rail design risk) instead of a whole `RailDesignRiskResponse`, so both tabs use it. `shownOfTrainRisk` in the map page turns a train risk into one.
- **Tests:** `trains-tab.spec.ts` (clicking a place picks the risk; no button without a place) and the Trains tab journey in `web/e2e/rails.spec.ts` (clicking a passing siding's place draws the ring and zooms to it), with the shot `train-risk-picked`.

Files: `web/src/app/world/rails/trains-tab.ts`, `.html`, `.scss`, `.spec.ts`; `web/src/app/world/rails/rail-layer.ts`; `web/src/app/world/map/map-page.ts`, `.html`; `web/e2e/rails.spec.ts`.

## Design

- **Owner:** the web app's world map; no API change. The Trains tab says *which* risk is picked; the map page decides what that means on the map, as with the Rail design tab.
- `PickedRisk` is a `Pick<>` of the rail design risk's response type, not a new interface: the shape the map needs is the one that response already has.

## Technical choices to overrule

- **Only the place is clickable**, not the whole row: the row also holds a train's other names and its leg, and clicking a row to focus would be a second meaning on the same text.
- **The pick clears when another train is chosen**, and is drawn only while the Trains tab is open.
- **A risk at a signal lights that signal**; other sites light only their tracks and place.
- **The route window doesn't move** to the picked risk; it still opens on the first risk along the route and follows clicks on the map.

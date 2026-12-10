# 2026-12-09 · Rails: the window of blocks on a train's route

The sixth ticket of the spec *Rails and trains on the map* (#271), ticket #279. Branch `feat/279-route-window`, on the integration branch `feat/rail-map`.

## What was built

The Trains tab shows a **window of 11 blocks** of the chosen train's route as a strip, so a route of hundreds of short blocks stays readable.

- **The strip:** the blocks along the route, all legs in order. Consecutive tracks of one block make one part, and a block the route passes twice is two parts. Each part is grown by its length along the route, filled in its block colour, hatched when it's a path block, and numbered by its place on the route. The part the window is centred on has an outline.
- **The line above it:** "Blocks 3–13 of 15, centred on block 8, clicked on the map." It opens with "… centred on the start of the route."
- **Where it opens:** at the start of the route. `first = clamp(focus − 5, 0, total − 11)`, so near either end the window stays full; a route of fewer than 11 blocks shows all of them.
- **Clicking the route on the map** centres the window on the block of the track clicked. A click on a track off the route, or with no train chosen, does what it did before. Choosing another train opens the window at the start again.
- A train with no predicted leg has no window.

## How

- **`world/rails/route-window.ts`**: the pure function `routeWindow(train, tracks, focus)`. It walks `train.legs[].tracks` and looks each track up in the answer's `tracks` for its block, colour, path block and length. Its spec `route-window.spec.ts` covers:
  - opening at the start;
  - merging a block's tracks;
  - a station track shared by two legs counted once;
  - a block passed twice;
  - centring on a click;
  - staying full near each end;
  - a short route;
  - the first visit of a block passed twice;
  - a focus off the route;
  - no legs.
- **`TrainsTab`** gains the inputs `tracks` and `focus`, and a `window` computed from them; `trains-tab.spec.ts` asserts the strip (numbers, flex-grow, colours, hatching, focus), re-centring when the host sets the focus, and no strip for a train without a leg.
- **`MapPage.routeFocus`** is a `linkedSignal` on `chosenTrain` (null, the start of the route, whenever the train changes), passed to the tab. `RailLayer` takes a callback in its constructor and calls it with the track's id when a track of the chosen route is clicked.
- **Page test:** the trains journey in `e2e/rails.spec.ts` grew. Its `page.route` answer adds a third train, *Long Haul*, over **15 made-up tracks** in a line (one block each, every fifth from the third a path block, 12 m and 6 m long), added to the pipe test world's rails answer. The pipe test world's own tracks make at most two blocks per route.
  - The journey asserts Fluid Express's window (blocks 1–2 of 2) and no window for Shunter.
  - For Long Haul: blocks 1–11 of 15 from the start, focus on the first, two hatched parts, widths to scale.
  - Clicking track 13 on the map gives blocks 5–15, centred on block 13; a click off the route changes nothing.
  - Clicking track 8 gives blocks 3–13: screenshot **`route-window`**.
  - Choosing Fluid Express and then Long Haul again opens it at the start.
  - The track counts in the journey went up by 15, and `trains-tab` and `train-route` are retaken.
- **Recorded answers** unchanged.

## Design

- **The module that owns the concept:** the web's `world/rails` folder. The window is a reading of the endpoint's answer (`legs[].tracks` and `tracks[]`), not a domain concept of its own. The ticket keeps it web-only.
- **Interfaces:**
  - `TrainsTab` gains two inputs (`tracks` required, `focus` optional).
  - `RailLayer`'s constructor takes an optional callback for a click on a route track.
  - `MapPage` gains `routeFocus`.
  - No API change.
- **Room for #273:** the focus is a settable signal, `RouteFocus = { track, why }`. #273 opens the window on the first risk by setting `routeFocus` to a track of that risk with a `why` such as "its first design risk: …", and the line then reads "centred on block N, its first design risk: …". Since `linkedSignal` resets to `null` on a new train, #273 makes its `computation` return the first risk instead of `null`.
- **Deletion test:** `routeWindow` earns its place. Without it the tab's template would hold the merge, the clamp and the line, none of which a unit test could reach. `RouteFocus` keeps the map's click and #273's first risk on one path.

## Web points

| Angular / TypeScript | Java / Spring, TypeScript |
|---|---|
| **`linkedSignal`** (primer): a signal the click sets, reset by the chosen train changing, without an effect. | No Java equivalent; RxJS `switchMap` to a new `BehaviorSubject`. |
| **A callback into a plain class:** `new RailLayer((track) => this.routeFocus.set(…))`: the layer stays a plain TypeScript class, not an Angular service, and tells the page about a click without knowing the page. | A listener interface passed to a constructor, as Swing's `ActionListener`. |
| **`dispatchEvent('click')` on a Leaflet path** (primer): the page test clicks a track without needing it on screen on a phone. | — |

## Technical choices to overrule

- **The window lives in the web**, from the answer's legs and tracks, not as an endpoint field. A part's length is the sum of the lengths of its tracks along the route, not the whole block's length (the prototype used the whole block).
- **A block passed more than once** is a part per visit, and a click centres on the block's **first visit**, as the prototype did.
- **The line's wording**: "Blocks a–b of n, centred on the start of the route." or "… centred on block k, clicked on the map." A short hint under the strip says to click the route on the map.
- **Each part shows its number on the route** under it, and its title gives the kind, number and metres. A part never gets narrower than 6 px (the prototype's `min-width`).
- **Clicking the route doesn't stop the click there:** the map's own click handler still runs, clearing a chosen factory as any click on the map does.
- **The focused block isn't marked on the map**, only in the strip.
- **The page test makes up 15 tracks** in the pipe test world's rails answer (through `page.route`), and its Long Haul pill comes after Shunter, in the answer's order, not the reader's name order. Clicks use `dispatchEvent`.

## Checks

`check.sh web` ok, `check.sh e2e` ok (338 passed, new screenshot `route-window`; `trains-tab` and `train-route` retaken). No .NET change.

# Trains tab in the 3D view of an area

Ticket #363 of spec #357. An area's 3D view, never a factory's, gets a Trains tab listing the train risks whose place lies in the area, grouped by train. Choosing one lights its place as on the Rail design tab, draws the routes of the trains it concerns (held-up trains included) in their colours, cut at the area's edge, and for a *doesn't fit* risk draws the longest train where it stops, car by car, with its overhang red and labelled.

## What was built, and how

- **Rails in the scene** (`web/src/app/world/area/rails-in-the-scene.ts`) grew the area's train report and the chosen train risk:
  - `trainReport` (`trains`, `riskKinds`, `notChecked`) feeds the existing `TrainsTab`. `trainsFailed` gives the reason when `/rails` failed.
  - `chosenTrain` and `pickedTrainRisk`: choosing another train lets go of the risk, as on the map.
  - `chosenTrainRisk` gives the order, title, summary, place, how much sticks out, and the trains with their colours, for the top of the tab (and #364's card).
  - The highlight now follows the open tab: Rail design → the design risk, Trains → the train risk. Both are framed once per choice, and the frame leaves out the routes, so it stays on the place.
  - Inside `RailDrawing`, a train risk adds one ribbon per train route (`train-route`, unlit, drawn through) and the standing train (`standing-car` per car piece, plus a `standing-train-label` sprite with the text drawn on a canvas).
- **`rails-in-area.ts`** got `trainsInArea(trains, area)`. It keeps the trains concerned by a risk placed in the area (the risk's trains and the trains it holds up), each with only those risks and its count to match.
- **`train-risk-details.ts`** (new, `web/src/app/world/rails/`) holds the order titles, `trainRiskPlace` (moved out of `TrainsTab`), `trainsOf(trains, risk)` (a risk's trains and held-up trains with their colours) and `trainRiskDetails`.
- **`standing-train.ts`** got `standingCars(standing)` (car pieces with their kind), `carColours` and `sticksOutText`, moved out of `RailLayer` so the map and the 3D view share them.
- **`track-span.ts`**: `spanLine` works on points of any dimension, 2D for the map and 3D for the scene.
- **The area page** places the tab (order 0.55, gated on `factory() === undefined`) and projects the chosen risk's details and *Clear* into it. A press on a building or rail piece leaves the Trains tab open, as it already did for the Pipe design and Rail design tabs.

## TypeScript points worth noticing

- No .NET in this step.
- `spanLine` first took a generic `P extends readonly number[]` and returned `P[]`. Building a `P` from `a.map(...)` needs a type assertion, which the lint rule forbids. It now returns `number[][]`, and each caller rebuilds its own tuple (`([lat, lng]) => [lat, lng]` for Leaflet, `([x, y, z]) => new Vector3(x, y, z)` for three.js). That's like a Java method returning `double[]` instead of a generic `T` it can't construct.
- jsdom's `canvas.getContext('2d')` answers `null`, or throws when `canvas` isn't installed. The label sprite then has no texture, and its text stays in `userData` where the spec reads it (primer, *Frontend*).

## Tests

- `rails-in-the-scene.spec.ts`, *the train risks of an area*:
  - which trains and risks lie in the area, a wait cycle under each of its trains, a held-up train listed with 0, and risks with no place or outside the area left out
  - choosing another train lets go
  - a station on a through line draws the route of its train and of the held-up train in their colours, cut to the tracks drawn
  - a wait cycle draws the routes of both its trains
  - a doesn't-fit risk draws car by car (locomotive dark grey, wagon light grey, overhang red, the front car where `carPieces` puts it), with the label "16 m of the train sticks out"
  - nothing is lit while another tab is open
  - the risk is framed once
  - the details, with colours and held-up trains
- `rails-on-the-map.spec.ts`, `standing-train.spec.ts`, `track-span.spec.ts` and `trains-tab.spec.ts` are unchanged and green over the moved helpers.
- **Page test:** the journey in `e2e/rails-3d.spec.ts` goes on to a new page, `pages.trainArea` (the rail world around the signal at 2,810, -1,739). The Trains tab lists *T1 Wrong 1* with 3 risks. Choosing *Signal at 2,810, -1,739* shows *Can lock*, the title, the place, "22 m of the train sticks out" and the train. Pixels of the first train's colour, the locomotive and the wagon appear, and *Clear* takes them away. Screenshot `train-risk-in-3d`.
- **No recorded call was added:** the area is cut on the client, and the rail world's `/map`, `/rails` and `/rail-design-risks` were already recorded, so `api.json` is unchanged.
- **No test moved.**

## Design

- **Rails in the scene** owns the area's train report, the chosen train risk, its routes cut at the edge and the standing train. The page only places the tab. Its interface grew by five signals, shaped like `RailsOnTheMap`'s (`chosenTrain`, `pickedTrainRisk`).
- **The standing-train module** now owns what a car looks like (kind, colour, overhang text) for both views; `RailLayer` only draws Leaflet lines.
- **`train-risk-details.ts`** passes the deletion test: delete it and the place text, the order titles and which trains a risk concerns would come back in `TrainsTab`, Rails in the scene and #364's card.

## Shortcuts

- **Choosing the same train risk again doesn't let go:** `TrainsTab` was to be reused unchanged, so only *Clear* lets go (US36). #362 changed `RailDesignTab` by one line for this. The deep version is the same toggle in `TrainsTab`, on both pages.
- **The chosen risk's details live in the area page template** (projected into the tab), as for the Rail design tab. The map's Trains tab doesn't show them.
- **The pick-and-reset rule (`linkedSignal` from the chosen train) is written twice**, in `railsOnTheMap` and Rails in the scene. The deep version is a `trainChoice()` in a shared module, like `railDesignChoice`.
- **No page assertion that a factory's view has no Trains tab** (the rail world has no factory). The gate is the same `@if` as the Rail design tab's.

## Technical choices to overrule

- **The area's train list holds every train concerned by a placed risk in the area**: the risk's trains and the held-up ones, held-up trains with a count of 0. A train with no risk here isn't listed. **The colours are by place in that list**, so the tab's swatches, the details and the routes agree; they may differ from the map's colours for the same train.
- **"Cut at the area's edge" is by track:** a route keeps the tracks the view draws (the belts' edge rule, a track with any point inside drawn whole). The route isn't clipped at the edge itself.
- **The frame covers the place, its tracks and the standing train, not the routes**, so a long route doesn't zoom the view out.
- **Look:**
  - routes: a 1.5 m ribbon 1.2 m up
  - cars: a 2.8 m ribbon 1.6 m up, unlit and drawn through, over the routes
  - the overhang label: a sprite 24 × 4 m, 7 m above the rear end of the tail
- **Order titles** for the details: *Train errors*, *Can lock*, *Works badly*, *Minor*.
- **The tab sits between Pipe design and Rail design** (order 0.55).

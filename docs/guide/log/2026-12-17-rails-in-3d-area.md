# Rails drawn in the 3D view of an area

Ticket #360 of spec #357. An area's 3D view draws the rail layout with the buildings, belts and pipes: tracks as flat ribbons, signals, buffer stops, train stations and empty platforms. The tracks show at once in the neutral rail colour and take their block colours when `/rails` answers.

## What was built, and how

- **Rails in the scene** (new, `web/src/app/world/area/rails-in-the-scene.ts`), the 3D counterpart of `railsOnTheMap`. `railsInTheScene({ snapshot, shapes, area, factoryView, clips })` loads `/rails` and `/rail-design-risks` itself, and answers:
  - `attach(stage)`: puts its own group into the stage's scene, outside the page's `content`. So the page's `draw()` never rebuilds it, clicks and the box selection never see it, and rails can't become factory machines.
  - `key`: the legend's rail lines (tracks by block, or *Blocks: being worked out* / *not worked out, &lt;reason&gt;*; unused rail network; signal in error), or `null` where no track lies in the area.
  - `bounds()`: the box around the area's tracks, which the page frames on when the area has no buildings or belts (the Train Test World has none).
  - `dispose()`.
  - It hides three.js, the edge rule, the merged meshes, the colours and the recolouring.
- **Drawing.** Each track is sampled once into a ribbon 3 m wide (and a 0.5 m path-block mark) when the area or the shapes change. The ribbons are merged into one mesh per colour. When the blocks or the signals in error arrive, only the track meshes are merged again from the cached ribbons, and the signal markers get another material. The buildings, the signals and the camera stay as they are.
  - Signals: a post 2.5 m beside the track with a cone pointing the way it faces, in the map's block, path and in-error colours.
  - Buffer stops: a box across the track end. Stations and empty platforms: slabs from end to end, in the map's marker colours. Freight and fluid platforms aren't drawn: they're `/map` logistics buildings already.
  - Signals in error come from the listed rail design risks with the unused networks hidden (BR-A26), as on the map before its toggle is ticked.
  - In a factory's view every rail material is faded (opacity 0.18) like an unconnected belt. Every rail material takes the page's clip planes, so the factory box and the height cut-off clip it as they clip tubes.
- **The edge rule** (`rails-in-area.ts`, `railsInArea`): a track with any curve point in the area is drawn whole; a signal or buffer stop by where it stands; a station when either end is inside. The rails are in metres and the area in centimetres, so `inCentimetres` moved into `area-model.ts`, and `riskInCentimetres` now uses it.
- **The area page** only places it: the module in a field, `attach` in `start()`, `dispose` in `stop()`, the key in `.status-legend`, and `frame()` falls back to `rails.bounds()`. It now frames only once it has a non-empty box, where before it framed once anything was in `content`.
- **Shared colours:** `signalColours` (block, path, in error) is exported from `rail-layer.ts` instead of being private there, and `UnconnectedToFactoryOpacity` moved from `area-page.ts` into `area-model.ts`.
- Files: `web/src/app/world/area/{rails-in-the-scene,rails-in-area,area-model,area-page}.ts`, `area-page.html`, `web/src/app/world/rails/rail-layer.ts`; `web/e2e/{rails-3d.spec,test}.ts`, `web/e2e/record.mjs`.

## Tests

- `rails-in-area.spec.ts`: the edge rule (tracks whole, signals and buffer stops by position, stations by either end, metres against centimetres at every height).
- `rails-in-the-scene.spec.ts`, through the interface on a real `THREE.Scene` without a renderer:
  - neutral while pending, with the legend line
  - coloured by block once in, with the signals left as drawn
  - the path-block mark
  - unused muted before and after
  - neutral with the reason on failure
  - the signal's post and marker
  - block and path signals told apart
  - a signal in error red, and not red on an unused network
  - buffer stops
  - a station with its empty platform only
  - faded and clipped in a factory view, not faded in an area's
  - the key, no key without tracks, the framing box
- **Page test** `e2e/rails-3d.spec.ts`, one journey on a new `pages.railArea` (the Train Test World around stations 52 to 56). With `/rails` answering 202, the legend says *Blocks: being worked out* and neutral grey tracks are lit, with no block blue (screenshot `rails-in-3d-neutral`). Once ready, the legend says *Tracks by block*, blue and green blocks are lit, and the stations cover the same pixels as before, so the view didn't turn (screenshot `rails-in-3d-by-block`).
- No test moved: the ticket adds a new module, and no shallow module's tests were replaced.
- **Recording:** every call the new page makes was already recorded (`/map`, `/rails`, `/rail-design-risks`, `/analysis`, `/design-risks`, `/factories` and the snapshot of the Train Test World, from its map page), so `api.json` is unchanged. `record.mjs` now visits the rail area too, so the next recording keeps them however the map page changes.

## Design

- **Rails in the scene** owns how the rail layout looks in 3D. Deletion test: without it, the area page would hold the three.js rail drawing, the `/rails` and `/rail-design-risks` resources, the edge rule for rails and the recolouring, beside its buildings and belts. The page would get a second job, and #361 to #365 would each add to it.
- **Track looks** (#359) is used unchanged: the scene only copies its colours, path-block flags and legend line.
- `RailLayer`'s interface widened by the exported `signalColours`, the one palette both drawings read.

## Shortcuts

- **`signalsInError` and the two rail resources are written again** in `railsInTheScene`, as in `railsOnTheMap` (`/rails` to `Blocks`, `/rail-design-risks` listed with unused hidden). The deep version is one rails-state module both views take (resources, blocks, listed design risks, signals in error), with each view only drawing. Not now: #362 adds the unused toggle and the pick here, which shapes what that module shares.
- **Track geometry is sampled with `sampleCurve3d` (6 steps per curve stretch)** after converting each curve to centimetres, rather than a sampler in metres. One conversion per track, kept to reuse the belts' sampler.
- **The height cut-off clips rails only through the roof plane.** Belts are also hidden by their `userData.z` above the cut-off; rails live outside `content`, so `applyCutOff` doesn't see them.

## Technical choices to overrule

- **Look, after the prototype's variant A:**
  - ribbons 3 m wide, path-block mark a white stripe 0.5 m wide
  - signal post 4 m, grey `#78909c`, 2.5 m to one side of the track, always the same side of the way it faces; cone 1.6 m
  - buffer stop 3.5 × 1.5 × 1.5 m
  - station slab 3 m high and platform slab 2 m high, both 7 m deep
- **The rail key always shows its three lines** wherever a track lies in the area, also with no unused track or signal in error in view.
- **Stations count as in the area** when either end is; their platforms are drawn with them even past the edge.
- **`attach` takes `Pick<Stage, 'scene'>`**, so the spec hands it a bare `THREE.Scene`. #361's presses will need the whole stage.
- **The rails' framing box** is the tracks' sampled points only, without the signals and stations.
- **The pixel count in the page test runs on all four devices** by decoding with `Image` and a `<canvas>`, not `OffscreenCanvas`, which WebKit lacks (primer).

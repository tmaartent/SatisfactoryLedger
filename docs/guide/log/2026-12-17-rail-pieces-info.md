# Rail pieces in the Info panel of the 3D view

Ticket #361 of spec #357. Clicking or tapping a rail piece in an area's 3D view shows what it is in the Info panel. A click on a rail piece never chooses it while a factory is being defined.

## What was built, and how

- **Rails in the scene** (`web/src/app/world/area/rails-in-the-scene.ts`) grew what a press hits:
  - `hitBy(press)`: the nearest rail piece the press hits inside the page's clip planes, as a `RailHit { metresFromCamera, pick() }`, or `null`. The page compares `metresFromCamera` with its own building or belt hit, so the piece in front wins.
  - `picked`: what the Info panel says about the piece picked last, as `RailPiece { title, status, lines }`. It's a `computed` of the picked piece's id, the shapes in view, the track looks and the signals in error, so a track picked while the blocks are being worked out shows its block once `/rails` answers.
  - `letGo()`.
  - What each piece says:
    - a track: `N m long`, `Block N` / `Path block N` (or the legend's *Blocks: being worked out* / *not worked out, reason*), `Rail network N of M` and, for an unused one, `unused: no train stops on it`, as the map's tooltip says
    - a signal: *Block signal* or *Path signal*; *In error* in red, or *Not in error*; *One of a two-way pair*
    - a buffer stop: *Closes this track end*
    - a train station, or one of its empty platforms: its name and *Platforms in their row: …*
  - Inside, the merged track meshes now keep `starts` (from `pieceStarts`) beside their track ids, so a hit face gives its track (`pieceAt`), as the merged belts do. An empty platform's slab carries its station.
- **The area page** (`area-page.ts`, `listenForClicks`): a rail hit nearer than any building or belt picks the rail piece, clears the building and belt selection, opens the Info tab and returns before `draft.choose`. Any other press lets the rail piece go. The Info panel (`area-page.html`) renders `rails.picked()` after the belt branch; while defining, the panel shows the factory's steps as before.
- Files: `web/src/app/world/area/{rails-in-the-scene,area-page}.ts`, `area-page.html`, `rails-in-the-scene.spec.ts`, `web/e2e/rails-3d.spec.ts`, `docs/guide/primer.md`.

## TypeScript points worth noticing

- No .NET in this step. `RailHit.pick` is a closure over the piece it found, so the page never sees the module's piece ids: like returning a `Runnable` from a Java service instead of an id the caller has to hand back.
- A `Raycaster` only sees where a mesh stood at the last render (primer, *Frontend*): `hitBy` brings the rail group's world matrices up to date first.

## Tests

- `rails-in-the-scene.spec.ts`, *pressing a rail piece*, with a ray cast straight down onto a real `THREE.Scene`: a track while blocks are worked out; its block once they arrive; an unused network; a signal not in error and in error; a buffer stop over its track; a station from its slab and from its empty platform, and `letGo`; the hit's distance; nothing beside the rails or where the clip planes cut them away.
- **Page test:** the journey in `e2e/rails-3d.spec.ts` carries on after the blocks arrive: it clicks a block-blue pixel (the Info panel says *Track*, its length, block and rail network; screenshot `rail-piece-info`), a station's pixel (*Train station*, its platforms), then starts *Define a factory* and clicks the station again (*0 machines chosen*).
  - The pixel to click is found on a screenshot of the canvas with the stage's overlays masked (`mask`): the legend's *Tracks by block* swatch is the block blue within the tolerance, and the legend lets presses through to the canvas, so an unmasked search clicked an empty spot on phones.
  - `evidence-alike` refused #360's pair `rails-in-3d-neutral` ~ `rails-in-3d-by-block` (1.5% apart). Both shots now also compare the legend's track line (*Blocks: being worked out* against *Tracks by block*), which is the feature that tells them apart; the shots themselves are unchanged.
- No recorded call was added: the page makes the same calls as in #360, so `api.json` is unchanged.
- No test moved: the ticket grows Rails in the scene, and no shallow module's tests were replaced.

## Design

- **Rails in the scene** owns what a press on a rail piece hits and what it says. Its interface widened by `hitBy`, `picked` and `letGo`; what they hide is the raycast over its own group, the clip-plane test, the merged meshes' face-to-track mapping and the wording. Deletion test: without it, the page would walk the rail group's meshes, know their `userData` and word each piece itself.
- `attach` still takes `Pick<Stage, 'scene'>`: the page hands `hitBy` the `Press` it already has, so the module needs no more of the stage.

## Shortcuts

- **The signal and platform names are written again** (`Block signal`, `Path signal`, the tooltip wording) in `rails-in-the-scene.ts` beside `rail-layer.ts`'s tooltips. The deep version is one wording of a rail piece both the map's tooltips and the 3D Info panel take. Not now: the map's tooltips are HTML strings inside `RailLayer`, and changing them is out of this ticket.
- **No highlight on the picked rail piece** in the scene; a belt gets a yellow tube. The ticket asks only for the Info panel.

## Technical choices to overrule

- **The piece in front wins**: a rail piece is picked only when it lies nearer the camera than the building or belt the same press hits.
- **An empty platform's press shows its train station**, as a station with its platforms, not the platform alone.
- **Wording**: *Not in error* is said for a signal that's fine, so the panel always answers "whether it's in error"; *In error* is shown in the red status style of a bottleneck.
- **The page test clicks a pixel of a colour** (a block-blue or station-orange pixel with all its neighbours 2 px around the same colour), since nothing in the DOM says where a track lies on the canvas.

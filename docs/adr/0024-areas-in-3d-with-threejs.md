# ADR-0024: An area of the map in 3D, drawn with three.js

- **Status:** Accepted
- **Date:** 2026-11-09

## Context
Stacked blueprints are hard to read on the map: it draws each building at its x and y only, so floors cover each other, and a starved top floor can make a whole factory look starved. A prototype ([`docs/prototypes/factory-3d`](../prototypes/factory-3d/README.md)) drew one stacked area of the owner's world in 3D, and the owner found it "incredibly useful"; its front and side views much less so.

Everything needed is in a snapshot already: each building's height, belt and pipe curves in 3D. Only the buildings' shapes were missing: the Catalog kept one flat rectangle per building class (ADR-0020), while the game's Docs file gives each building's clearance boxes in 3D.

## Decision
- **Draw a rectangle on the map, see what's inside it in 3D** (decided 2026-11-09): every building whose position lies inside, at any height, and every belt and pipe with a point inside. Read-only for now; selecting a factory in it comes next.
- **The page is its own route,** `/snapshots/{id}/area?x0=…&y0=…&x1=…&y1=…` (centimetres), so an area can be linked and reloaded.
- **three.js** (npm `three`, with `OrbitControls` and `BufferGeometryUtils` from its addons), in a plain Angular component: the scene is built in `afterNextRender` and redrawn from an `effect`. The logic that needs no WebGL (what lies in the area, where each box's corners go, the swap to three.js's axes) is in `area-model.ts` and tested there.
- **Shapes:** the Catalog keeps each building's clearance boxes in 3D next to its rectangle: a *volume* per box, as the Docs file has it (corners in its own frame, a rotation quaternion, an offset). The snapshot copies them (version 10); the map API returns them. The web app turns each volume into 8 corners, then turns those by the building's yaw and places them.
  - **Without volumes** (a snapshot older than version 10, or a Catalog not re-imported yet), a building is its flat footprint raised to 4 m.
  - **Without a footprint** (splitters, mergers; lifts in a snapshot older than version 11), it's a 2 m cube.
  - **Lifts** (since 2026-11-09, snapshot version 11) have a straight curve from where they stand to their top (the save's `mTopTransform`), and are drawn as belts at their full height. On the 2D map that's a dot where the belts meet.
- **Axes:** the game is left-handed with z up, three.js right-handed with y up. Swapping y and z does both and keeps north at the top when looking down. Buildings are turned in game coordinates first, then converted.
- **Belts and pipes are merged** into one mesh per kind, so a large area stays fast; buildings stay one mesh each, so a click can find them.

## Alternatives considered
- **Front and side elevations in 2D** (Leaflet on another plane): cheaper, but the prototype showed they help much less than turning the scene.
- **Babylon.js or a game engine:** heavier than needed for boxes and tubes; three.js is the common choice and what the prototype used.
- **An endpoint per area:** the map response already holds every building and curve, so the page filters it in the browser. Revisit if worlds grow past what one map response carries comfortably.

## Consequences
- The Catalog must import the Docs file again to fill in the volumes (the migration gives existing footprints none), and a save imported before that keeps flat shapes.
- three.js adds about half a megabyte to the 3D page's lazily loaded bundle, not to the rest of the app.
- The page loads the whole map response, as the map does, and filters it.

## Amendment 2026-11-23: a factory's view is a box, and what isn't connected is faded
A factory's 3D view showed its rectangle at every height, so the factory on the floor above Concrete Below was drawn with it. Decided by the owner:
- **A factory's area is a box:** 15 m past its machines' boxes on every side, below and above too. Only what stands inside is drawn, and belts and pipes are cut off at its sides, floor and roof (three.js clipping planes), so a long belt out stops there. An area drawn on the map keeps every height, and its belts run on, as before.
- **Inside the box, what isn't connected to the factory is faded** (see-through, still clickable, so a neighbouring machine can still be added while editing). Connected (`FactoryDefinition.ConnectedIn`, returned by the factory preview as `connected`): its machines and everything reached from them through logistics, owned or shared, up to the sinks, miners and containers at the lines' ends; the walk stops at another machine. A miner is reached only when nothing but logistics lies between: ore that comes through another factory's smelters stops at those (Reinforced Iron Plates reaches none). And only what's inside the box is drawn. Not only what it owns: a line it shares with another factory, into a sink, is connected too (found on Concrete Below, 2026-11-23).

## Amendment 2026-11-23: bottlenecks and loose ends in red
Finding a bottleneck went: the map, a rectangle around it, the 3D view, and then looking for the belt. Decided by the owner:
- **A bottleneck is red in 3D,** as on the map (BR-A12): belt, lift or pipe.
- **So is a belt, lift or pipe with a loose end**, an end connected to nothing, in the same red: both say *look at this line*, and its Info panel says which (*Bottleneck*, *One end connected to nothing*).
  - The save stores what each connector is linked to, or that it's linked to nothing; the import used to keep only the links. It now counts each conveyor's loose ends (`SavedLogistics.LooseEnds`), the snapshot keeps them (version 14), and the map response passes them on (`MapConveyor.LooseEnds`). Working them out afterwards from the links kept would have failed on pipes, which the import folds into a network hub (BR-A6).
  - A snapshot imported before shows none: the save has to be imported again.
- Tubes are merged per colour, not per kind, so a red belt is its own mesh (`conveyorLook` in `piece-colour.ts`, the same for the map). The legend says what red means.

## Amendment 2026-11-23: shift and drag, no button
Defining a factory in 3D with shift held worked well, so the map does the same (decided by the owner, step 81): a drag with **shift held** draws the rectangle, and letting go opens it in 3D. The *Open an area in 3D* button is gone; the map's header says *Hold shift and drag to see an area in 3D*. The map listens in the capture phase, so it switches Leaflet's panning off before Leaflet starts it; Leaflet's own shift-drag, zooming to a box (`boxZoom`), is off.

## Amendment 2026-11-23: ctrl and drag for the arrangement
The same drag with **ctrl** held (⌘ on a Mac) opens the optimal arrangement of the area instead of the 3D view (decided by the owner, step 83). The header says both.

## Amendment 2026-11-26: a splitter's or merger's ways in and out
Asked by the owner (step 110), in every 3D view: a splitter or merger clicked or tapped shows **arrows on its ways in and out**, a way in cyan and a way out amber, lying flat on its belts just outside it, drawn over everything (`flow-arrow.ts`). In the area's view, which the factory page shows too, they come from the save's belts: a belt whose curve ends at the splitter brings items in, one that starts there takes them out (`attachmentArrows`). Within 1.5 m across and 0.5 m in height, as measured on the Desert world: a belt's end lies 75 to 125 cm from its own splitter's middle, at its height, while a neighbour's lies 2 m or more away and stacked splitters stand 2 m apart. A way in or out by a lift or straight into a machine has no belt end there, so no arrow. In the arrangement's view they come from the supply line through the merger or splitter (`jointArrows`, ADR-0027). The game has no vertical splitters or mergers: five attachments, all on a belt, and the lifts.

## Amendment 2026-12-17: rails in 3D, their shapes in the map response
Asked in #356 and decided by the owner, the look picked from a prototype (variant A of [`prototype/356-rails-in-3d`](https://github.com/tmaartent/SatisfactoryLedger/tree/prototype/356-rails-in-3d)); spec #357.
- **An area's view draws the rail layout**, to see what's stacked: a flyover from a level crossing, a line over a factory. Tracks are flat ribbons; signals a post with a marker pointing the way they face; buffer stops, train stations and empty platforms boxes along their tracks. Freight and fluid platforms stay the buildings they are (Stations in the flow), drawn once. Rails are scenery: never part of a factory, never connected, never in the arrangement; a click shows a piece in the Info panel only. Edges as belts: a track with a point inside is drawn whole in an area, clipped and faded in a factory's box. Merged into one mesh per colour, no level of detail until a big world needs one.
- **The shapes are in `/map`, the blocks in `/rails`.** `/map` carries every track's curve, the signals, buffer stops and stations, each track's rail network and whether it's unused, worked out from the snapshot's rail document through the same function as the analysis service's rail results (spare pieces left out). `/rails` keeps what the analysis works out (ADR-0037) and answers each track's block by id without its curve. Tracks are drawn neutral at once, on the map and in 3D, and coloured by block when `/rails` answers; neutral with the reason when it failed; an unused network always muted.
  - *Why:* one call draws the whole area, and the tracks don't wait for the analysis. *Cost:* `/map` grows, and the arrangement page loads rails it doesn't draw; a page joins shape and block by track id.
  - *Alternatives:* the 3D page calling `/rails` for its shapes, as the map did, so tracks wait for the analysis; or the shapes and blocks both in `/map`, so the whole map waits for the analysis.
- **The Rail design and Trains tabs in an area's view** (never a factory's) list the risks whose place lies in the area, as on the map (BR-A26, BR-A27); the Trains tab lists only the trains with a risk of their own there, so a train only held up isn't listed (the owner, 2026-12-17). Choosing one lights its place and frames it; a train risk draws the routes of the trains it concerns, held-up trains included, cut at the area's edge, and a *doesn't fit* risk the train where it stops, car by car. Hovering over the lit-up risk, or tapping it, shows a card with what it is. No train is drawn where it is: that isn't read.
- **See in 3D**: every problem with a place on the map (a rail or train risk, a vehicle path design risk, a vehicle risk, a pipe design risk, a bottleneck or loose end) opens the area around it with a 30 m margin, the problem chosen.

## Amendment 2026-12-22: vehicle paths in the map response
Spec #402, ticket #405, as the rails' shapes were (2026-12-17).
- **The vehicle path shapes are in `/map`.** `/map` carries every vehicle path with its curve in metres, its vehicle path type, its vehicle path network and whether that network is unused, whether it is legacy or part of an intersection, and the game's verdict and virtual length per vehicle type. They are worked out on request from the snapshot's vehicle path part through the vehicle path layout, as the rails' shapes are, so they draw at once and never wait for the analysis service; what the analysis works out of the vehicles (routes, ADR-0037's fourth kind) stays in `/vehicles`. A snapshot imported before vehicle paths were read has none.
  - *Why and cost:* as for the rails: one call draws the map, and `/map` grows. The curves are not simplified: on the Truck Test World (189 paths, 2,718 curve points) the shapes take 6 ms and 426 kB of the answer.
- **The Path design tab in an area's view** (never a factory's; spec #403, 2026-12-23) lists the vehicle path design risks (BR-A29) whose place lies in the area. Choosing one lights its paths and rings its place, frames it, and shows its card by hover or tap, as the Rail design tab does.
- **The Vehicles tab in an area's view** (spec #403, 2026-12-23) shows each listed vehicle's risks (BR-A30), and also lists a vehicle with none of its legs there when a risk of it lies in the area. Choosing a risk draws the route of every vehicle it concerns in its own colour, side by side where they share a path, cut at the area's edge. When its place lies in the area, it is ringed and framed, with its card by hover or tap. A factory's view lists its vehicles as before and lights no risk. Since spec #439 it also lists a vehicle whose saved place lies in the area, and says in a vehicle's details whether it stood in the area or outside it.
- **The vehicles in an area's view** (never a factory's; spec #439, 2026-12-23) are boxes at their saved place, about the size of their type, in their list colour, with a red mark for a saved vehicle error. They are pieces of the vehicles' layer. A mouse over one shows the text the map shows; pressing one selects it in the Vehicles tab, never deselects it, and fades the others. The card of a pressed path lists the vehicles whose route drives over it, as the map's popup does, and pressing a name selects that vehicle too; the path stays pressed.

## Amendment 2026-12-27: the map and the 3D view say the same
Decided with the owner in the architecture review of 2026-12-27.
- **A loose end is red on the map too** (card 2): a belt, lift or pipe with an end connected to nothing, in the red of a bottleneck, as the 3D view has drawn it since 2026-11-23. Until then only its popup said so.
- **A chosen train's route is drawn in an area's view** (card 5; never a factory's), cut at the area's edge, as a chosen vehicle's is. Until then only a train risk drew routes. A picked risk's trains still go before the chosen one.

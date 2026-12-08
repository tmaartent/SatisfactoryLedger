# Step 180 · A Pipe design tab in the 3D view

Ticket #229 of the spec *Pipe design risks: the feed line, heaps and the factory page* (#225). Branch `feat/229-pipe-design-in-3d`, on the integration branch `feat/pipe-design-feed-line-heaps`. The look comes from the prototype branch `prototype/factory-design-risks` (ca8a2cb); its code isn't merged.

## What changed

- **A *Pipe design* tab beside *Info*** in the 3D view's sidebar, on the area page and, since the factory page embeds it, on the factory page. It loads the design risks from the existing endpoint (`GET …/design-risks`) and keeps those whose piece stands in the area shown (`risksStandingIn`, `area-model.ts`: the risk's position is in metres, the area in centimetres). A shared network's risk shows only where its piece is; a risk outside every factory's area stays on the map's tab.
- **The tab (`PipeDesignTab`, `world/design-risks/pipe-design-tab.*`)** shows one chip per kind found here, in the map tab's order and colour, with its count and a checkbox. A click on the chip opens the manual's advice and pages, then the risks: the piece, its numbers (and placement) and the machines on its network. The kinds with nothing found share one line at the bottom; a kind not checked gets a line of its own with the reason. With nothing here it says *No design risks stand here.*
- **X-ray highlights (`DesignRiskHighlights`, `world/area/design-risk-highlights.ts`)**: while the tab is open, every risky piece lights up in its kind's colour, a pipe as a thicker tube, a pump, valve or buffer as its boxes, each with a ball 4 m above it. Drawn through everything in front of it (`depthTest: false`, `renderOrder` 10). Unticking a kind hides its pieces; switching to another tab, or starting to define a factory, clears them all.
- **One place for the kind colours**: `design-risk-list.ts` moved from `world/map/` to `world/design-risks/`, and the map's piece names (`designRiskNames`) moved with it, so both tabs read the same colours, groups and names (a `refactor:` commit of its own).
- **`e2e/pipe-design-3d.spec.ts`**, one journey per page on the recorded answers: on the Development area, the one *feed pipe below the input* chip (the *pump without power* stands outside the area, so it's under *Nothing found*), its colour, the opened kind with *Clean Pipeline Mk.2*, *dips below the input: 2 m* and the Packager, and the pixels of the kind's colour on the canvas rising with the tab open, falling back when unticked and when *Info* is opened. On the Iron Plates factory page: no risk stands there, and a kind not checked shows its reason. Screenshots: `pipe-design-in-3d` (the x-ray highlight), `pipe-design-kind-in-3d`, `pipe-design-in-a-factory`.
- A unit spec for `risksStandingIn` in `area-model.spec.ts`.

No new GET: the area and factory pages call the design risks endpoint the map already calls, and its answer for Development is in the recording.

## Why

Design risks showed only as markers on the map. On a factory's page, where the owner looks at the build in 3D, nothing said which pipe, buffer, pump or valve is at risk (#225 stories 23 to 31, 35, 36).

## Technical choices to overrule

- **Highlights are unlit (`MeshBasicMaterial`), opaque, in the kind's colour**, not the prototype's emissive Lambert at 80% opacity. They read the same on screen, and the colour on the canvas is then exactly the kind's, which lets the page test count its pixels. The focused risk's brighter glow (#231) is left for that ticket.
- **The pixel counts run only where the tab doesn't lie over the view** (desktop): on phones and the tablet the sheet or the pane covers part of the canvas. The chips, lines and checkboxes are asserted on every device.
- **The not-checked kind is made in the test** (`page.route` answers Development's design risks with *A fluid buffer on a gas line* not checked), as the map's test does: a fresh import checks every kind, and the recording stays what the API answers.
- **Unconnected networks' risks show in the 3D tab** whenever their piece stands in the area: the map hides them behind a switch because there they'd be lost among the rest; here they stand in the build being looked at. No switch.
- **The tab's order is 0.5**, between *Info* (0) and *Factories* (1), as in the prototype.
- **A click in the 3D view still switches to *Info*** and a risk isn't clickable yet: that's #231, which will give `PipeDesignTab` an output for the risk clicked and `DesignRiskHighlights` a focused risk.
- **The highlights ignore the height cut-off and the area's clipping**: an x-ray mark should show even when the slider hides the floor its pipe is on.
- **A pump, valve or buffer is lit as its boxes**, merged like a building's mesh; the recording has no risk on one (Development's are on a pipe and on a pump outside the area), so only the pipe tube is in a test.

## Design

- **Owner of the concept**: the design risks module of the web app, now `world/design-risks/`: `design-risk-list.ts` (colours, order, texts, piece names) and the new `PipeDesignTab`. The map page and the area page both read it. Its interface widens by `designRiskNames`, moved from the map page, not new.
- **`DesignRiskHighlights`** owns the 3D layer: `show(highlights)` takes a colour, a geometry and a point per risk and handles the materials, the ball and disposal; the area page builds the geometries because it owns the tube and the boxes. Deletion test: without it the area page (already 840 lines) would hold the materials, the x-ray settings and the disposal itself; it hides those behind one call, and #231 adds the focus there.
- **`PipeDesignTab`**: deletion test: without it its markup and grouping would sit in `area-page.html`, which the factory page also embeds; as a component it takes the report, the risks here and the names, and gives back the unticked kinds (`model()`), so the area page keeps only the loading and the 3D layer.
- **`risksStandingIn`** sits with `inArea` in `area-model.ts`, beside the other "what's in this area" functions; `riskAt` names the metres-to-centimetres step once.

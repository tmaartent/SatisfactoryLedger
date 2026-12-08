# Step 172 · Design-risk markers on the map

Ticket #208 of the spec *The Pipe design tab: design risks on the map* (#204). Branch `feat/207-208-kinds-and-markers`, on the integration branch `feat/pipe-design-tab`, after step 171.

## What was built

- **A marker per listed design risk**, while *Pipe design* is the open tab: a 10 px dot in its kind's colour, at the risk's position, nudged by its kind's fixed offset in screen pixels, so two risks on one pipe sit side by side and both stay clickable at every zoom. Under any other tab the map has none.
- **A checkbox per kind with risks** in the kind's heading ("Show on the map"), beside a dot in the same colour. Every kind starts ticked; unticking takes its markers off, ticking brings them back. The ticks are the page's own, so they're gone when leaving the map.
- **Hidden unconnected-network risks have no marker**: the markers are the listed risks, so the switch applies to both.
- **A click on a marker opens a popup**: the kind's title, the piece's name, the machines on its network (the tab's summary, "Build_Blender_C ×2, Build_WaterPump_C"), each number with its unit, and *comes last* / *shares evenly* for a secondary output.
- The tab's intro now reads "What the Pipeline Manual says will fail. Tick a kind to show it on the map. N shown."

## How

- **One table**, `designRiskLooks` in `design-risk-list.ts`: per `DesignRiskKind`, its colour and its `[x, y]` offset. The tab's dot and the marker both read it.
- **`MapPage`**: an `unticked` signal (a set of kinds, empty at first) and `toggleOnTheMap(kind)`; `risksOnTheMap` is the listed risks minus the unticked kinds while `openTab()` (step 168) is `pipe-design`, else none. `drawDesignRisks()` runs from an `effect` like every other layer, on a `designRiskLayer` just under the focus ring. A marker is an `L.marker` with an `L.divIcon` (class `design-risk`, a coloured `<span>`), like the resource-node pins: in the DOM, unlike the canvas-drawn buildings, so a test can find and click it. The offset is the icon's `iconAnchor`, which Leaflet turns into margins. Positions are metres, so the map point is `[-y, x]`.
- **Styles**: the marker's dot in the global `styles.scss` (Leaflet's elements don't get the component's scoped styles, see the primer); the tab's dot in `map-page.scss`.
- **Tests** in `map-page.spec.ts`, *the design risks on the map, while the Pipe design tab is open (BR-A24)*: a marker per listed risk only under the tab; each marker in its kind's colour, the colour of the tab's dot; two kinds with different offsets; the unconnected switch adds a marker; unticking and ticking; the popup's contents.
- **Files:** `web/src/app/world/map/{design-risk-list.ts,map-page.ts,map-page.html,map-page.scss,map-page.spec.ts}`, `web/src/styles.scss`, `docs/guide/primer.md`.

## Technical choices to overrule

- **The offset table is a 4 × 3 grid,** 10 px apart, around the risk's point (x −15, −5, 5, 15; y −10, 0, 10), filled in the endpoint's kind order. No kind sits exactly on the point; every two kinds are at least a dot apart, so any pair on one piece stays clickable. A ring of twelve would need a radius of about 20 px to keep 10 px dots apart, and spreads further than the grid.
- **Colours** are the prototype's (variant D), with three changed for the map art: the brown of *a buffer too high to fill* (`#6d4c41` → `#a1887f`), the indigo of *a full line with no loop back* (`#3949ab` → `#5c6bc0`) and the purple of *a fluid buffer on a gas line* (`#8e24aa` → `#ab47bc`) were too dark on the darker terrain. Every dot has a white 1.5 px ring and a thin dark outline, so it reads on light and dark ground alike. The red and yellow of *a pump without power* and *a secondary output not at the bottom* equal the impure and normal node colours; the nodes aren't on the map under *Pipe design*, so they never meet.
- **The markers are `L.marker` + `divIcon`, not canvas `circleMarker`s** as in the prototype: a canvas marker can't be offset in screen pixels without redrawing on every zoom, and isn't in the DOM for a test or for the keyboard. Each marker has its kind's title as its `title`, so it has a name for screen readers.
- **The popup's machines are the tab's summary** (three names, then "and N more"), not every machine: a network can feed dozens.
- **Kinds with no listed risk get no checkbox**, only the dot: they have nothing to put on the map.
- **The ticks are kept while the snapshot changes** within the page: a kind unticked stays unticked for the next snapshot, until the page is left.
- **The checkbox sits in the `<summary>`** and stops its click from folding the section, as in the prototype.

## Design

- **The module that owns the concept:** the map page (`world/map/map-page.ts`) for the markers; `design-risk-list.ts` holds the table of looks beside the listing rules.
- **Its interface doesn't change:** no input, output, route or contract change.
- **Deletion test:** `designRiskLooks` is the one table the ticket asked for; deleting it would put the colours in the template and the offsets in the drawing code, two places to keep in step. `risksOnTheMap` holds the gating rule (tab, unticked, listed) in one place, as `showsNodes` does for the nodes.

## .NET points

No .NET this step; the Angular and Leaflet points, mapped:

| Angular / Leaflet | Java / Spring | TypeScript / React |
|---|---|---|
| **State that lives as long as the page**: `unticked = signal(new Set())` on the component, not in a root service, so it's dropped with the component. | A `@RequestScope` or view-scoped bean, versus `@SessionScope` for state that should outlive the page. | `useState` in the page component, versus a context or a store. |
| **A signal holding a `Set` is updated with a new set** (`update(s => new Set(s) …)`): a signal compares by reference, so mutating the same set wouldn't redraw. | Like replacing an immutable `Set.copyOf` in an `AtomicReference`. | React's rule: never mutate state in place. |
| **`iconAnchor` as a pixel offset** and **popups vs tooltips**: see the primer's Frontend table. | — | — |

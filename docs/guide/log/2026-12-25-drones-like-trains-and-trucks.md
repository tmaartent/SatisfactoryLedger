# Drones look like trains and trucks (#473)

The flight lines were white, or in the colour of their drone's first risk (#478, #479). The owner wants the drones as similar to the trains and the trucks as possible, so that choice is replaced.

## What was built

- **A colour per drone,** from the palette the trains and the vehicles share (`routeColours`), on its flight line, its arrow and the swatch on its row. It stays the same with a risk and when chosen: a chosen line is thick, no longer yellow. A port without a flight has a colour too, for its row and its ring.
- **Rows that fold open** (`drones-tab.html`), with `▸` and `▾`: a chosen drone shows a *Risks* section, each risk with its title, port and numbers, or "No drone risks found."
- **BR-A31** says that a flight line has its drone's own colour.

`drone-colours.ts`, the colours per kind of risk, is gone.

**Tests:** `drones-tab.spec.ts`, `drones-on-the-map.spec.ts`, `map-page.spec.ts` and the journeys in `e2e/drones.spec.ts` now assert the colours and the open row.

## .NET points worth noticing

None: this step is web only.

## Design

`droneListing` gives each row its colour, as `vehicleListing` does, so the layer and the tab no longer work one out. No interface changed besides that field.

## Shortcuts

- **The markup and styles of an opening row are written a third time,** beside those of the Trains and Vehicles tabs. The deep version is one shared row that hides the swatch, the risk count, the fold and the list of risks. It touches both other tabs, so not in this step.

## Technical choices to overrule

- **All lines that aren't chosen are equally thick,** 2.5 pixels: a risk no longer shows on the line, only on the row, as for trains and trucks.
- **What stays different from trains and trucks,** because BR-A31 settled it for the Drones tab: the rows with a risk come first, and a closed row names its first risk. An open row leaves that out, since its list says it.
- **The palette has five colours,** so with more than five drones some share one, as trains and vehicles do.

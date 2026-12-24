# What a pressed building or belt says, once: the map

Issue #451, card 3 of the architecture review of 2026-12-24 (first half; #452 moves the 3D view). Nothing visible changes.

## What was built

- **`buildableText`** (`web/src/app/world/buildable-text.ts`) answers what a pressed building or belt says, given the findings: the analysis, the world's truck stations and the traced factories. It joins them once, by id, and answers two questions:
  - `conveyor(piece)`: the bottleneck (*carries X of Y, Z more offered*), the loose ends (*One end / Both ends connected to nothing*), what is on it with its label (*On it* / *In it (m³)*), what flows in the model (labelled *In the model*) and the head lift.
  - `building(id)`: its finding, how it runs (*Starved · 50%*), the fuel a generator burns, a truck station's name and lines, a drone port's line *In the model*, and the factory it belongs to.
- **The map page** (`map/map-page.ts`) lost its nine joins (`statuses`, `generatorFindings`, `utilisations`, `machineFindings`, `truckStations`, `refuelled`, `pipeFlows`, `bottlenecks`, `owners`) and its `refuellingLine`. Its tooltips and popups lay out the module's words as HTML, with the icons and the upper or lower case they had. Colours come from the same answer (`finding.limit`, `bottleneck`, `owner`).
- **Tests:** `buildable-text.spec.ts` tests the module as plain functions, without `MapPage`.

### Tests moved

| Old test (`map/map-page.spec.ts`) | Now in `buildable-text.spec.ts` |
|---|---|
| *says in a drone port's tooltip that no drone refuels there* | *says in the model that no drone refuels at a drone port (BR-A16)* |
| *says in its tooltip what its network takes in* | *says in the model what a pipe's network takes in, from what the save does not keep (BR-A6)* |
| *says in its tooltip how far it climbs above the max head lift* | *says how far a pipe climbs above the max head lift (BR-A22)* |

The popup tests (*connected to nothing*, *how much a bottleneck carries*) stay on the page: they also check the *See in 3D* link and the navigation. *What it burns and how it runs* stays too: *Burns* is the map's own layout.

## Framework points

No .NET in this step. `'fuel' in finding` narrows a TypeScript union of two response types (`MachineFinding | GeneratorFinding`) to the one with a fuel: like `instanceof` with a sealed interface in Java 17, but checked on the shape, since both are plain JSON objects.

## Design

- **`buildable-text.ts` owns what a building or belt says**, as `rail-piece-text.ts` does for a rail piece. Its interface is `buildableText(facts, itemName)` with `building(id)` and `conveyor(piece)`. It hides the joins by id, which finding a building has (machine or generator), whether a station is a truck station or a drone port, and every sentence the ticket names.
- **Deletion test:** without it, the map and (after #452) the 3D view each join the findings again and word them; the three copies of *carries* come back.

## Shortcuts

- **What a building holds is still worded by each page.** The map writes *In: / Out: / Holds:*, the 3D view *Holds / Waiting to leave / Holds*. The ticket doesn't name these, and the two differ in words, so making them one is a domain choice. Left to #452, which moves the 3D view.
- **The finding itself is in the answer.** The map lays out its limit with `limitText`, the 3D view with `limitParts` and icons, and both colour by `finding.limit`. The deep version gives the limit's parts too; left so #452 can say what the 3D view needs.
- **The factory line stays the map's** (*click to open* / *tap again to open*): it says what a press does on the map, not what the building is.

## Technical choices to overrule

- **The module sits at `web/src/app/world/`**, beside `limit-text.ts`, since both pages use it, rather than under `map/`.
- **A label comes with its words** (`{ label: 'In the model', text }`, `{ label: 'On it', contents }`), so the page picks the layout (a tooltip line, a `<dt>`) and the words stay in one place.
- **The contents come back as the record, not as text**: the map writes them as text, the 3D view with icons.
- **A machine not yet analysed** answers no status; the map writes `statusLabels.unknown` (*Not analysed yet*), as before.

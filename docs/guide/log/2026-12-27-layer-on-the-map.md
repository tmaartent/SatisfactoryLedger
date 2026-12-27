# One module for being a layer on the map (#525)

**Kind:** other

Card 3 of the architecture review of 2026-12-27, in spec #516. A refactor: nothing visible changes.

## What was built

`web/src/app/world/map/layer-on-the-map.ts` knows what it takes to be a layer on the map. A family gives:

- `add`: puts its panes and groups on the map, once;
- `draws`: what to draw, each redrawn on its own when its data changes;
- `moves`: the map's view, with where its lit risk and its chosen one are;
- `choosesAnArea`: whether the player is choosing an area.

It gets back `attach`, for when the map is there, and `click`, which runs a choice unless an area is being chosen, and moves the map to the chosen one again on a second click.

The drones, vehicles, rails, pipe risks and the map page's own drawing use it. No family and no page redraws on attach, or reads its data before a guard. `vehicles/vehicle-path-layer.ts` no longer asks whether an area is being chosen.

Tests: `layer-on-the-map.spec.ts` is new. `vehicles-on-the-map.spec.ts` gains one: a click on a path leaves the map where it is while a vehicle is selected. No existing test changed or went: those of the families show that each passes its clicks and places on. `map-view.spec.ts` is untouched.

## Points worth noticing

No .NET this time; one Angular point, in the primer:

- **Something that arrives late belongs in a signal.** The module keeps the Leaflet map in a `signal`. Each effect reads it, so setting it runs them all again, and the order of reading no longer matters. In Spring you would wait for an `ApplicationReadyEvent`; here the map is one more value to depend on.

## Design

- **The new module owns waiting for the map, redrawing, moving there again and ignoring clicks.** Which view wins stays with `map-view.ts`.
- **Deletion test:** without it, the map guard and the redraw come back in five places, and the counting of clicks and the area guard in the drones, the vehicles and the page.
- **The vehicles are two layers:** the paths with their risks, and the vehicles with the popup. A click on a path chooses no vehicle, so it mustn't move the map to the chosen one.
- **#526** gives the buildings and belts a module on the same interface: its own `draws` and `click`.

## Shortcuts

- **`litRisk` of the rails and the vehicle paths draws the picked risk and says where it is,** because `RailLayer.highlight` and `VehiclePathLayer.highlight` do both. The deep version: drawing it is one of `draws`, and `litRisk` only answers a place. Not now: it splits two drawing classes this card leaves alone.
- **`RailLayer`, `VehiclePathLayer` and `FlightLineLayer` still keep the map or its renderer, with a guard of their own.** They get their data as arguments, so the guard hides no signal. The deep version: the map comes in with each draw, as `draws` already offers it.
- **A layer that leaves out `choosesAnArea` takes every click.** The rails and the pipe risks have no clicks that go through `click`, so they leave it out.

## Found, not fixed

- **A click on the mark of a path design risk, or on a truck station, still counts while an area is being chosen.** They didn't go through the guard before either.
- The two older faults in `2026-12-27-map-bugs.md` are as they were.

## Technical choices to overrule

- **A chosen one from before the map isn't moved to when the map arrives,** as before (`fitToChosenTrain`, the vehicles and the drones). The map page can't get there: its answers come in after its map.
- **A lit risk from before the map is moved to when the map arrives.** The rails and vehicles already asked for it again on attach, but before the view had the map, so nothing moved; the drones didn't ask again. The page can't get there either.
- **The ring around buildings with a status (`ringShown`) is drawn again when the map arrives,** like everything else on the page. Before it wasn't, but a status can only be picked once the map is there.
- **When a lit risk and a chosen one ask in the same moment, the chosen one wins,** as it did for the rails and the vehicles. For the drones it was the other way round; choosing another drone lets go of the risk, so the two don't ask together.
- **The first drawing happens just after the map is made,** in the same round of effects, and no longer while it is being made.

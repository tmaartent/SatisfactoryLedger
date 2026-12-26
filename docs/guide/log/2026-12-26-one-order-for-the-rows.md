# One order for the rows of the Trains, Vehicles and Drones tabs

Builds #472 (BR-A27, BR-A30, BR-A31). `web/` only: the server's answers already hold what the order needs.

## What was built

- **`web/src/app/world/risks/risks-first.ts`** orders the rows of all three tabs, on the map and in an area's 3D view: by the kind of the first risk, then a saved error without a risk, then the rest; by name within each group, a nameless row last.
- **Trains tab:** `trains-tab.ts` lists `rows()` in that order. The colours still follow the answer's order, so no train changes colour.
- **Vehicles tab:** `vehicle-listing.ts` orders the listed vehicles, with their colours from the answer's order.
- **Drones tab:** `drone-listing.ts` drops its own order, which went by the port of the risk before the home port. A row no longer names its first risk.
- **The chosen row stays chosen** when a risk found later moves it: the choice is an id, not a position. Tests in `trains-tab.spec.ts` and `vehicles-on-the-map.spec.ts` hold that, the second with a fuel stop found after the flow analysis.

The page tests found a vehicle's row by its place in the recorded answer; they now find it by its name.

## .NET points

None: no C# changed. For a Java reader, `risksFirst<Row extends RowWithRisks>` is a bounded type parameter, but `TrainResponse` and `VehicleResponse` don't declare that they implement `RowWithRisks`. TypeScript compares shapes, so having `name` and `risks` is enough.

## Design

- **Owner of the concept:** `risks-first.ts`, a new module with one function. It hides the groups, the place of a saved error and the comparison of names.
- **Deletion test:** without it the same order would be written three times, as the Drones tab had it already.
- `droneListing`, `vehicleListing` and the tabs keep their interfaces.

## Shortcuts

None.

## Technical choices to overrule

- Names are compared as the browser's language does (`a` beside `A`), as the Drones tab did. The server compares them by character code.
- Two rows with the same name, or without one, keep the order of the server's answer.
- The vehicles named in a path's popup, and the markers on the map, don't follow the tab's order: the rule is about the tab, and a marker needn't be drawn again because its row moved.
- The tab doesn't scroll along when the chosen row moves.

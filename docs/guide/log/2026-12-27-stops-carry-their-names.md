# A vehicle's stops carry their own names

**Kind:** fix

Ticket #518 of spec #516, card 10 and likely bug 3 of the architecture review of 2026-12-27: a chosen vehicle's stops, the ends of its legs, the stations where it refuels and its risks are named from the vehicles answer. The page looked them up in the map answer, so until that was in, every stop read *a path node without a truck station*.

## What was built

- **The bug reproduced:** `vehicle-choice.spec.ts`, *names them while the map is still loading, in its legs, its risks and where it refuels too*, answers the vehicles and no map. It failed before the fix.
- **The web app:** `vehicles/stop-name.ts` is now one function, `stopName(stop)`, that reads only the stop. `vehicle-details.ts` and `vehicle-risk-facts.ts` call it, and no longer pass a lookup along. What a station hands out still comes from the map's truck stations, so *which hands out …* joins the name once the map is in.
- **The answer:** a stop in `/vehicles` also says whether its truck station is for fluids (`fluid`; `null` without a station). A truck station without a name reads *Fluid truck station* or *Truck station*, and only the map knew which.
- **The stored result:** `VehicleStopResult.Fluid`, filled in `VehiclePathResults.StopAt`. `VehiclePathsResult.CurrentVersion` goes from 9 to 10, so every snapshot's vehicles are worked out again at the next start (ADR-0037). `Fixtures/TruckTestWorldVehicles.json` was written anew; its diff is the version and `fluid` on each stop.
- **The recorded answers** (`web/e2e/fixtures/api.json`) were recorded anew against this worktree's own AppHost; ids and dates aside, only the Truck Test World's vehicles differ.
- **Page test:** the Vehicles tab's journey in `vehicle-paths.spec.ts` ends with the map held back: IO's stops have their names, and what IO OUT hands out follows with the map. Screenshot `vehicle-stops-before-the-map`.

## .NET points

- **A record component added at the end** breaks every `new VehicleStopResult(…)` at compile time, as with a Java record: the compiler lists the places to fill in. Reading stored JSON doesn't break: `System.Text.Json` gives a missing component its default, here `null`, as Jackson does. That is why the version goes up: an old row would read as a station of unknown form.
- **Named arguments:** `new VehicleStopResult(stop.Id, Station: null, Name: null, Fluid: null)` says which `null` is which. Java has no counterpart short of a builder.

Nothing new for the primer: `bool?` and TypeScript's structural types, which let `truckStationName` take a stop and a map station alike, are in it.

## Design

- **The owning module:** World's `/vehicles` answer owns a stop's name. Its interface gains one field, and what a nameless station is called stays in one place, `truckStationName`.
- **Deletion test:** without `stopName` the *no truck station* text and the null check would be back in both callers, so it stays. The type `StopName` and the lookup by id went.

## Shortcuts

None.

## Technical choices to overrule

- **The stop says its station's form** (`fluid`), rather than every nameless station reading *Truck station*: the lead's decision for this run.
- **The MCP server doesn't read `fluid`:** its wording of a nameless station is unchanged, so its own copy of the shape leaves the field out.
- **No station is told by `station`, not by `name`:** a station can have an empty name.

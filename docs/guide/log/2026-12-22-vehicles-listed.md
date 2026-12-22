# Step 2026-12-22 · Vehicles worked out and listed

**Goal:** ticket #408 of spec #402. The vehicle path layout predicts each vehicle's route; the analysis service works the vehicles out as a fourth stored kind, `vehicles`; `GET …/vehicles` reads the stored row; the map gets a Vehicles tab. Branch `feat/408-vehicles-listed`, from `feat/402-vehicles-on-the-map`.

## What was built

- **Routes** (`World.Domain/VehiclePaths`): `VehiclePathLayout.RouteOf(vehicle)` answers a `VehicleRoute`: one `VehicleLeg` per stop to the next, last back to first, each with its paths and virtual length, or a `VehicleLegProblem` (`NoWay`, `Tie`) and no paths. `LengthMetres` is the legs' sum, or null when a leg has no way or the vehicle has fewer than two stops. The search is internal (`ShortestWay`): Dijkstra over the paths whose **vehicle path type** takes the vehicle (glossary), weighted by the virtual length of the vehicle's verdict, counting the ways that reach each node at the same length; two or more at the stop is a tie. Lengths are summed as whole 0.01 mm steps, so "exact" really is exact.
- **Also on the layout**: `StationAt(node)` (the truck station docking at a stop) and `RoundTripSecondsOf(vehicle)`. `Vehicle.ErrorWording` gives the saved error in the game's words (*Unable to reach station*, *Too few stations*, *Out of fuel*, *Vehicle has spent too long waiting for a junction*; any other as its words: `NotOnPath` → *Not on path*).
- **The result** (`World.Contracts/VehiclePaths`): `VehiclePathsDocument(Version, Layout?)` is what World serves at `/internal/world/snapshots/{id}/vehicle-paths-document`; `VehiclePathsResult(Version 1, HoldsVehiclePaths, Vehicles)` is what the job stores, each `VehicleResult` with type, name, error wording, fuel, stops (node and station), legs (paths, length to the mm, problem), route length, round trip and the stations where it refuels (`Refuelling.VehiclesRefuellingAt`). `World.Results/VehiclePathResults.Compute` builds it.
- **The fourth job**: `ResultKind.Vehicles`, its version in `ResultKinds`, the internal GET/PUT/failure routes, and `SnapshotImportedHandler` runs `vehicles` beside analysis, rails and pipes. The import's pending row, the startup re-queue and the 204 when current come with `ResultKinds.All`, unchanged.
- **`GET /api/v1/world/snapshots/{id}/vehicles`** (`World/Vehicles/VehicleEndpoints`): 200 with `VehiclesResponse`, 202 while pending, a problem `World.VehiclesFailed` with the reason, and `holdsVehiclePaths: false` with no vehicles for a snapshot without vehicle paths.
- **Web**: `vehiclesOnTheMap` takes the snapshot, loads `/vehicles` and answers `listing` (`pending`, `failed` with the reason, `notRead`, or `ready` with each vehicle's swatch colour, kind, name and error) and `offersTab`. `VehiclesTab` (`web/src/app/world/vehicles/vehicles-tab.*`) shows it; the map page puts it after Trains.
- **Fixture and guard** (ADR-0017): `tests/SatisfactoryLedger.World.Tests/Fixtures/TruckTestWorldVehicles.json`, the Truck Test World's stored result, and `VehiclesFixtureTests`, which fails when the job no longer works it out (raise `VehiclePathsResult.CurrentVersion`, then `REGENERATE_VEHICLE_FIXTURES=1`).
- **Tests**: `VehicleRouteTests`, `RoundTripTests`, `VehicleErrorTests` (layouts built in the test); `TruckTestWorldRouteTests` (R1 uphill, R2's left lane, T3/T4's truck with no way back from *Only explorer*, the explorer that reaches it, E2, no tie); `VehiclesResultTests`; `WorldVehiclesApiTests` (integration: stored on import, 202, failed, not read, 204 when current, re-queue); Vitest for the listing and the tab; Playwright: the Vehicles tab pending then listed (`vehicles-tab` shot), failed, not read.

## .NET points

- **`PriorityQueue<TElement, TPriority>`** keeps the priority apart and has no decrease-key; **`ReferenceEqualityComparer`** keys a dictionary of records by identity, as Java's `IdentityHashMap`; **`[GeneratedRegex]`** compiles a regex at build time. All three in the primer.
- **C# 14 `extension(VehiclePathsResult) { static Compute(…) }`** adds a static factory to a contract type from the Results assembly, as the rails and pipes do: the contract stays a plain record, and `VehiclePathsResult.Compute` reads like a static method on it. Java has no equivalent; a `VehiclePathsResults.compute(…)` utility class is the nearest.

## Design

- **Vehicle path layout** (deepened): `RouteOf`, `StationAt` and `RoundTripSecondsOf` join its interface; `ShortestWay` (internal) hides the graph, the type rule, the virtual length per vehicle type, the integer steps and the tie count. `StationAt` and `RoundTripSecondsOf` are wider than the spec's interface: the result needs a stop's station and a round trip, and both read the layout's stations, so they belong there rather than in `VehiclePathResults`.
- **`Vehicle.ErrorWording`**: the game's wording sits on the vehicle, so the result only copies it.
- **Web**: `vehiclesOnTheMap` grows as the spec's module 8 says ("the Vehicles tab's listing"); `vehicleListing` is its pure part, `VehiclesTab` only draws it.
- Deletion test: deleting `ShortestWay` puts the search back into `RouteOf`, one caller; it's kept apart because it's the one part with its own state per vehicle type. Deleting `vehicleListing` would put the same states into the template.

## Shortcuts

- **A stop whose GUID names no path node is still dropped by the reader** (#405's shortcut): the Truck Test World has none, so no leg says *no way* for it. Deep version: the reader keeps it and the leg has no way. Left for #412.
- **The vehicles' swatches take the trains' palette through `trainColours`**: one palette, named after trains. Deep version: one *route colours* function for both. Why now: #409 draws the outline in that colour and may change it.
- **The recorded answers were added, not recorded anew**: the Truck Test World's `/vehicles` from a throwaway test over its snapshot (`VehiclesResponse.From` of the computed result), and `{ holdsVehiclePaths: true, vehicles: [] }` for the other three worlds, which is what a fresh import of them answers. `record-e2e.sh` now waits for `vehicles` too, so the next recording makes them for real.

## Cases the rule doesn't settle (for the owner)

- **The round trip** is the time between docks of the vehicle's record at its first stop that has one of two docks or more; the records at its stops differ by hundredths of a second (f1: 166.31 s and 166.29 s). None: no round trip.
- **A path whose verdict says the vehicle can't drive it** (too steep) is still taken: the rule names the path type only, and every verdict in the Truck Test World is `Valid`.
- **A fluid truck** is judged by the Truck verdict's virtual length: the game saves none for the fluid truck.

## Technical choices to overrule

- **A path with no verdict for the vehicle's type** takes any verdict's virtual length, and with no verdict at all (a legacy path may have none) the length of its curve points' straight lines.
- **Lengths in the result** are rounded to the millimetre; the round trip keeps the record's decimals.
- **An unnamed vehicle** is listed as *Unnamed*, after its swatch, before its kind. The list keeps the result's order (by name, so the unnamed come first).
- **The Vehicles tab shows only when there is something to say**: the snapshot holds vehicle paths or truck stations, or its vehicles weren't read or failed. The Development, Pipe and Train Test Worlds get no tab. With the Vehicles tab, the Truck Test World has ten tabs, more than an iPhone's width: the phone's tab bar now scrolls sideways (`sidebar.scss`).
- **The error** shows on a line of its own below the name, red `#e53935` with the `error` icon.
- **The tab's icon** is `local_shipping`, the vehicle path toggle's.

# Vehicle path design risks name their nearest station

Ticket #502 of spec #500, after #501 did the same for the rails: every **vehicle path design risk** carries its **nearest station**, the truck station on the same vehicle path network closest to it in a straight line in 3D, with its name and the distance in metres.

## What was built

- **World.Domain:** `VehiclePathDesignRisks.Find` maps each node and each truck station to its network, and sets `NearestStation` on every risk it found with `NearestStation.To(place, stations)`, the rule #501 put in `Domain/Risks/NearestStation.cs`. A truck station has a `Place` of its own, so nothing new places it.
- **The stored result:** `VehiclePathDesignRiskResult.NearestStation` (`NearestStationDocument?`, rounded to 0.1 m). `VehiclePathsResult.CurrentVersion` goes from 8 to 9 (ADR-0037). The stored Truck Test World fixture (`World.Tests/Fixtures/TruckTestWorldVehicles.json`) was written anew with `REGENERATE_VEHICLE_FIXTURES=1`; its diff is the version and a nearest station on each of the three dead ends (B3 1 at 41.3 m, E2 Wrong Out at 15.3 m, E2 Wrong In at 26.1 m).
- **The API:** `VehiclePathDesignRiskResponse.NearestStation`, in `openapi.json` with the `NearestStationResponse` schema from #501; six web specs name `nearestStation: null`.
- **Tests:** `World.Domain.Tests/VehiclePaths/NearestTruckStationTests.cs` (the closest in 3D, a closer station on another network never named, none on a network without a station, a station off the paths not its own nearest), and `WorldVehiclesApiTests.A_vehicle_path_design_risk_names_its_nearest_station_and_how_far_it_is`. `VehiclePathLayoutBuilder.Node` and `.Station` take an optional `z`.

## .NET points

- **`DistinctBy` before `ToDictionary`:** `ToDictionary` throws on a duplicate key, where Java's `Collectors.toMap` throws too unless given a merge function. `DistinctBy(entry => entry.SitsAt)` keeps the first, as a guard should a node id ever also be a station id.
- **`TryGetValue` with `out`:** `networkOf.TryGetValue(risk.SitsAt, out VehiclePathNetwork? network)` looks up and binds in one expression, in a ternary. Java needs `get` and a null check, or `Optional.ofNullable(map.get(key))`.

## Design

- **The owning module:** the vehicle path design risk finder in World.Domain. `VehiclePathDesignRisk` gains one init-only property; the finder hides which network a risk is on, its stations and the distance. The rule is the one `NearestStation` the rail finder uses, so both families give the same shape.

## Shortcuts

None.

## Technical choices to overrule

- **A station off the paths is not its own nearest station.** It sits alone in a network of its own, so it names a station only when another station docks at the same node; otherwise none, and its `station` field already names it.
- **A risk's network is found by what it sits at:** a dead end by its node, a station off the paths by its station.
- **A dead end with no known node place has no nearest station**, as a rail design risk with no position.
- **The rounding to 0.1 m and the tie by name** are #501's, through the same `NearestStation`.

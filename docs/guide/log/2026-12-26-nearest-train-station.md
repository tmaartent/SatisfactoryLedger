# Rail design risks name their nearest station

Ticket #501 of spec #500: every **rail design risk** carries its **nearest station**, the train station on the same rail network closest to it in a straight line in 3D, with its name and the distance in metres.

## What was built

- **World.Domain:** `RailDesignRisks.Find` already set `Unused` on each risk from the network its tracks are on; the same `with` now sets `NearestStation` too. It finds the network of the risk's first track, takes that network's `Stations`, and hands them to `NearestStation.To(place, stations)` (`Risks/NearestStation.cs`), which measures `PointInMetres.DistanceTo` (3D) and keeps the closest. No place, or no station on the network, gives `null`.
- **Where a train station stands:** `RailLayout.PlaceOf(TrainStation)`, midway between the two ends of the station's track.
- **The stored result:** `RailDesignRiskResult.NearestStation` is a `NearestStationDocument(Name, Metres)`, rounded to 0.1 m by `RiskReports.NearestStationOf`, like the risks' numbers in metres. `RailsResult.CurrentVersion` goes from 4 to 5 (ADR-0037), so every snapshot's rails are worked out again at the next start; `RailKindsTests` pins the kind texts to version 5, unchanged.
- **The API:** `RailDesignRiskResponse.NearestStation` is a `NearestStationResponse?`; `openapi.json` gains the `NearestStationResponse` schema, and eight web specs that build a `RailDesignRiskResponse` by hand name `nearestStation: null`.
- **Tests:** `World.Domain.Tests/Rails/NearestTrainStationTests.cs` (the closest station in 3D, a closer station on another network never named, none on a network without a station) and `WorldRailsApiTests.A_rail_design_risk_names_its_nearest_station_and_how_far_it_is` (the test world's first risk: Skövde, 8 m).

## .NET points

- **An extra `init` property, set in the same `with`:** `risk with { Unused = …, NearestStation = … }` sets two init-only properties in one copy. Every `RailDesignRisk.Found(...)` call stays as it was. Java: a record has no withers, so you'd rebuild it through its constructor.
- **Nullable, yet required:** the new `NearestStationResponse?` is `required` in `openapi.json`, so the generated TypeScript type has `nearestStation: NearestStationResponse | null`, not an optional property. See the primer.

## Design

- **The owning module:** the rail design risk finder in World.Domain. Its interface grows by one property on `RailDesignRisk`; it hides which network a risk sits on, which stations belong to it, where a station stands and how the distance is measured.
- **`NearestStation`** sits in `Domain/Risks`, beside `DesignRiskNumber`, because the vehicle path finder (#502) uses the same shape and the same rule. Deletion test: without it, both finders would each sort stations by distance.

## Shortcuts

- **Where a train station stands is worked out twice:** `RailLayout.PlaceOf(TrainStation)` in the domain, and `RailShapes.BuildingOf` in World.Results, which takes the midpoint of the two rounded ends of the same track for the map's station building. The deep version: `RailShapes` asks `RailLayout.PlaceOf(station)` and rounds once. Left now because the rounding of the map's stored building positions could change in the last centimetre, which is a change to the map's answers, not to this ticket.

## Technical choices to overrule

- **A train station stands midway between the two ends of its own track** (the track its building sits on), not on its platforms' tracks, and not on its curve's midpoint. The map draws the building at the same spot.
- **A risk with no position has no nearest station**, even on a network with stations.
- **A risk's network is the network of its first track.** A rail design risk's tracks all lie on one network; a risk with no tracks has none.
- **A tie goes to the station whose name comes first** (ordinal), so the answer doesn't depend on the order the save lists them in.
- **The distance is rounded to 0.1 m in the stored result**, like every other distance in a design risk's numbers.

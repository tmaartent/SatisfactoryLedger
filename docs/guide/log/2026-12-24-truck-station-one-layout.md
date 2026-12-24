# A truck station's map answer, built from one layout (#455)

Ticket #455 of spec #449, the first half of card 6 of the architecture review of 2026-12-24. Nothing visible changes and the map answer stays the same.

## What was built

One `/map` request used to build the vehicle path layout three times (`VehiclePathShapes.Of`, `VehiclePathShapesToMap.TruckStationsOf`, and `SnapshotDocument.ToWorldGraph` through `RefuellingAtTruckStations`). It worked out the truck stations' refuelling twice, and built a whole world graph just to find a station's cargo. The mapper decided what the cargo was. Now:

- **`VehiclePathShapes.Of(document, inTheFlow)`** (`World.Results`) builds the layout once and the refuelling once, and gives each `TruckStationShape` whole: network, refuelling, vehicles, and now also `Cargo`, `FuelInSlot` and `Holds`.
- **`StationCargo`** (`World.Domain/VehiclePaths`) no longer takes a `WorldGraph`. It takes the layout, one **`StationInTheFlow`** per station in the flow (the fuel in its slot, its stock, and what the belts into it bring), and the refuelling the shapes module already worked out. With those it applies the cargo rule (glossary *Station cargo*). An empty slot still counts the fuel every refuelling vehicle burns as fuel, through `TruckStationRefuelling.FuelWithAnEmptySlot`, the same member `SnapshotDocument.TruckStationOf` uses.
- **`TruckStationsInTheFlow.Of(snapshot)`** (`World/Snapshots`) reads those facts straight from the snapshot's documents: the station's `Burns` and `Stock`, and the lines into it up to a sorting splitter, all without a world graph.
- **`LinesUpstream.Into`** (`World.Domain`) is the breadth-first walk back along the lines into a building. `WorldGraph.LinesInto` used to own this walk; now it is shared by the graph and the documents, so there's still one copy of it.
- **`VehiclePathShapesToMap.TruckStationsOf(shapes)`** only copies the station.

The map request no longer calls `ToWorldGraph`, so it builds the layout once and the refuelling once.

Files: `World.Domain/LinesUpstream.cs` (new), `World.Domain/WorldGraph.cs`, `World.Domain/VehiclePaths/StationCargo.cs`, `World.Domain/VehiclePaths/StationInTheFlow.cs` (new), `World.Results/VehiclePathShapes.cs`, `World.Results/TruckStationShape.cs`, `World/Snapshots/TruckStationsInTheFlow.cs` (new), `World/Map/VehiclePathShapesToMap.cs`, `World/Map/WorldMap.cs`.

## .NET points worth noticing

- **A generic method whose type the compiler infers from lambdas** (`LinesUpstream.Into<TLine>`): the world graph passes `Logistics` and the documents pass `BuildableDocument`, and neither call names the type. This is the same as a Java static `<T>` method with `Function` parameters. Added to the primer.
- **`ILookup` for the documents' upstream** (`ToLookup(connection => To, connection => from)`): a missing key gives an empty sequence, so the walk needs no `TryGetValue`, just as in `WorldGraph`.

## Design

- **The module that owns truck stations' answer** is `VehiclePathShapes`. Its interface widens by one parameter: the stations' facts from the flow. It hides the layout, the refuelling and the cargo rule from the map.
- **The cargo rule** stays in `StationCargo`, and its interface narrows: the facts it reads instead of the whole world graph.
- **The design question: a station's cargo without building a world graph.** `World.Results` can't see `SnapshotDocument` (it references only `World.Domain` and `World.Contracts`), and the map uses the world graph for nothing else. So the facts the cargo needs come from the snapshot's documents through `TruckStationsInTheFlow`, and the walk along the lines was pulled out of `WorldGraph` into `LinesUpstream`, so the graph and the documents share one copy of it. Two adapters (graph, documents) over one walk: a real seam.
- **Deletion test:** delete `TruckStationsInTheFlow` and the three facts would have to be looked up in the map again (or a world graph built). Delete `LinesUpstream` and the same walk would be written twice. Delete `StationInTheFlow` and `StationCargo` would need the graph back. Each one earns its place.
- `SnapshotDocument.RefuellingAtTruckStations` still builds a layout of its own for the flow analysis, traces and pipes. It is no longer on the map's path.

## Shortcuts

- **`ToWorldGraph` builds its own vehicle path layout** (`SnapshotDocument.RefuellingAtTruckStations`) for the analysis and the other graph users, apart from the shapes module. The deep version is one layout per snapshot that the graph and the shapes module both take. It was left because the map no longer reaches it, and the ticket is about the map. Carded for #459.

## Tests

- `StationCargoTests` now builds the cargo from `StationInTheFlow` facts instead of a world graph. The two unload tests are kept. New tests: *A station that loads gets what it holds and what its belts bring*, *The fuel in a station's slot is not its cargo*, *The fuel every refuelling vehicle burns is not the cargo of a station with an empty slot*, and *A station that loads but is not in the flow has no cargo*.
- **Moved:** `StationCargoTests.What_waits_before_a_sorting_splitter_is_not_taken_for_the_cargo` → `World.Tests/TruckStationsInTheFlowTests.What_waits_before_a_sorting_splitter_is_not_brought_to_a_truck_station`, because the sorter rule now lives in the walk over the documents.
- New in `TruckStationsInTheFlowTests`: what the belts into *IO IN* carry (its fuel belt included), and a station off the belts and pipes is not in the flow.
- `VehiclePathsOnTheMapTests` and `WorldMapTests` pass unchanged.

## Technical choices to overrule

- **What a station holds is read from its saved `Stock`**, not from its inventory in the world graph. The graph's `Consumer.Inventory` only exists when the snapshot's storage copy knows the station's class. A truck station's class is always in that copy, so the answer is the same.
- **`StationCargo` takes the refuelling as a third input** rather than working it out itself, so it is worked out once, in `VehiclePathShapes`.
- **The generic walk `LinesUpstream.Into`** instead of a second, document-only copy of `WorldGraph.LinesInto`.
- **`TruckStationsInTheFlow` lives in `World/Snapshots`** beside `SnapshotDocument`, since it reads only the snapshot's documents.

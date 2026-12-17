# Train stations as buildings in the 3D view

Part of spec #357 (PR #369). Train stations and empty platforms were fixed-height slabs along their track, so they looked odd beside the freight and fluid platforms, which are drawn as buildings from the catalog's footprints. Now they are drawn the same way: the box of their class's footprint, placed and turned like a building.

## What was built

- **Save to rail document:** the save reader keeps each station's and platform's class (`ClassName` on `TrainStation` and `Platform` in `World.Domain/Rails`, set in `SaveFileReader.cs`), and the rail document stores it (`TrainStationDocument`, `PlatformDocument`, `SavedRailLayout.cs`, `DocumentToLayout.cs`).
- **Footprints:** a snapshot copies the footprints of every class it draws, now the stations' and platforms' too (`SavedWorld.DrawnClasses`, used by `ImportSaveHandler` and `SnapshotDocument.Create`). The catalog has footprints for `Build_TrainStation_C`, `Build_TrainPlatformEmpty_C` and `Build_TrainPlatformEmpty_02_C`, all 16 × 34 m like the freight platform, 21 m, 8 m and 9 m high.
- **Rail shapes:** `RailShapes` answers a `RailBuildingResult` (class, where it stands, yaw) per station and platform; `RailShapesToMap` puts it on `/map` as `building`.
- **3D view:** `rails-in-the-scene.ts` draws a station or empty platform from `buildingBoxes` when its class has a footprint, in the colour it had (station orange, empty platform grey), still as scenery and still pressed into the Info panel. Without a footprint it keeps the slab.
- **Tests:** `WorldMapTests` (a station's building, a platform placed and turned as the save has its building, the station's footprint on the map, an older snapshot without a building), `SnapshotDocumentTests` (the footprints copied), `rails-in-the-scene.spec.ts` (the box of the station, the slab of a platform without a footprint). The e2e answers are recorded anew: only the three `/map` answers changed.
- **e2e:** `rails-3d.spec.ts` counts the station pixels with the phone's legend folded. The tall boxes reach under the legend, and the legend loses a row when the blocks are worked out, which changed the count although the view didn't turn.

## .NET points

- `public string? ClassName { get; init; }` beside a positional record: an optional value set with an object initializer (`new Platform(...) { ClassName = ... }`), like a builder's optional setter in Java, without widening the constructor every caller uses.
- A trailing parameter with a default (`string? ClassName = null`) on a stored document record keeps older JSON readable: `System.Text.Json` fills a missing property with the parameter's default, as Jackson leaves a missing field null.

## Design

The Rail shapes module (`World.Results/RailShapes.cs`) owns where a rail piece is drawn; its interface grows by one optional field per station and platform. The rule of where a station stands (the middle of its own track, turned the way it faces) is hidden inside it. Deleting `RailBuildingResult` would spread that rule over the map endpoint and the web view.

## Shortcuts

- None.

## Technical choices to overrule

- **Position and yaw are derived, not stored:** a station or platform stands on the middle of its own track, at the track's height, turned the way it faces (yaw from its facing). In the fixtures this matches the freight platforms' saved position and yaw exactly. Storing the save's own transform would mean one more field in the rail document.
- **The class is stored:** it comes from the save, not parsed from the id.
- **Worlds imported before this keep the slab until they are imported again:** their rail document has no class, and their snapshot has no footprint for station classes.
- **`building.position` is in centimetres**, as the map's buildings are, so the web view feeds it straight to `buildingBoxes`; the station's `from`/`to` stay in metres.
- **Empty platforms stay grey** (`markerColours.empty`), not station orange, as they were.
- **The fallback is the old slab** for a class the catalog has no footprint for.

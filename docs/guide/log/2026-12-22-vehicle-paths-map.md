# Step 2026-12-22 · Vehicle paths on the map

**Goal:** ticket #405 of spec #402. The save reader reads the vehicle paths, the snapshot keeps them, `/map` carries their shapes, and the map draws them on a layer of their own. Branch `feat/405-vehicle-paths-map`, from `feat/402-vehicles-on-the-map`.

## What was built

- **The fork knows the fluid truck** (`external/SatisfactorySaveNet`, `KnownConstants.Vehicles`): `BP_FluidTruck_C` beside the truck, so its extra data reads as a truck's. Committed and pushed to the fork's `fix/v1.2` (6904cbe); the submodule points at it.
- **The save reader** (`World.SaveFile`):
  - `VehiclePathsFromSave.Of` reads every `Build_VehiclePath_*` actor: its type, start and end node, curve (`mSplinePoints`, the same spline as a track's), the game's verdict and virtual length per vehicle type (`mValidationData`, one per path preset: tractor, truck, explorer, factory cart), which of its blocks overlap another path's (`mPathBlocks`), and the legacy mark (`mIsLegacyPath`, from the game's `FGVehiclePathSegment.h`).
  - It reads the vehicles that drive by themselves (`FGWheeledVehicleIdentifier` with `mIsAutopilotEnabled`): id, type, name and stops. A stop is the path node whose `mPathNodeGUID` the route names.
  - `VehiclePathClasses` holds the class names, as `RailClasses` does for the rails. `SavedWorld.VehiclePaths` is the part, `SavedVehiclePaths.None` by default.
- **`VehiclePathLayout`** (new, `World.Domain/VehiclePaths/`): its paths and vehicles, its **vehicle path networks** (paths joined at their nodes, the largest first), whether a network is **unused** (no vehicle has a stop on it), and its **intersection groups** (overlapping blocks chained together; a legacy path takes no part).
- **The snapshot** gains `VehiclePaths`, a `VehiclePathLayoutDocument` (`World.Contracts/VehiclePaths/`), under snapshot version **18**. A version 2–17 snapshot reads with `VehiclePaths` null: not read.
- **Vehicle path shapes** (`World.Results/VehiclePathShapes`): from the document, through the layout, each path's curve in metres, type, network, unused, legacy, intersection and verdicts. `/map` copies them into `vehiclePaths` (`Map/VehiclePathShapesToMap`). ADR-0024 is amended.
- **The Truck Test World** is a fixture: `tests/SatisfactoryLedger.World.SaveFile.Tests/Fixtures/TruckTestWorld.sav`, the save `Truck Test World.sav.sav` that #383 closed on.
- **On the map** (`web/src/app/world/vehicles/`):
  - `pathLooks` (pure, a sibling of `trackLooks`): each path's look, the legend keys the snapshot holds, the legend line ("189 vehicle paths in 24 vehicle path networks, 1 unused"), and the network text.
  - `vehiclesOnTheMap`: the layer, its toggle signal, and the clicked path's facts (`vehiclePathFacts`). `VehiclePathLayer` hides Leaflet.
  - The map page has a *Vehicle path layer* toggle beside the rails', shown only when the snapshot holds paths; a *Vehicle paths* key in the legend; and a clicked path in the Info panel: its type, network, legacy mark, and the game's verdict and virtual length per vehicle type, with *Clear*.
- **Playwright** `web/e2e/vehicle-paths.spec.ts`, screenshots `vehicle-path-layer` and `vehicle-path-info`.

## What the Truck Test World holds

- **189 vehicle paths**, not 113 as the spec and ticket say: 167 universal, 6 truck, 6 tractor, 6 explorer, 4 factory cart. Counted twice (the reader, and `save-trucks.sh --paths`).
- **28 vehicles drive by themselves**, not 19: 22 trucks, 2 fluid trucks, 1 tractor, 2 explorers, 1 factory cart. "E2 WRONG TRUCK" and "E4 WRONG" have autopilot off and are left out.
- **No legacy path**: B8 was never built. The legacy mark is tested on a path built in the test.
- **One unused network**: E4's, since its truck doesn't drive by itself.
- **B2's crossings** `…102514`, `…104243`, `…098217`, `…103200` form one intersection group, and `…103564`/`…099033` another, as #383 found.

## Measuring the curves (no simplification)

The owner's newest save (`Clean Stop.sav`, 12 Dec, copied to the scratchpad) holds **no vehicle paths**: it was saved before 1.2. So the measurement is on the Truck Test World: 189 paths, **2,718 curve points**, the shapes take **6 ms** warm (164 ms on the first call, with the JIT) and **426 kB** of the `/map` answer. The map draws them at once. Not slow, so no card for simplification; but the bytes grow with the world (see *Shortcuts*).

## .NET points

- **A `using` alias** names one of two types of the same name (`Vehicle` in the rails and in the vehicle paths): Java has no import alias. An alias that shares its name with a neighbouring namespace (`Rails`) loses to it. Both in the primer.
- **The fork as a git submodule**: a change to it is a commit in the fork, pushed, and then the pointer (`external/SatisfactorySaveNet`) moves in the ledger's commit. Like a Maven dependency on a fork, but pinned to a commit instead of a version.

## Design

- **Save reader** (`World.SaveFile`, deepened): `SavedWorld` gains `VehiclePaths`; the 1.2 class names, the autopilot flag, GUID stops and the fork's property shapes stay inside `VehiclePathsFromSave` and `VehiclePathClasses`.
- **`VehiclePathLayout`** (new, deep): three questions (networks, unused, intersection groups) over a union-find (`Joined<T>`, internal). Deletion test: without it, the shapes, the 3D view (#410) and the risks would each rebuild the graph.
- **Snapshot document** (deepened): one optional part, one version.
- **Vehicle path shapes** (new, in `World.Results`): one call from the document to the shapes; `/map` only copies.
- **`vehiclesOnTheMap`** (new, web): the map page only places the toggle, the legend and the Info section.

## Shortcuts

- **Stations aren't read yet** (#406): a station's docking node joins the layout only through the paths, so a station off the paths isn't a network of its own yet. Deep version: the layout takes the docking nodes too. Why now: #406 grows the layout with the stations.
- **Vehicles are read with their stops only**: no error, no fuel (#407, #408). The layout needs only the stops for *unused*.
- **A stop whose GUID names no path node is dropped** in the reader. Deep version: the vehicle keeps it, so #408 can say the leg has no way. Why now: nothing reads it yet.
- **The `/map` answer grows with every curve point** (426 kB for 189 paths, with three tangents per point). Card for the next architecture review: send the curves sampled, or without tangents, if a big world's map loads slowly.
- **The recorded answers for the Truck Test World came from an integration test, not `record-e2e.sh`**: the owner's checkout held the AppHost's ports, so this worktree's couldn't start. A throwaway test imported `TruckTestWorld.sav` into the integration tests' API and wrote its seven snapshot answers; they're merged into `web/e2e/fixtures/api.json` with the Truck Test World's empty arrangements, and every other `/map` answer gained `vehiclePaths: []`. `record-e2e.sh` and `record.mjs` now import and visit the Truck Test World, so the next recording makes them for real.

## Technical choices to overrule

- **The verdict keeps the game's word** (`Valid`, or what follows `::`); the Info panel shows `Valid` as *can drive it* and any other as its words split ("too steep").
- **Virtual length per vehicle type**, not one per path: the save holds one per path preset (they differ by centimetres: 64.08, 64.00, 64.03 m). Stored to 0.01 mm, shown to the centimetre.
- **A path is hatched whole** when any of its blocks is in an intersection, as the rails hatch a whole track in a path block; the save doesn't say where along the path a block lies.
- **Looks:** neutral `#d7ccc8`, legacy purple `#9575cd` dashed 6 4, unused `#6d6560` dashed 4 4 with a fainter casing, hatching 2 5 as the rails'. One chevron per path at its middle, from zoom 1 (closer than the rails' signals: at the whole Truck Test World they crowd the paths).
- **The path pane lies just below the rails'** (z 449), and the toggles share one row (`.layer-toggles`), the vehicle path toggle left of the rails'.
- **A click elsewhere on the map lets go of the path**, as does *Clear* in the Info panel.
- **A vehicle's name** is the identifier's text as saved: an unnamed one reads as the game's key ("Transport/RoadVehicles/Truck"). #408 shows the list, and may want the game's display name.
- **The map doesn't fit a world without machines**: the Truck Test World opens at the world's origin, as before. The Playwright test pans to the paths.

## Tests

- .NET: `VehiclePathNetworkTests`, `IntersectionGroupTests` (layouts built in the test), `SavedVehiclePathsTests` (the reader on the Truck Test World and a hand-built legacy path; the fork's vehicle list), `TruckTestWorldVehiclePathsTests` (B2's groups, used and unused networks), `VehiclePathsOnTheMapTests` (`/map`'s shapes, and none for a snapshot without paths or of version 17), `VehiclePathKindsTests` (the enum twins). `SnapshotDocumentTests` expect version 18.
- Web: `path-looks.spec.ts`, `vehicles-on-the-map.spec.ts` (a real Leaflet map); Playwright `vehicle-paths.spec.ts` on recorded answers.

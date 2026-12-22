# Step 2026-12-22 · Truck stations on the map

**Goal:** ticket #406 of spec #402. The save reader reads the truck stations, the layout puts each in the network of its docking node, `/map` carries them as shapes, and the map draws them as L and U markers with an Info panel. Branch `feat/406-truck-stations-map`, from `feat/402-vehicles-on-the-map`. An earlier run was cut off partway; this one finished it on top of its two commits.

## What was built

- **The save reader** (`World.SaveFile/VehiclePathsFromSave.StationsOf`): every `Build_TruckStation_C` and `Build_FluidTruckStation_C` with a `mDockingPathNode`: its id, name (from its `FGDockingStationIdentifier`), docking node, place, load or unload (`mIsInLoadMode`, absent = loads) and fluid. `VehiclePathClasses` holds the class names.
- **A station never renamed has no name**: the game saves its default name as a string-table reference (`TableId` + key `Transport/RoadVehicles/Infrastructure/TruckStation`), which the reader used to show as the key. It now reads as `""`, and the map names it after its kind: *Truck station* or *Fluid truck station*. The Truck Test World holds 14 of them.
- **`VehiclePathLayout`** takes the stations: a station sits in the network its docking node joins, and a docking node that joins no path is a network of its own, unused while no vehicle stops there. E1's ("E1 BUILT BEFORE") and V4's ("Not connected station") are the two (`TruckTestWorldVehiclePathsTests`).
- **Shapes and `/map`**: `VehiclePathShapes` gains the truck stations (place, name, unloads, fluid, network, unused); `/map` carries them as `truckStations` (`Map/MapTruckStation`).
- **On the map** (`web/src/app/world/vehicles/`):
  - `pathLooks` gains `station(id)` (L or U, colour by form), the legend's station keys, the stations in the legend line ("189 vehicle paths and 51 truck stations in 26 vehicle path networks, 3 unused") and a station's network text.
  - `vehiclesOnTheMap` takes the `/map` answer's `vehiclePaths` and `truckStations`, and answers `pickedStation` beside `picked`: one clicked piece at a time. `truckStationFacts` turns a station into its name, *Loads*/*Unloads*, *Solid*/*Fluid* and network.
  - `VehiclePathLayer` draws each station as a 16 px square marker with its letter, in a child pane above the paths; the toggle hides them with the paths.
  - The map page shows a clicked station in the Info panel (name, what it does and its form, network, *Clear*), and the two station keys in the *Vehicle paths* legend.
- **3D**: a truck station stays drawn once, from its footprint; `areaInTheScene` draws nothing for `truckStations` (a test in `area-in-the-scene.spec.ts` guards it).
- **Playwright**: the vehicle path journey in `web/e2e/vehicle-paths.spec.ts` now asserts the markers, their letters and colours, the legend, and a click on *IO OUT*; new screenshot `truck-station-info`, and `vehicle-path-layer` now shows the markers.

## .NET points

- **A property pattern in a `switch` expression**: `TextProperty { TableId: not null } => ""` matches on the type and on a property's value in one arm, before the general `TextProperty name => …` arm. Java 21's record patterns come closest, but only deconstruct records; C# matches any object's properties.

## Design

- **Save reader** (deepened): the stations join the vehicle path part; the identifier objects and the string-table name stay inside it.
- **`VehiclePathLayout`** (deepened): its networks hold stations too. Its interface grows by `Stations` and `VehiclePathNetwork.Stations`; the union-find hides how a lone docking node becomes a network.
- **`vehiclesOnTheMap`** (deepened): one more thing a click hits. The map page only places the Info section; Leaflet, the pane and the marker stay in `VehiclePathLayer`.

## Shortcuts

- **No fuel mark on a station yet**: the spec's ⛽ waits for what a station hands out (#407). Deep version: `pathLooks.station` answers the mark from the station's fuel burn. Why now: nothing knows it yet.
- **The Info panel shows no vehicles that stop at the station, nor fuel per minute** (user story 12): both need the vehicles' result (#408) and the burn (#407).
- **The Truck Test World's recorded `/map` answer was edited, not recorded anew**: the earlier run added its `truckStations`; the 14 unnamed stations' names were set to `""` by hand to match the reader's change. The next `record-e2e.sh` run makes them for real.

## Technical choices to overrule

- **Looks**: a 16 px square, letter L or U, brown `#8d6e63` for solid and light blue `#4fc3f7` for fluid, with a black border; the picked one gets a yellow outline, as a picked path does.
- **Station names never renamed** show the game's default text in English (*Truck station*, *Fluid truck station*) rather than the string-table key.
- **The markers sit in a child pane** of the vehicle paths' pane, at `z-index` 201, so the toggle and the locators keep one pane; they stay below the rails' pane.
- **A station on its own counts as a network** in the legend line and the network numbering, so "3 unused" counts E4's paths and the two lone stations.

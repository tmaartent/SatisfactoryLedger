# Step 2026-12-22 · What truck stations burn

**Goal:** ticket #407 of spec #402. The save reader reads each truck station's records and each vehicle's error and fuel; `DroneRefuelling` becomes one `Refuelling` module for drone ports and truck stations; the flow, the findings and the map use what a truck station burns (BR-A28, ADR-0038). Branch `feat/407-truck-station-fuel`, from `feat/402-vehicles-on-the-map`.

## What was built

- **The save reader** (`World.SaveFile/VehiclePathsFromSave`):
  - each truck station's `mVehicleTracking` as **station records** (`Domain/VehiclePaths/StationRecord`): vehicle, fuel per dock (`AverageFuelConsumptionPerDock`), time between docks (`AverageTimeBetweenDocks`), ever refuelled (`bHasEverBeenRefueled`). An absent property is the game's default (0, false).
  - each vehicle's saved **vehicle error** (`mCurrentAutopilotErrorStatus`, e.g. `StationUnreachable`) and its **fuel**: the item in its tank, else the fuel type it was set to. f1 holds Coal.
  - The station keeps every record, the stale ones too; `Refuelling` decides which count.
- **`Refuelling`** (`World.Domain/Refuelling.cs`, was `DroneRefuelling`): `OfDronePorts(…)` (unchanged) and `OfTruckStations(stations, vehicles)`, each answering a `FuelBurn` per station or port: `Known(rate)`, `NoOneRefuels` (was `NoDroneRefuels`) or `NotKnown`. For a truck station:
  - a record counts when its vehicle is among the layout's vehicles (they drive by themselves) and has the station's docking node among its stops;
  - a vehicle with the station among its stops and no record there, or with a record of a single dock (time between docks 0), leaves the rate **not known**;
  - the rate is Σ fuel per dock ÷ time between docks over the counted records that ever refuelled; none refuels: **no one refuels**.
  - `VehiclesRefuellingAt(station, vehicles)` answers which vehicles refuel there (the map's fuel name).
- **The snapshot** (`SnapshotDocument.ToWorldGraph`): the flow takes the truck stations' burns from `Refuelling`, for the stations with fuel in their slot, as for drone ports. A snapshot whose vehicle path part has no records (`TruckStationDocument.Records` null) or no vehicle path part keeps BR-A8's "what's left". The snapshot version stays 18 (it was raised by #405 on this spec's branch and never reached `main`); the analysis version stays.
- **Findings** (`SnapshotAnalysis`): `truckStations` beside `dronePorts`, as `TruckStationFinding` (its `noVehicleRefuels` mirrors `noDroneRefuels`). One `Refuelled(…)` builds both lists, split by the snapshot's truck station ids, so a truck station never lands among the drone ports. Their fuel counts like a generator's through `FuelBurn`, as a drone port's does.
- **`/map`**: each truck station carries `refuelling` (`known`, `notKnown`, `noVehicleRefuels`), `fuelPerMinute` (when known, 4 decimals), `fuel` (the refuelling vehicles' fuel, when they agree) and `vehicles` (name and type of each vehicle that stops there).
- **On the map** (`web/src/app/world/vehicles/`): `pathLooks.station` answers `refuels`; the marker gets an amber dot (`.refuels`), the legend the key *Fuel mark: a vehicle refuels here*. A clicked station's Info shows *Hands out 0.0451 Coal a minute* (or *No vehicle refuels here*, or why it isn't known) and the vehicles that stop there, an unnamed one by its kind.
- **BR-A28** left `untested-rules.txt`. Glossary: **station record**.
- **Playwright**: the vehicle path journey asserts the fuel marks, the key, IO OUT's fuel line and its vehicle; the `truck-station-info` shot shows them.

## .NET points

- **An `init` property beside a positional record**: `TruckStation(…) { Records = … }` and `Vehicle(…) { Error = …, Fuel = … }` add optional members without touching every constructor call, like a builder's optional setter in Java, but checked at compile time and immutable after construction.
- **`(decimal)` of a tiny `float` is 0**: the factory cart's fuel per dock, 1.23e-30, reads as 0, and `Rate.FromRecipe` refuses 0. In the primer.

## Design

- **`Refuelling`** (deepened from `DroneRefuelling`): one module answering a burn for drone ports and truck stations. It hides BR-A16's trip cost and BR-A28's record rules (which records count, the sum, the one-dock record). Interface: `OfDronePorts`, `OfTruckStations`, and `VehiclesRefuellingAt`, wider than the spec's single answer: the map needs the fuel the refuelling vehicles take, and that question belongs with the record rules rather than a second copy in the shapes.
- **Save reader** (deepened): records, error and fuel; the property shapes stay inside it.
- **`DocumentToVehiclePathLayout`** is now public: the snapshot builds the layout to ask `Refuelling`, as the shapes do.

## Tests moved

- `World.Domain.Tests/DroneRefuellingTests.cs` → `RefuellingTests.cs` (class `RefuellingTests`); its nine drone tests keep their names, with `BR-A16` per test instead of per class; the truck station tests join them under `BR-A28`.

## Shortcuts

- **A truck station where no vehicle refuels starts a downstream trace as *no drone refuels here*** (BR-A21): the trace cause, its MCP wording and the eval's plain words still name drones. Deep version: a cause *no vehicle refuels here* (the glossary already has the term), in `TraceCause`, the MCP answers and the eval. Why now: it changes the Assistant's tools, which needs an eval run (ADR-0035).
- **Truck station findings aren't shown on the web yet**: the analysis answer carries them; the drone port findings' places (`describeDronePort`, the area page) don't list them. Deep version: one place shows both kinds of findings. Why now: the ticket's visible part is the map's fuel mark and Info.
- **The recorded answers were edited, not recorded anew**: the Truck Test World's `/map` stations gained their fuel fields, and every analysis answer `truckStations` (the Truck Test World's from a throwaway test over `TruckTestWorld.sav` with the test catalog: its stations get no fuel by belt, so every supplied is 0). The next `record-e2e.sh` run makes them for real.
- **A vehicle's error is read and kept, but nothing shows it yet**: #408's Vehicles tab.

## Cases the rule doesn't settle (for the owner)

- **A record of one dock only** has time between docks 0 (b2's three trucks at *b2 in*): the rate would divide by 0. Built as *not known*, like a vehicle without a record yet.
- **A fuel per dock that faded to nothing** (the factory cart's 1.2e-30) with *ever refuelled*: the vehicle still refuels there, at a rate of 0; the station is *known*, not *no one refuels*.
- **"Not known when the Catalog has no energy for the fuel"** never applies: ADR-0038's amendment found fuel per dock counts items, so no energy is asked for.
- **The fuel mark shows only on a station whose rate is known**: *b2 in*, where records say three trucks refuel but a fourth truck has none yet, gets no mark.
- **An unloading station refuels too**: IO OUT unloads, and its record says IO refuelled there, so it gets the mark.

## Technical choices to overrule

- **The fuel mark**: an amber (`#ffb300`) 7 px dot at the marker's top-right corner, and a round key in the legend.
- **The Info wording**: *Hands out 0.0451 Coal a minute*, *No vehicle refuels here*, *What it hands out isn't known: a vehicle that stops here hasn't docked there often enough yet*, and *Vehicles that stop here:* as a list; fuel per minute to 4 decimals, so the Truck Test World's tiny readings show as 0.
- **The station's fuel on the map** is the refuelling vehicles' fuel (tank first, else the fuel type set), not the station's slot: f1's slot is empty but its truck burns Coal. Several fuels: none named.
- **Records stored to 12 decimals** in the snapshot.
- **`TruckStationFinding` is a sibling of `DronePortFinding`**, not one shared type: one type would rename `noDroneRefuels` in the drone port answer, and the ticket keeps drone port results unchanged.
- **Records in the snapshot are nullable**, so a version-18 snapshot imported before this step reads as one without records (BR-A8's "what's left") rather than as stations where no one refuels.

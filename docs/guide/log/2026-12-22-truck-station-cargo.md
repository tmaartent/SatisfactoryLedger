# A truck station says its cargo and its fuel (#402)

The owner on the phone: a station that provides fuel doesn't say so, and no station says what it loads onto its vehicles. Then: "IO has iron ore coming in and it is dropping it off".

## What was built

- **The cargo of a truck station** (`StationCargo`, in the domain beside the vehicle path layout), as item names on the map's answer (`cargo`):
  - a station that **loads**: what it holds, and what's on the belts into it. An item in its fuel slot counts only when the station also holds it as cargo, since a belt with fuel usually feeds the slot. Belts before a sorting splitter don't count: what waits there may go elsewhere.
  - a station that **unloads**: what it holds, and what its vehicles loaded at the stops since their previous unload.
- In the Truck Test World: *IO IN* loads Iron Ore and *IO OUT* unloads it, though *IO OUT* was empty at the save; the same for *E1 IN* and *E1 OUT*.
- **The fuel in its slot** (`fuelInSlot`) and **what it held at the save** (`holds`) are on the map's answer too. The station from the owner's screenshot (*B1 WRONG IN LOOP 1*) has fuel in its slot, but no vehicle has docked there yet, so its *rate* isn't known; the page took that for nothing to say.
- **One text in three places:** the station's own tooltip, its **L**/**U** mark and the Info panel in 3D all use `truckStationLines`. Before, only the mark knew the station's name, fuel and vehicles.

- **Every truck station is drawn as a building** (the owner: *E1 Wrong IN* and *E2 Wrong Out* had their **L** and **U** but no station). The save reader keeps a station as a buildable only when a belt or pipe is linked to it, so 24 of the 51 in the Truck Test World had none. The vehicle path layout now keeps a station's class and yaw, as the rails do for train stations, and `WorldMap` adds the unconnected ones to the map's providers (unloads) and consumers (loads).

## .NET points worth noticing

- `[.. HeldAt(station), .. OnTheBeltsInto(station.Id)]` typed as `HashSet<ItemId>` is a collection expression: the target type decides what is built, so duplicates fall away. Java needs `Stream.concat(...).collect(toSet())`.
- `TakeWhile` stops at the first stop that unloads, as `Stream.takeWhile` does; `OfType<TruckStation>()` drops the nulls and narrows the type in one step.

## Design

- `StationCargo` owns the concept and hides the walk over belts and stops; its interface is `Of(station)`. Deleting it would put both walks into the map's mapper.
- The map builds the world graph for it, which it didn't do before.

## Shortcuts

- **BR-A9 guesses an empty unloading station's cargo in its own way** (`WorldFlow.CargoOfEmptyStations`, from its belts), without the vehicles' stops. The deep version lets the flow ask `StationCargo` for truck stations. Not done now: it changes the analysis, which is the owner's to decide.

- **What an unconnected station holds isn't read**: its contents and fuel come from the buildable, which it doesn't have. A loading one then reads "no cargo seen in the save" even if it holds some. The deep version reads both in `VehiclePathsFromSave` for every station.

## Technical choices to overrule

- An unconnected station is drawn only: it stays out of the flow analysis and the snapshot's counts.
- A save imported before this has no class for its stations, so its unconnected ones show only after importing it again.
- The items are named without a rate: what arrives a minute isn't on the map's answer.
- The order of a vehicle's stops counts: what it loaded before an unload isn't taken to the next one, though a full station leaves some on board.
- Nothing seen reads "no cargo seen in the save". Fluid on its way in a pipe isn't read, so a fluid station names only what it holds.
- The fuel mark still shows only on a station with a known rate, as the owner decided.

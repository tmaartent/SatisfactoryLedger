# The drones and their ports from the save (#475)

The reader knew a drone port only when a belt was linked to it, and of its drone only the route. The Drones tab needs every port and every drone.

## What was built

- **`DronesFromSave`** (World.SaveFile) reads both into `SavedDrones`:
  - each **port**: name, place, yaw, power line, the fuel in its slot, the belt on its fuel input and the one on its cargo input, what it has to send, and its route (the port it's paired with, the distance, the latest trip's duration);
  - each **drone**: its home port, its fuel, the energy left per fuel, and the port where it's queueing with the seconds it has queued.
- **Snapshot version 22** keeps them as `drones` (records in `World.Contracts/Drones`, written by `SavedDroneLayout`). A world without drones writes the part with two empty lists; a snapshot from before version 22 has no part. A saved world has to be imported again to get it.
- **What drones burn** (BR-A16) now takes the routes from that part, and from the buildable only for older snapshots (`SnapshotDocument.RoutesFlown`). `SavedBuildable.Drone` is gone.
- **The map** draws a drone port without belts as a building, among the consumers (`WorldMap`).
- The snapshot's Catalog copy also has the energy of the fuels that drones hold or have energy from, and of those in ports without belts.

**How the fuel belt input was established:** in the test world, *Arlanda* has rocket fuel on the belt at `Input0` and reinforced plates on the belt at `Input1`. In the owner's big world every belt at an `Input0` brings only rocket fuel. So `Input0` is the fuel input and `Input1` the cargo input; the test on `Development.sav` in `SavedDronesTests` keeps that.

**Checked on the owner's big world** (`Clean Stop.sav`): 28 ports, 16 drones at 16 home ports, and 17 pairings, one of them without a drone. One drone is queueing, for 594.96 s, and one has no fuel but energy left. Every port there has belts and a power line, so those cases are tested on hand-built saves only.

## .NET points worth noticing

- `drone.ExtraData as DroneStationData` gives `null` when the type doesn't fit, where Java needs `instanceof DroneStationData data ? data : null`. With `?.` and `?? []` behind it, a drone without actions is an empty list.
- A new optional parameter at the end of a positional record (`Drones = null`) is how an older document reads as one without the part: `System.Text.Json` fills a missing constructor parameter with its default. Jackson does the same with `null` for a record component.
- `Snapshots.DronePortDocument` (the Catalog copy) and `Contracts.Drones.DronePortDocument` share a name. The file's own namespace wins over a `using`, without a warning (primer, *A type in the current namespace beats a `using` import*).

## Design

- **`DronesFromSave`** owns how the save tells of drones; its interface is `Of(byPath)`. It hides the game's class and property names, the info object between a port and its pair, and the drone's actions. Deleting it would put all of that back into `SaveFileReader`.
- **`SavedDroneLayout`** owns the way into the snapshot, as `SavedVehiclePathLayout` does for vehicles.
- `SavedProperties` got the small readers that `SaveFileReader` and `VehiclePathsFromSave` each kept for themselves (a `refactor` commit before this one).

## Shortcuts

- **`WorldMap` finds the unconnected truck stations and the drone ports without belts with two like methods.** The deep version is one list of the buildings that stand outside the flow, asked of the snapshot. Not done now, since #474 changes the truck stations at the same time.
- **`SnapshotDocument` still works out the drones' burns itself** (`DroneFuelBurns`, `RoutesFlown`). The deep version is a drones module that takes the part and answers with the burns. The ticket that brings the drones result is the place for it.

## Technical choices to overrule

- **Queueing** is an active docking request in any state but coming down to dock. The place in the queue isn't used: a drone that is coming down can still have one.
- **The port at home has to have belts for its drone to count in the burns**, as before. BR-A16 read strictly would also count a drone from a home port without belts at the port it's paired with; the big world has none.
- A port's route counts once, also when two drones call it home. A pairing without a drone burns nothing.
- The energy left leaves out the fuels at zero, which the save lists for every fuel. A drone without a home port is skipped.
- A drone port without belts stays out of the flow analysis and the snapshot's counts, like an unconnected truck station.
- **No page test:** no code of the page changed, no recorded world has a drone port without belts, and the page already draws any consumer. `DronesInTheSnapshotTests` checks the map's answer.

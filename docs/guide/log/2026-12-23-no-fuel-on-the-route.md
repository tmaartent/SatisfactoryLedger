# 2026-12-23 · No fuel on the route

Ticket #421 of spec #403, rule BR-A30. The Vehicles tab now says which vehicles drive until their tank is empty, because none of their stops can refuel them.

## What was built

- **The kind** *no fuel on the route*, in `World.Domain/VehiclePaths/VehicleRisks.cs`: one risk per vehicle, with its fuel and its stops. A factory cart never has it.
- **The save reader** reads the fuel slot of every truck station, and which belt is on its fuel input. The snapshot goes to version 19.
- **The analysis service is told which stops can refuel**: `CanRefuel` on each truck station of the vehicle path document. The stored `vehicles` result goes to version 5.
- **An older snapshot** doesn't know the slot of a truck station without a belt or pipe. A vehicle that stops there is *not checked*, unless another of its stops can refuel it, and the tab says how many were skipped.
- **The tests:** the cases are built in the test, and the page test walks through f1's risk on the recorded Truck Test World.
- **The route outline on the map** (asked 2026-12-23, `vehicle-path-layer.ts`): all outlines are drawn before the paths, because the round end of one path's outline covered the end of the path before it. A chosen risk of one vehicle has a solid outline; only a risk of several vehicles is dashed, in their colours.

**Four vehicles of the Truck Test World have the risk:** E1's wrong truck, f1, B3's passing truck and B7's fluid truck. None of their truck stations has fuel in its slot or a belt on its fuel input. BR-A30 said the kind has no item there; it now names these four. The working routes (IO, E1, R1, R2) don't have it.

## Points worth noticing

- **`bool?` has three values**: yes, no and not known. It is `Nullable<bool>`, a value type, where Java's `Boolean` would be an object that can be null. `CanRefuel == false` is false for *not known*, so the compiler doesn't let `!CanRefuel` hide the third case.
- **`with` on a record** copies it with one member changed. `paths with { Stations = … }` adds what the analysis needs and leaves the stored snapshot alone. A Java record needs a hand-written copy for this.
- **An extension block, `extension(VehiclePathsDocument)`**, puts `From(snapshot)` on a type of another project, as a static method. The contract stays free of the snapshot. Java would need a separate factory class.

## Design

- `StationFuel` owns the question whether a stop can refuel: its callers don't know about slots and belts.
- `WorldGraph.LinesInto(id, pastSorters)` is the one walk back over the belts, moved out of `StationCargo`. The cargo stops at a sorting splitter, because what is behind it may go elsewhere; the fuel walks past it, and also counts what a container on the line holds.
- `VehicleRisks.Find(layout)` keeps its interface.

## Shortcuts

- **Whatever is on the fuel input's line counts as fuel.** The Catalog has no list of what a vehicle burns, so a wrong item there hides the risk. The same goes for a sorting splitter on the line: its rules aren't read. The deep version is that list in the Catalog.

## Technical choices to overrule

- **A line without any item on its belts or in its containers brings no fuel**, also when it was only empty for that moment. A miner or machine at its start isn't looked at.
- **f1 has the risk although it refuelled before:** its station's record says so, but nothing is left there and nothing is connected.
- **The risk sits at the vehicle's first stop**, since the whole route lacks fuel and the map needs one place.
- **A vehicle without stops is left to *not enough stations*.**
- **A stop without a truck station can't refuel.**
- **An older snapshot in which the station has an empty slot and no connection** counts as known: it can't refuel.
- **The snapshot's version goes up** (the owner, 2026-12-22), so every older snapshot shows as outdated until its save is imported again.
- **The page test sets the *not checked* reason in the answer**, since a fresh import always knows the slot.

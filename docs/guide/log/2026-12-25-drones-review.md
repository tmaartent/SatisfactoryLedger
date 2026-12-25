# The review findings of the drones (#473, PR #484)

## What was built

**Fixed**, each with a failing test first:

- **A queueing drone without a pairing** (`drone-listing.ts`, `drones-tab.html`): its row is its home port's, and that row now says it was queueing (BR-A31).
- **A drone whose home port the save doesn't hold** (`DronesFromSave.cs`): it's left out, as a drone without a home port was already. One such drone used to fail the drones of the whole snapshot. A drone that asks to dock at a port the save doesn't hold isn't queueing.
- **The *nothing to carry* text** (`DroneRiskKinds.cs`): it names a container on the line, which BR-A31 counts. The stored drones go to version 5, so they are worked out again.

**Refactored**, no expectation changed:

- `Stations.HasCargoToSend` answers for a drone port; `SnapshotToDronesDocument` copies it.
- `DroneWithoutASpeed` is now `DroneSpeedNotKnown`, and the glossary has *drone layout*.
- A row of the Drones tab says its `kind`: `'flight'` or `'portWithoutAFlight'`.
- `SaveFileReader` finds what a pump pumps into with `SavedProperties.JoinedTo`.

## .NET points

- **A closed record hierarchy isn't a sealed interface.** `Station` has a private constructor, so only its nested records extend it, like Java's `sealed … permits`. The C# compiler doesn't use that: a `switch` over both kinds still warns that it isn't exhaustive. So `Stations.BeltsBring` names both kinds, and its `_` throws, where it used to treat any other kind as a truck station.

## Design

`Stations` owns what reaches a station. Its interface grows by `HasCargoToSend`, and a `Station.DronePort` now carries its fuel and what it holds to send. Without `HasCargoToSend`, the rule "in its inventory or brought by its belts" goes back into the adapter. The reader decides which drones a layout can hold; `DroneLayout` keeps its guard.

## Shortcuts

- **`dronesOnTheMap` repeats the shape of `vehiclesOnTheMap`**: carded as card 8 of `docs/architecture/reviews/2026-12-24.md`. The deep version is one module that owns showing, clicking and highlighting for both. Not now, because it changes the vehicles too.

## Technical choices to overrule

- The wording: *in its inventory, or on a belt or in a container on the line into its cargo input*.
- The name `DroneSpeedNotKnown`.
- Should several drones share an unpaired home port, its row names the first that was queueing.

## Tests

`TruckTestWorldRouteTests` and `TruckTestWorldVehicleRisksTests` failed once and passed on the next run. `VehiclePathLayout.RouteOf` keeps the routes it worked out in a plain `Dictionary`, and the trace shows two test classes writing to it at once. It has nothing to do with this step and isn't fixed here.

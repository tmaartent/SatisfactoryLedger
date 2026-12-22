# The code review's findings on the vehicles

The review of PR #413 (spec #402), branch `fix/402-review`.

## What was built

- **A dry truck station gets a finding** (BR-A28, the owner 2026-12-22). A station with a known rate and an empty fuel slot burns the fuel of the vehicles refuelling there, when each one's is known and it is the same one. `Refuelling.OfTruckStations` now answers a `TruckStationRefuelling` per station: its burn, the only fuel known there, and the fuel it burns with an empty slot. `SnapshotDocument.TruckStationOf` puts that fuel where the slot's would be, so the flow, the findings and the traces treat the station as a fuelled one.
- **A station that burns a known 0 comes after every other known one** (`SnapshotAnalysis.Refuelled`), before those where no one refuels. It came first, as 0/0. Drone ports share the order.
- **A round trip counts the whole lap** (`VehiclePathLayout.RoundTripSecondsOf`). On stops A, B, A, C the time between docks at A is only part of a lap. It now comes from the stop visited least often, times its visits a lap.
- **A path without verdicts says so** (`vehicle-path-info.ts`): "The game has neither judged nor measured this path", instead of an empty table.
- **Tidied:** `VehicleLeg` lost `From` and `To`, which nobody read; `Joined.Add` registers a node that joins nothing; `SavedRailLayout.CurvePointOf` takes a curve in metres too; `fromMetres` lives in `map-model.ts`, and the pipe risks use it as well; `marks-on-the-map.ts` holds what signals and way marks share. The glossary's *Vehicle* no longer says its fuel isn't read, and the log of #404 has its *Design*.

## .NET for a Java/Spring reader

- **`NaN` sorts first in .NET** and last in Java (`Double.compare`); see *NaN sorts first* in the primer.
- **`buildable with { Burns = [fuel.Id] }`** copies a record with one property changed: Lombok's `toBuilder()`, built into the language. The stored document stays as it was.
- **`OrderBy` is stable**, like Java's `Stream.sorted` on an ordered stream: stops visited equally often keep the order of the route.
- **Two methods named `CurvePointOf`** passed as a method group (`Select(SavedRailLayout.CurvePointOf)`): the compiler picks the overload by the element type, as Java does for `this::curvePointOf`.

## Design

- **Refuelling** owns what a station burns, and now also which fuel. Its interface lost `OnlyFuelAt`; the callers no longer combine a burn, a rate and a fuel themselves. Deleting `TruckStationRefuelling` would put the "is every vehicle's fuel known" rule back into both the snapshot and the map.
- **The vehicle path layout** keeps its interface; `RoundTripSecondsOf` hides the visits per lap.
- **`marks-on-the-map.ts`** is new, beside `route-on-the-map.ts`: `turnedMark` and `showFromZoom`. Deleting it would put the turning, the anchor and the zoom check back into two layers.

## Shortcuts

None.

## Technical choices to overrule

- **The analysis version stays 16.** Only snapshots that carry the stations' records can change, and those are of snapshot version 18, which `main` doesn't have yet; ADR-0022 and ADR-0038 did the same. An analysis stored from this branch keeps the old answer until it is worked out again.
- **The vehicle paths result stays version 1.** The Truck Test World's stored result is unchanged, and `main` has no such result.
- **The map and the findings differ on one case.** With one known fuel and a refuelling vehicle whose fuel isn't known, the map names the known fuel; the flow and the findings leave an empty slot open. `OnlyKnownFuel` and `FuelWithAnEmptySlot` name the two.
- **Two `CurvePointOf` overloads stay.** The rails' curves come from the reader in the save's centimetres, the vehicle paths' in metres.

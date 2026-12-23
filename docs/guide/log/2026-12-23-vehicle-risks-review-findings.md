# 2026-12-23 · The review's findings on the vehicle risks

The code review of spec #403 found two stories not fully met and some shallow places. The owner also decided what an unreliable *could bring* figure means.

## What was built

**The page**

- **It asks again until the fuel stops are known** (story 17). `/vehicles` has a new field, `flowAnalysisPending`; while it is true, `web/src/app/world/vehicles/fleet.ts` asks again every 2 seconds. The chosen vehicle, its picked risk and the map stay as they are.
- **See in 3D opens the risk you chose** (story 31), also when a vehicle has two risks of one kind at the same place. The link then has `nth`, which one of them it is (`risks/risk-pick.ts`). Older links open the first, as before.
- **A shown risk has one list of what it concerns** (`risks/risk-details.ts`, `concerned`), with its title, instead of separate `trains` and `vehicles`.

**The figure that can be too low** (BR-A30, ADR-0037, the owner 2026-12-23)

- The solver keeps with what a station's belts could bring why that is unreliable, if it is (`Flow/Objects/CouldBring.cs`): belts of unknown speed, mixed items on a plain splitter, or a flow that didn't settle. The stored analysis is version 18, so stored analyses are worked out again.
- Such a figure below the need makes the station *not checked*, with the reason. When it covers the need anyway, nothing is said.
- The working routes of the Truck Test World stay checked, with a reliable figure and no risk.

**The code behind it**

- `WithTheFlow(result, analysis, error)` alone decides between pending, failed and ready. The endpoint had part of that choice.
- `FuelNeed` is two cases, `Known` and `NotKnown`. `FuelStopResult` holds the stored need instead of repeating it.
- `Solver.Forward(Offering)` is told how to offer, where a field was switched on and off around it.
- `GLOSSARY.md` has *fuel stop*, *fuel need*, *fuel share*, *fuel belt* and *could bring*.

## Points worth noticing

- **`abstract record FuelNeed` with nested `Known` and `NotKnown`** is C#'s stand-in for a Java sealed interface with two records. The compiler doesn't check that a `switch` covers both, as Java does. `needs.OfType<FuelNeed.Known>()` filters and casts in one step.
- **`stop.Belts?.PerMinute.GetValueOrDefault(fuel) ?? 0`**: `?.` skips the whole rest of the chain when `Belts` is null, not just the next call.
- **`Rules: not { Count: > 0 }`** matches both a missing and an empty list. In Java: `rules == null || rules.isEmpty()`.

## Design

- **The solver owns whether its figure can be trusted.** Without that, `VehiclePathResults` would have to walk the network again. Its interface grows by one nullable reason per station, and the nested dictionary that stood in four places now has a name, `CouldBring`.
- **`VehicleRiskKinds` owns the texts**: the reasons for an unknown need and for an unreliable figure share one way of naming the stations.
- **`RiskPick` owns which risk a link means.** Deletion test: the counting comes back in the tab, the map and the 3D view.

## Judged and left as it is

- **`WithTheFlow` reads the need back from its text.** The stored contracts hold exact numbers as text and don't know the `Rate` type; `PipeResults` reads them the same way.
- **`FuelShareResponse` next to `FuelShareResult`.** The API answers rounded numbers, the stored result holds exact ones.
- **`fuelBurn` and `fuelBelt` as two arguments.** Each occurs without the other: a drone port has a burn and no belt, and a belt is known where the burn isn't.
- **Two switches over the node types in `Solver`.** One is the pass back and one the pass forward, and they do different things per node. Joining them would mix the passes.
- **`RiskIndexes` filled in after the risks are ranked.** An index exists only then. The stored count beside it is gone, since it is the length of the list.

## Shortcuts

- **The page asks the whole of `/vehicles` again** each time, not only the fuel stops. The deep version is a stream or an answer with only what changed. Fine for now: the flow analysis takes seconds and the answer is small.
- **An unreliable figure is not made better.** The deep version offers a plain splitter's fuel per item, and gives a belt of unknown speed a speed from the Catalog. It changes what the flow analysis works out for every line.

## Technical choices to overrule

- **2 seconds between two asks**, as for the other results the page waits for.
- **A later ask that fails** shows the failure, as a failed first ask does.
- **When more than one reason holds**, the first of these is named: not settled, belts of unknown speed, mixed items.
- **"Only over belts of unknown speed" is read per source**: one container that has such a way makes the figure unreliable, even when another source comes over a known belt. A miner doesn't, since its rate is known.
- **A plain splitter counts as mixed** only when the fuel is one of the items it is offered.
- **`VehiclePathsResult` stays at version 7**: it went up on this branch, and no database has seen it.

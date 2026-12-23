# 2026-12-23 · Vehicles that wait on each other

Ticket #420 of spec #403, rule BR-A30. The Vehicles tab now says which vehicles can lock each other at their stops, and which station holds up the traffic behind it.

## What was built

- **The rule changed first** (the owner, 2026-12-23). The spec looked for a cycle of *intersection groups*, but all of B1 is one group, so that rule would have missed the only real lock. A vehicle now holds an intersection only while it stands at a stop inside one. BR-A30 and the glossary say so.
- **Two kinds**, in `World.Domain/VehiclePaths/`:
  - *wait cycle at intersections*, in `VehicleWaitCycles.cs`: vehicles at stops, each needing the intersection the next one stands in.
  - *station on a through path*, in `VehicleRisks.cs`: who docks there and who is held up behind them.
- **One search for trains and vehicles:** `World.Domain/Risks/WaitCycleSearch.cs`, taken out of the rails' `WaitCycles.cs`.
- **The save reader** counts each vehicle path's blocks (`mPathBlocks`).
- **What wasn't checked is said per kind:** a legacy path on a route, or a snapshot without the block counts. `/vehicles` gives the reason on the kind, and the tab shows it above the list.
- **Stored and answered:** the `vehicles` result is at version 4, with the places held, who waits at each, who docks and who is held up.
- **Clearer tab icons** (the owner): a road for Path design and a rail track for Rail design. The icon font has no track, so `web/src/app/sidebar/tab-icon.ts` draws it as an SVG; every other name is still a font icon.
- **The page tests** walk through both kinds on the recorded Truck Test World.

The Truck Test World has one of each: B1's two trucks, and B3's station. B2 and the working routes give neither.

## Points worth noticing

- **A generic class over two types:** `WaitCycleSearch<TPlace, TWaiter>` searches rail blocks with trains and path blocks with vehicles, as a Java generic would. `where TPlace : notnull` is needed because both types become dictionary keys. `PathBlock` is a record, so it works as a key by its values.
- **`HashSet<T>.CreateSetComparer()`** compares sets by their contents. A Java `HashSet` does that in its own `equals`; a .NET one compares by reference.
- **An optional record parameter, `int? BlockCount = null`**, is how older stored JSON still reads: a missing member becomes `null`, and the rule reports it as not checked.

## Design

- `VehicleRisks.Find(layout)` keeps its interface: callers got two more kinds without changing how they ask.
- `VehicleWaitCycles` hides what "holding" means. Without it, `VehicleRisks` would mix block arithmetic with the texts of the kinds.
- `VehiclePathLayout.OverlapsOf(block)` answers which blocks a block shares, for this rule and for the intersection groups.
- `WaitCycleSearch` passes the deletion test: without it, trains and vehicles would each have their own cycle search.

## Shortcuts

- **`RiskKindResponse` carries `notCheckedBecause` for every family**, but only the Vehicles tab shows it. The deep version is one place in `risks/` that shows it for any family.

The open shortcuts of `2026-12-23-vehicle-risks.md` stay as they are: the chosen risk outside `riskChoice`, its card in `map-page.html`, and the 3D view (#423).

## Technical choices to overrule

- **The snapshot's version stays at 18.** Raising it would call every older snapshot outdated for one optional number. Older snapshots say that wait cycles weren't checked until the save is imported again.
- **One snapshot path without its block count leaves the whole kind unchecked**, since a guess could miss or invent a lock.
- **A legacy path is named only when a vehicle drives it.** The other risks on that route are still found.
- **Two held stretches that overlap each other can't lock**, because the game lets only one vehicle in.
- **A wait cycle is placed at its first stop**, and a through path at its station.
- **A stop with several ways in is one stop:** the vehicles of all of them are named together, so the lock is counted once.
- **A vehicle with an unpredictable leg to a station doesn't count as docking there**, although it does dock whichever way it takes: BR-A30 keeps such a leg out of the other risks.
- **A vehicle that passes its own station isn't held up by itself.**
- **The recorded e2e answers are new for all four test worlds**, since every risk kind now carries `notCheckedBecause`.

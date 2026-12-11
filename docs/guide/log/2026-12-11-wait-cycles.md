# Wait cycles on the Trains tab

The *wait cycle* train risk (BR-A27, ticket #291 of spec #273): trains whose routes can wait on each other for ever. It follows the path #288 set: a value in `TrainRiskKind`, a row in `TrainRiskKinds.Of`, and one finder that `TrainRisks.Find` joins in.

## What was built

- **`WaitCycles.Of(layout, routed)`** (World.Domain, `Rails/`). Each train's route becomes a list of **places to stop**: the blocks a train can stop in, plus the block of one of its own stops (a train station counts as a place to stop even in a path block), consecutive repeats merged, the last leading back to the first. Each pair of neighbours is a **step** the train may wait at. The steps of all trains make one graph of blocks.
- **A cycle per step**: for each step A → B, the shortest way back from B to A (breadth-first) closes a cycle. It is reported when the trains making at least one of its steps are at least as many as its blocks, once per set of tracks.
- That one rule covers the three cases of the ticket: two trains meeting head-on (blocks W → E and E → W, two trains), a ring filled (3 blocks, 3 trains; 2 trains don't hit), and three trains each making one step of a triangle of junctions while their own loops lead away.
- **Each risk** names all its trains (so `report.Of(train)` shows it on each), sits on its blocks (`TrainRiskSite.Blocks`, new) at the first track by id, lists every track of its blocks, carries the numbers `blocks` and `trains`, and its place is that track's start. It has no leg.
- **The kinds table**: "Wait cycle", order *can lock*, source Satisfactory Wiki, Train Signals: Advanced description (as the ring of blocks).
- **The Trains tab**: a wait cycle reads "Wait cycle · 3 blocks at x, y · trains: Fluid Express, Long Haul" (any risk of more than one train names them), and the window of blocks marks the parts in a wait cycle of the chosen train (red underline, number in red). Each `RoutePart` now carries its tracks so the tab can tell. The leg text moved into a `<span>` so a risk without a leg isn't glued to its title ("Wait cycle· …").
- **Recorded answers**: the two rails answers' `trainRiskKinds` were written anew from the same documents by a throwaway xUnit test (deleted), as in step log `2026-12-11-train-errors`: only the wait cycle row was added. The page test adds a wait cycle shared by Fluid Express and Long Haul to its own trains.
- **The rails endpoint tests** now expect each kind with its order, and as many not-checked kinds as `TrainRiskKind` has values, so the next kinds don't change the count.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/WaitCycles.cs`, `TrainRiskKind.cs`, `TrainRiskKinds.cs`, `TrainRiskSite.cs`, `TrainRisks.cs`; `api/openapi.json`; `web/src/app/world/rails/trains-tab.*`, `route-window.ts`; `web/e2e/rails.spec.ts`, `web/e2e/fixtures/api.json`. Tests: `World.Domain.Tests/Rails/WaitCycleTests.cs`, `World.Tests/RailsTests.cs`, `trains-tab.spec.ts`, `route-window.spec.ts`.

## .NET points worth noticing

- **`Dictionary.GetValueOrDefault(key, [])`**: a missing key gives the fallback, here an empty collection expression; Java's `Map.getOrDefault(key, List.of())`.
- **`cameFrom.TryAdd(after, block)` inside a `Where`**: `TryAdd` adds only when the key is new and says whether it did, so the filter both marks a block seen and keeps it once (Java's `Set.add` returning a boolean, used the same way). A side effect in a LINQ filter only works because the query is enumerated once, right there in the `foreach`.
- **Positional records compare by value, but a list member by reference**: `Block(IReadOnlyList<Track> Tracks, bool IsPathBlock)` is equal to another `Block` only when it holds the very same list, which the layout builds once per block, so blocks work as dictionary keys. Java records behave the same (`List.equals` would compare contents, but the layout never builds two lists for one block).

## Design

- **Owner:** World.Domain's rail layout, beside `TrainErrors`; `TrainRisks.Find` is unchanged in shape. `StructuralDeadlocks` (the layout's *ring of blocks*) stays as it is: its steps skip all path blocks and it gives each step a train of its own; the wait cycle counts stations as places to stop and counts trains, as BR-A27 words it. Sharing the step code would couple two rules the owner keeps apart (BR-A27: "each saying its own thing").
- **Deletion test** on `WaitCycles`: without it the rule would sit in `TrainRisks.Find`, which stays a list of finders.

## Technical choices to overrule

- **Which cycles**: the shortest cycle through each step, not every cycle: a graph of a big network can hold very many. A longer cycle through the same step, with enough trains where the shortest has too few, is missed.
- **Counting trains**: trains making at least one step of the cycle, not every train whose route touches one of its blocks: a train that crosses a block of it without waiting into the next one doesn't fill it.
- **Two-way track split into three blocks** with two trains head-on gives two wait cycles (W ↔ M and M ↔ E), each true; not merged into one.
- **A station counts as a place to stop** by holding the block of one of the train's own stops, even a path block.
- **Where it sits**: the first track by id of its blocks, placed at that track's start.
- **Shown on the window of blocks** by marking its parts, not by moving the window onto it: the window still opens on the first risk along the route, which may be the wait cycle.
- **"trains: …" on any risk of more than one train**, not only on wait cycles.

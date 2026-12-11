# Routes keep to the signals; a wait cycle needs a train per block

On the owner's save, the Trains tab found 150 wait cycles (135 of two blocks), and the rails request took 30 s. Two causes, two fixes, measured on that save after each.

## What was built

- **Routes keep to the signals** (`RoutePrediction`, `RailLayout`): the route search ignored signals, so a predicted leg could run the wrong way down one line of a double track. The game's pathfinder can't pass a one-way signal from behind (research #263, the one-way rule). The search now leaves out every move that passes a signal from behind (`Signalling.PassedFromBehind`), in its search from the goal (`RemainingTo`), its walk (`BestFrom`/`Next`), and a two-headed train's start from its other end. When no way is open with the signals, it searches again ignoring them: that is the leg the game reports as *station unreachable with signals*, which `TrainErrors` still finds.
- With the right routes, the wait cycle search (every simple cycle of the blocks the trains wait at) didn't finish in 5 minutes: `dotnet-stack` showed every thread in `WaitCycles.WaysBack`.
- **A wait cycle needs a train of its own per block** (the owner's decision, BR-A27 and the glossary reworded): each block of the cycle needs a different train whose route waits there for the next block. `WaitCycles` keeps, per step (block → next block), the trains that make it. While the search extends a ring, it checks that every step so far can be given a train of its own (a bipartite matching, `EachHasATrainOfItsOwn`, by augmenting paths), and drops the ring as soon as it can't. A longer ring can never fix that, so the search stays small.
- **Measured on the save** (the 2026-12-10 import, 31 trains, 3,679 tracks): 150 wait cycles → 1 (4 blocks); the rails request 30 s → 4.2 s, 4.1 MB → 2.8 MB.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/RoutePrediction.cs`, `RailLayout.cs`, `WaitCycles.cs`; `docs/domain/business-rules.md` (BR-A27); `GLOSSARY.md` (*Wait cycle*). Tests: `RouteTests` (a leg avoids a signal from behind when a longer way is open; passes one only when no other way is), `WaitCycleTests` (a train that never leaves one block holds none of the others; a triangle is a wait cycle with three trains each going round).

## .NET points worth noticing

- **A local function that calls itself** (`Assign` inside `EachHasATrainOfItsOwn`): C# lets a method declare a named function inside its body that captures the method's locals (`holding`, `waiting`) and recurses. Java has no local functions; you'd write a private method and pass the state, or a lambda that can't call itself without a holder.
- **`Where(tried.Add)`**: a method group as the predicate. `HashSet.Add` returns whether it added, so the filter marks each train tried and skips one already tried, in one go (Java: `.filter(tried::add)`, the same trick).
- **A primary constructor gaining a parameter** (`RoutePrediction(…, fromBehind)`): its parameters are in scope in every member, like fields, with no assignment written out. Java records come closest, but a record's components are public and its fields final.

## Design

- **Owner:** World.Domain's rail layout. `RailLayout.RouteOf` keeps its signature; the signals go into `RoutePrediction` when the layout is built.
- **Deletion test** on `EachHasATrainOfItsOwn`: without it, the rule would be counted at the end only, and the search would explode again.

## Technical choices to overrule

- **The fallback ignores every signal**, not only the ones in the way, when no way is open with them: as the game's own diagnostics do.
- **The trains named on a wait cycle** are every train whose route waits in one of its blocks, not only one matching; "trains" counts them.
- **One test was removed**: *a longer cycle with enough trains is found where the shortest cycle through each of its steps has too few*. It was built on trains passing through a block counting, and the search no longer takes the shortest cycle through a step.
- **The rest of the page's wait** is in the design risk and rail design risk requests (15–16 s on the save). Both are on `main` already; left for their own issue.

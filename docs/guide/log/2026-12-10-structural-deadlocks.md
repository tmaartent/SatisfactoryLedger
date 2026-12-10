# Structural deadlocks

Two layout patterns where trains can lock whatever their timetables (BR-A26, ticket #285 of spec #272): *two-way track split into blocks* and *ring of blocks*. Both can lock or collide; each is reported once, as a stretch, with all its tracks highlighted.

## What was built

- **Two kinds** (`RailDesignRiskKind`, rows in `RailDesignRiskKinds`, order *can lock or collide*), both at site `RailRiskSite.Stretch`, placed at their first signal by id:
  - *Two-way track split into blocks*: a run of track between switches that is two-way and holds more than one block a train can stop in (not a path block). Numbers: `blocks` and `length` (the run's tracks summed). Highlights the run's tracks. Source: Satisfactory Wiki, Train Signals: Bi-directional railways.
  - *Ring of blocks*: signals that lead one to the next and back to the first, the blocks they let trains into counted when they aren't path blocks, reported when the ring holds at least two such blocks and its rail network has at least as many trains. Numbers: `blocks` and `trains`; `Trains` names the network's trains. Highlights every track of every block on the ring, path blocks included. Source: Satisfactory Wiki, Train Signals: Deadlocks.
- **Web**: a colour per kind in `railDesignColours`. Nothing else: the answer's shape didn't change, only two enum values in `api/openapi.json`.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/StructuralDeadlocks.cs` (new), `SignalPatterns.cs` (the runs and their signal points shared, a refactor), `RailDesignRiskKind.cs`, `RailDesignRiskKinds.cs`, `RailDesignRisks.cs` (one `.Concat`); `api/openapi.json`; `web/src/app/world/rails/rail-design-tab.ts`. Tests: `World.Domain.Tests/Rails/StructuralDeadlockTests.cs` (A14 and A15 of #270, path blocks not counted, a one-way ring with fewer trains, two-way track no ring), `RailDesignRiskKindsTests.cs`; `SignalPatternTests.cs` and `SignalErrorTests.cs` narrowed to their own kinds (their two-way layouts are now, rightly, also split into blocks); `web/e2e/rail-design.spec.ts`, `web/e2e/fixtures/api.json`.

## How

- **Two-way track means what #283 means.** `SignalPatterns.RunsBetweenSwitches` cuts the tracks into runs at switches; `SignalPatterns.PointsOnRuns` (pulled out of #283's *two-way track signalled one way*, behaviour unchanged) groups the signals on a run by the joint they stand at and marks a point *both ways* when it carries signals facing opposite ways. A run is two-way when one of its points is both ways. The glossary's other half, "or there are none", is left out on purpose: a run with no signal on it lies in one block, so it can never hold two.
- **Blocks on a run** are the distinct blocks of its tracks, path blocks left out. A block reaching past a switch counts on the run it touches.
- **The ring is a search over signals, not blocks.** For each signal on a track, `NextSignals` walks forward from the ends it observes, as a train would (into a track at one end, out at the other, on into each joined end) until it passes a signal; it doesn't pass a one-way signal from behind, as `StationRisks` doesn't. So a train never turns round, and a two-way stretch, whose blocks lead into each other both ways, is no ring. `ShortestRingThrough` then runs a 0-1 breadth-first search from each signal into a stoppable block back to itself, a step costing 1 when it enters a stoppable block and 0 for a path block: the ring found is the one with fewest stoppable blocks. Rings found from several signals are reported once (by their set of signals).
- **The trains of a rail network** are those whose timetable stops at a train station of it (`TimetableOf`): the save places a train's vehicles nowhere this model reads.

## Recorded answers

As #281 to #284 did: a throwaway xUnit test (deleted) serialised `SnapshotRailDesignRisks.For` on `TestWorldSnapshot.Document` and `PipeTestWorld.Document`; the two rail design risks answers in `web/e2e/fixtures/api.json` were replaced and Prettier-formatted. Their risks are unchanged; the kinds gained the two (count 0).

The journey `e2e/rail-design.spec.ts` (now `withAPathSignalBeforeADeadEndStationOnARing`) adds a ring of blocks over the test world's four tracks with two trains to the routed answer, asserts the fourteen chips in order, folds *Ring of blocks* open, asserts its place, its numbers and its trains, and that picking it highlights all four tracks. No new screenshot: `rail-design-tab` keeps its name and shows the two new chips; the folded list and the highlight are assertions.

## .NET points worth noticing

- **No deque in .NET** (primer, .NET basics): `Queue<T>` and `Stack<T>` exist, Java's `ArrayDeque` doesn't, so the 0-1 search uses `LinkedList<T>` with `AddFirst`/`AddLast`/`RemoveFirst`.
- **A local function sharing the method's variables** (`Reach` in `ShortestRingThrough`): it captures `distance`, `cameFrom` and `frontier`, so it can't be `static`. Java would need a lambda over effectively-final collections, or a small inner class.
- **`MinBy` with a comparer**: `MinBy(signal => signal.Id.Id, StringComparer.Ordinal)` picks the signal with the smallest id in ordinal order, the one the risk sits at; Java: `min(comparing(s -> s.id().id()))`.

## Design

- **Owner:** World.Domain's rail layout. `RailDesignRisks.Find(RailLayout)` keeps its interface; `StructuralDeadlocks` is internal behind it, as `SignalErrors`, `SignalPatterns` and `StationRisks` are.
- **Interfaces that change:** none public. Inside the assembly, `SignalPatterns.RunsBetweenSwitches` goes from private to internal and `SignalPatterns.PointsOnRuns` (with its `SignalPoint` record) is new, so the two tickets share one definition of a run and of two-way track instead of a second copy.
- **Deletion test:** `StructuralDeadlocks` earns its place: deleting it puts two rules and a signal-to-signal search into `RailDesignRisks`. Its walk is a third forward walk next to `SignalErrors.LoopsIntoItself` (within a block) and `StationRisks.Walk` (stations reachable): it stops at the first signal and remembers which, which neither of the others does. The three share their step rule (out the other end, on into each joined end, never past a one-way signal from behind); if a fourth walk appears, that step belongs on `RailLayout`.

## Technical choices to overrule

- **Two-way track:** a run between switches with a point signalled both ways (#283's pairs of opposite signals). The save's two-way signal flag (`IsTwoWay`) doesn't make a run two-way by itself; it only lets a train pass that signal from behind in the ring's walk.
- **A ring needs at least two stoppable blocks.** A ring of one block is a block whose exit leads back into itself; with one train nothing waits on another, and the loop-without-a-signal case is already *signal loops into itself*.
- **Which rings:** for each signal into a stoppable block, the ring through it with fewest stoppable blocks; not every ring in the network (that number grows fast with every siding). A network can therefore show several overlapping rings.
- **The trains of a network** are those with a stop there; a train with no timetable counts nowhere.
- **The ring's tracks** are its blocks' whole tracks, path blocks included, not only the tracks a train drives over on it.
- **The source "Satisfactory Wiki, Train Signals: Deadlocks"** names a section I couldn't check from here; it may need the page's real section name.
- **Colours:** `#f4511e` (two-way track split into blocks), `#00acc1` (ring of blocks).

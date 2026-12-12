# 2026-12-12 · Rails: one *doesn't fit* risk per signal

The owner, 2026-12-12, on PR #302: many trains had the same risk at the same signals. On "Desert Start Cleaned", *train doesn't fit after a path signal* came 159 times at 46 signals, eleven trains at the worst one (1669, -1133, 54 m of room). The fault is the signal's room, not the train, so the owner chose one risk per signal (option 1 of three: the others were moving it to the Rail design tab, or only collapsing the list).

## What was built

- **`TrainStanding.RisksOf(kind, tooLong)`** takes every (train, standing) where the train doesn't fit and groups them by signal and room. Each group is one `TrainRisk`:
  - its trains, each once, longest first;
  - the longest train's length and the room;
  - the leg (`From`, `To`) only when every standing in it is on the same leg, otherwise none, as a wait cycle has none.
- **`PathSignalRoom.Risks` and `PassingLaneRoom.Risks`** hand it their too-long standings instead of building a risk per standing. `TrainStanding.RiskOf` is gone.
- **The web needed no change.** The Trains tab already lists a risk of several trains with "· trains: A, B" and leaves the leg out when there is none, and it shows a risk on each of its trains. Picking it draws its first train's standing, now the longest.
- **Tests:** `DoesNotFitAfterPathSignalTests` (two trains at one signal are one risk, the 80 m train first, with its length; trains on different legs name no leg) and `DoesNotFitInPassingLaneTests` (the same for a passing lane).

## .NET points worth noticing

- **`GroupBy` on a tuple key**, `(held.Standing.Signal.Id, held.Standing.RoomMetres)`: a C# value tuple has value equality built in, so two standings at the same signal with the same room land in one group. Java's `Collectors.groupingBy` needs a key with `equals`/`hashCode`, a `record` or `List.of(...)`; C#'s tuple is that record without declaring it.
- **`OrderByDescending` is stable**: trains of equal length keep the order they came in (the layout's order). Java's `Stream.sorted` is stable for ordered streams too.
- **Named tuple elements in a parameter type**, `IEnumerable<(Train Train, TrainStanding Standing)>`: the callers build `(routed.Train, standing)` and the names come from the parameter, so `held.Train` reads well inside.

## Technical choices to overrule

- **Grouped by signal and room**, not by signal alone: a train that docks inside the block after the signal has less room than one that passes, so it gets a risk of its own there.
- **The number stays "train length"**, the longest train's, rather than a new name like "longest train".
- **The drawn train is the longest**, even when the train chosen on the Trains tab is a shorter one in the same risk.

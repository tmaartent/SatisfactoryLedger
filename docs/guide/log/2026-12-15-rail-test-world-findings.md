# 2026-12-15 · Rails: the Rail Test World's findings

The owner built every item of the Rail Test World (#270) in 1.2 and compared each with our model (findings: #270, comment 7735568889). The decisions of 2026-12-15, through `/grill-with-docs`, are in BR-A26 and BR-A27. This step fixes what the game showed we had wrong.

## What was built

- **A terminus has no exit signal** (A2). `SignalErrors.IsTerminus` is gone: a block whose only way out is a buffer stop is *no exit signal*, as the game shows. The signal tests' layouts that ended in a one-way signal into a buffer-stopped stub now close into a ring (`Looped`), as a working layout in the game does.
- **A signal with its own block on both sides loops into itself** (A14). `SignalErrors.Of` flags an entry signal that also guards a track of the block it leads into: one signal on a turning loop's circle. The test that said a turning loop with one signal is fine now says the opposite.
- **Only a wagon past the platforms counts** (T4 and the one-locomotive test trains). `Train.WagonsFitIn` measures the train from its front to the end of its last wagon; `StopRisks` uses it for *longer than its platforms*. Locomotives sticking out don't count.
- **Two equal ways make a leg unpredictable** (T7). `RoutePrediction.BestFrom` notes a second way within 1 m over as many tracks as the best one, and returns the leg as *equal routes*. A second way over the **same** set of tracks (a turning loop driven either way round) is no tie. The "leftmost switch" tie-break is gone from BR-A27.
- **A train that can't drive itself has no route** (T6). `RailLayout.RouteOf` predicts no legs for a train with *invalid locomotive placement*, so it holds no block and takes no part in another train's risk.
- **A tail at a switch holds up the other branch** (T1, G1). `JunctionTraffic.TailIsInTheWay` also counts a train whose route uses a branch of a switch the tail covers (within 1 m of the track's end), except the branches the tail's own train uses.
- **Tests:** `SignalErrorTests`, `SignalPatternTests`, `StationLengthTests`, `RouteTests` and `DoesNotFitAfterPathSignalTests`. Each new test was red first; the turning-loop test was checked red without the same-tracks rule.
- **On the saves** (this branch's AppHost):
  - Train Test World: the two A2 stubs are *no exit signal*; *longer than its platforms* went from 28 to 12, all of them trains with wagons; T1 wrong is *doesn't fit after a path signal*; T7 is *equal routes*; the T6 train has no legs.
  - Clean Stop: the same 2 *doesn't fit* and 1 wait cycle as before; one leg, Time Crystals → Time Crystals West, is now *equal routes*. The owner finds two equal ways there plausible but can't measure them in the game, so it stays.

## .NET points worth noticing

- **`List<T>.FindLastIndex(predicate)`** gives −1 when nothing matches, so `(FindLastIndex(...) + 1) * 16` is 0 m for a train with no wagons. It's on `List<T>`, not on `IEnumerable<T>`, hence `FrontFirst.ToList()`. Java's `List` has no predicate version; you'd loop with a `ListIterator` from the end.
- **`HashSet<T>.SetEquals`** compares two sets by their elements whatever their order, which is how two ways round a loop are found to hold the same tracks. Java's `Set.equals` does the same, but needs both sides to be `Set`s; `SetEquals` takes any `IEnumerable<T>`.
- **A collection expression spreading two sequences into a `HashSet`**: `HashSet<BuildableId> atPoint = [.. a, .. b];` builds the set straight from both, as `Stream.concat(a, b).collect(toSet())` would.

## Design

- Each fix stays in the module that owns the concept: signal errors in `SignalErrors`, routes in `RoutePrediction`/`RailLayout`, the tail in `JunctionTraffic`, platforms in `Train`/`StopRisks`. No interface changes outside the `Rails` folder.
- **Deletion test:** `Train.WagonsFitIn` earns its place: without it `StopRisks` would repeat the vehicle walk. `JunctionTraffic.BranchesAtSwitchesUnder` is private and used once; inlining it would bury the switch rule inside the tail check.
- `PathSignalRoom` and `PassingLaneRoom` still skip a train that can't drive itself, though its route is now empty. That guard is harmless and left as it is.

## Technical choices to overrule

- **"The tail covers a switch"** means a tail span reaching within 1 m of its track's end, the same margin as elsewhere for curves that measure a hair short.
- **A switch** is one of `RailLayout.Switches` (a track end joined to two or more others), as elsewhere; the first version worked it out again from the joins, and the review moved it home.
- **The other branches** at that switch leave out the tracks of the leg the tail's train is on, so a train that only docks on the approach isn't counted; a branch the train takes on another leg still counts (review).
- **A two-headed train** may dock driven from either end, so *longer than its platforms* counts its wagons from the end that leaves more of them out (review: `L> F F <L <L` fits from one end and not from the other).
- **The numbers** of *longer than its platforms* stay the whole train's length against the station's; with locomotives sticking out they overstate how far the wagons reach.
- **The test layouts' rings** replace buffer stops only where a one-way signal led into the stub; layouts without such a signal keep their buffer stops.

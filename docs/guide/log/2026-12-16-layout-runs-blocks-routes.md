# 2026-12-16 · The layout answers its runs, blocks and routes

Ticket #345, slice 2 of spec #343 (card 5 of the 2026-12-16 review, decided in #337). A refactor: no rail result changes and no result version raise.

## What was built

`RailLayout` now answers, in the domain's words, what the rules used to work out for themselves through the static `Signalling` class, int keys and raw lists:

- `SignalsOnTrack` beside `Signals`. *Signal on no track* stays the difference between the two (`SignalErrors`).
- `Runs` and `RunOf(track)`: a `RunOfTrack` holds its tracks and the signal points along it. It replaces `RunsBetweenSwitches`' `Dictionary<BuildableId, int>` and `PointsOnRuns`' `ILookup<int, SignalPoint>`. `SignalPoint` became public, as the run carries it.
- `EntriesOf(block)` and `HoldsAStation(block)`; `Block` stays a plain value record.
- `MayPass(leaving, entering)`: whether a train may go from one track end into the next without passing a one-way signal from behind. The route finder (`RoutePrediction`, now given a `Func<TrackEnd, TrackEnd, bool>` in place of a set), `StationRisks`, `TrainErrors`, `StructuralDeadlocks` and, through the route, the train risks use it.
- `RouteOf(train)` keeps its shape and remembers each train's route the first time it's asked. `TrainRisks`, `StructuralDeadlocks` and `RailResults` all share the one layout `RailResults.Compute` builds, so each train's route is found once. The route finder itself is a `Lazy<RoutePrediction>`: a world without trains never builds it.

`Signalling` is now an `internal sealed class` the layout builds once, at the end of its constructor, and owns. It works everything out up front: the signals on track, the signal points, the runs, each block's entries, the blocks holding a station and the pairs passed from behind. Each answer was worked out per rule before, up to five times per result.

Files: `World.Domain/Rails/RailLayout.cs`, `Signalling.cs`, new `RunOfTrack.cs`, `SignalPoint.cs`, `RoutePrediction.cs`, and the rules `SignalErrors.cs`, `SignalPatterns.cs`, `StationRisks.cs`, `StructuralDeadlocks.cs`, `TrainErrors.cs`, `PassingLaneRoom.cs`, `RouteSteps.cs`. Tests: new `World.Domain.Tests/Rails/RunOfTrackTests.cs` beside `BlockTests`, and `RouteTests.A_train_s_route_is_found_once_per_layout`.

Every existing rule test and the Rail Test World tests pass unchanged.

## .NET points worth noticing

- **Remembering a route per train** is a `Dictionary<Train, Route>` filled with `TryGetValue`, Java's `computeIfAbsent`. `Train` is a record, so as a key it hashes by its values; the layout's trains are distinct records, so that's the same as by identity here. In the primer.
- **`Lazy<T>` for the route finder**, as in `FactoryHandovers.Outputs`: the `Func<RoutePrediction>` runs on the first `RouteOf`. Like Guava's `Suppliers.memoize`.
- **A method group as a delegate:** `new RoutePrediction(..., EntryOf, MayPass)` passes two instance methods as a `Func<TrainStation, TrackEnd>` and a `Func<TrackEnd, TrackEnd, bool>`, as Java passes `this::mayPass` to a `BiPredicate`. The route finder's fallback, "ignore the signals", is the lambda `(_, _) => true`; `_` is a discard, a parameter with no name.
- **`==` on two `RunOfTrack`s** compares their lists by reference, so it asks "the same run?", which is what `PassingLaneRoom` means. In the primer.
- **Passing `this` out of a constructor:** `new Signalling(this)` runs last in `RailLayout`'s constructor, after every property it reads is set. As in Java, the object isn't finished yet while the constructor runs, so the order matters.

## Design

- **Owner:** the World Domain's rails. `RailLayout`'s interface widens by `SignalsOnTrack`, `Runs`, `RunOf`, `EntriesOf(block)`, `HoldsAStation`, `MayPass`, as card 5 agreed, plus an `internal EntriesOf(run)` for the two-way-track rule (below). `RouteOf` keeps its signature.
- **Deletion test:** deleting `Signalling` now would push its work back into `RailLayout`'s constructor (it's the layout's implementation, not a module of its own); deleting `RunOfTrack` brings the int keys back into three rules. Both earn their place.
- `Signalling` stays an implementation detail behind the layout: no rule calls it.

## Technical choices to overrule

- **`Signalling` kept its name**, as an internal class the layout builds and owns, rather than a new name; the ticket allowed one ("an internal class the layout builds and owns is fine").
- **Everything in `Signalling` is worked out when the layout is built**, not lazily per answer. Each answer is cheap next to the route finding, and every rail result reads them all.
- **`EntriesOf(RunOfTrack)` is a layout answer too, but `internal`:** the signals that lead into a run, used only by *two-way track split into blocks*. The ticket named only the block's entries; keeping the run's on the layout was the only way to drop `Signalling`'s statics without a rule passing raw lists.
- **The route cache is a plain `Dictionary`**, not thread-safe: a layout is built and read by one rail result computation at a time.
- **`SignalsOnTrack`, `EntriesOf(block)`, `HoldsAStation` and `MayPass` are public**, like the layout's other answers; their behaviour stays tested through the rules, as before. Only the runs got tests of their own, as the ticket asked.
- **A run's tracks keep the order the walk found them in**, not sorted, so *two-way track split into blocks* lists its tracks exactly as before.

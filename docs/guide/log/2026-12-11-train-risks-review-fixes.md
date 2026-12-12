# Review fixes: train risks

The `/code-review` of PR #302 (spec #273, tickets #288–#292) found seven places where the code did not do what the spec and BR-A27 say, and five places to tidy. Each is one commit on `fix/273-review`, merged into `feat/train-risks`. A second review then found two more spec gaps, fixed on `feat/train-risks`.

## What was built

**Fixes (spec):**

- **A leg with two equal routes is left unchecked** (`TrainErrors`): *station unreachable with signals* is checked only on predicted legs. An unpredictable leg is listed on its train, and its tracks aren't checked.
- **A train that can't drive itself gets only its placement risk** (`TrainRisks.Find`): a train with an invalid locomotive placement is left out of the wait cycles, the rooms and the stop risks. It is in no wait cycle and holds up no train.
- **A wait cycle counts every train whose route is on its blocks** (`WaitCycles`): BR-A27 says "at least as many different trains have routes on it as it has blocks". The first version counted only the trains making one of its steps.
- **Every wait cycle is found** (`WaitCycles.CyclesIn`): every simple cycle of the steps is enumerated by a depth-first search that starts each cycle at its lowest-ranked block, so each is found once. The first version found only the shortest cycle through each step, so it could miss a longer cycle that has enough trains.
- **Each kind's summary is one sentence** (`TrainRiskKinds`), as the spec gives it. The recorded rails answers were written anew from the same documents.
- **Within a kind, the chosen train's risks follow its route** (`trains-tab.ts`): sorted by where they first lie on the route; a risk on none of its route tracks comes last.
- **The chosen train's wait cycles are highlighted on the map** (`rail-layer.ts`), in the yellow the Rail design tab uses for a picked risk (#291).

**Fixes from the second review (spec):**

- **A wait cycle never steps across an unpredictable leg** (`WaitCycles.StepsWaited`): the steps join the blocks of legs that follow on, and wrap from the last leg to the first only when the route closes. Before, a gap left by an unpredictable leg was bridged by a step no train makes, which could close a false wait cycle. The head-on test was built on such a gap: its trains docked travelling east with a buffer stop behind them, so the game could never route the way back, and only the step that wrapped round made the wait cycle. It now turns its trains round on a loop at each end.
- **A train that can't drive itself stands after no path block** (`PathSignalRoom.Of`): the map no longer draws its white and red outline after path blocks, since its risks list only its placement.

**Tidying (standards):**

- `RouteStretch` collided with the glossary's *Stretch* (a design risk's). It is now `TrackSpan` / `TrackSpanResponse` / `track-span.ts`. `GLOSSARY.md` gains the terms the train risks use: *stands / tail*, *track span*, *train error*, *through line*, *held up*.
- `RouteSteps.RoomAfter` returns a `Room` (signal, place, tracks, metres, last step). The path signal room and the passing siding room both use it, where each used to work it out from `PassedInto` and `LastOfRoom`. `RouteSteps` keeps its layout private.
- `TrainStation.Tracks` (its track and its platforms' tracks) replaces four copies in `StationRisks`, `StopRisks` and `TrainErrors`.
- `SnapshotRails` asks the report for a train's risks once, and places a risk with the rail design risks' `PositionOf`.
- The Trains tab looks a risk's kind up in one place.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/` (`WaitCycles.cs`, `TrainErrors.cs`, `TrainRisks.cs`, `TrainRiskKinds.cs`, `RouteSteps.cs`, `Room.cs`, `PathSignalRoom.cs`, `PassingSidingRoom.cs`, `TrainStation.cs`, `StationRisks.cs`, `StopRisks.cs`, `TrackSpan.cs`); `World.Api/Rails/SnapshotRails.cs`, `SnapshotRailDesignRisks.cs`, `TrackSpanResponse.cs`; `api/openapi.json`; `web/src/app/world/rails/` (`trains-tab.ts`, `rail-layer.ts`, `track-span.ts`); `web/e2e/rails.spec.ts`, `web/e2e/fixtures/api.json`; `GLOSSARY.md`. Tests: `WaitCycleTests`, `TrainErrorTests`, `TrainRisksTests`, `TrainRiskKindsTests`, `TooLongAfterPathSignalTests`, `RailsTests`, `trains-tab.spec.ts`, `track-span.spec.ts`.

## .NET points worth noticing

- **A recursive iterator** (`WaysBack`): a `yield return` method that calls itself and re-yields each result with `foreach … yield return`. C# has no `yield*`, unlike TypeScript's `yield*` in a generator. Java has neither, so you'd build a `List` or use a `Stream.flatMap`. Each level of the recursion is its own iterator object, so deep recursion costs one object per level.
- **`[.. way, after]`** builds a new list from a list plus one item (a collection expression with a spread); it is what lets each path down the recursion keep its own `way`. In Java, `Stream.concat(way.stream(), Stream.of(after)).toList()`.
- **A `private readonly` field in place of a public property**: `RouteSteps` used to expose `Layout { get; }`; now it is `private readonly RailLayout layout`, Java's `private final` field.

## Design

- **Owner:** World.Domain's rail layout. `TrainRisks.Find` keeps its shape. `RouteSteps` gives a deeper interface (`RoomAfter` returns one value object instead of two calls that each caller combined), and the deletion test holds: without `Room`, the path signal room and the passing siding room would each work it out again.
- `TrainStation.Tracks` passes the deletion test: four callers each built the same list.

## Technical choices to overrule

- **Every simple cycle, without a limit**: the number of simple cycles can grow exponentially with the network. For a save's rail network, where the trains' steps form a small graph, that is fine. If a large save is slow, a limit on cycle length (or on the count) is the fallback.
- **A train counts towards a wait cycle when any leg's blocks touch any of its blocks**, even when it only passes through one of them.
- **A risk on none of the chosen train's route tracks** is listed after the ones on its route, in the order the report gives.
- **The highlight colour** for the chosen train's wait cycles is the Rail design tab's picked-risk yellow, not a colour of its own.

# Signal patterns

Three signal patterns the game doesn't call errors, worked out from the rail layout as rail design risks (BR-A26, ticket #283 of spec #272): two of them *can lock or collide*, the third is *minor* and listed last on the Rail design tab.

## What was built

- **Three kinds** (`RailDesignRiskKind`, rows in `RailDesignRiskKinds`):
  - *Two-way track signalled one way* (can lock or collide): on a **run** of track between switches where some signal point carries signals facing both ways, each signal at a point facing one way only. Reported at that lone signal (`RailRiskSite.Signal`), highlighting the two tracks either side of it. Source: Satisfactory Wiki, Train Signals: Bi-directional railways.
  - *Junction guarded by block signals* (can lock or collide): a block holding a switch with two or more entry block signals, with the number `entry block signals`. At the block's first entry signal by id, the whole block highlighted. Source: Train Signals: Path signal.
  - *Path signal where a block signal would do* (minor): a path block with no switch and no track crossing another at grade. At the block's first entry signal, the whole block. Source: Train Signals: Path signal.
- None of them fills `SignalsInError`: trains don't stop at them, so no signal is drawn red.
- **Web**: a colour per kind in `railDesignColours`; the tab now shows the *Can lock or collide* and *Minor* headings, which the existing code already grouped by order.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/SignalPatterns.cs` (new), `RailDesignRiskKind.cs`, `RailDesignRiskKinds.cs`, `RailDesignRisks.cs` (one `.Concat`), `RailLayout.cs` (`JoinedTo`), `Track.cs` (`Polyline`); `api/openapi.json`; `web/src/app/world/rails/rail-design-tab.ts`; `web/e2e/rail-design.spec.ts`, `web/e2e/fixtures/api.json`. Tests: `World.Domain.Tests/Rails/SignalPatternTests.cs` (A9 to A11 of #270, wrong and right; a run signalled one way throughout; a switch ending the run; a crossing at grade and a flyover; a path block holding a station; the minor kind after the junction), `RailDesignRiskKindsTests.cs` (each kind's order group).

## How

- **Runs between switches** (`SignalPatterns.RunsBetweenSwitches`): a flood over the tracks that stops at a switch's end (`RailLayout.Switches`). A **signal point** is the join a signal guards from and observes into; only points inside one run count, so a signal standing at a switch belongs to neither side. At a point, the two facings are told apart by which of the two (ordered) track ends the signal guards.
- **Entry signals** are, from `SignalErrors.EntriesOf`, signals on track whose observed end lies in the block. A block **holds a switch** when a switch's end track is in it.
- **Crossing at grade** (`CrossesAnother`): each track's curve is sampled as a polyline (`Track.Polyline`, the same 32 steps per bend `LengthMetres` uses); a segment crossing another track's in plan, within 2 m of height and more than 0.5 m from either track's ends, is a crossing. Bounding boxes skip most pairs.
- The kinds join `RailDesignRisks.Find` by `.Concat(SignalPatterns.Of(layout))`; its order by kind group puts the minor kind last.

## .NET points worth noticing

- **A relational pattern inside a tuple pattern** (`SignalPatterns.Ordered`): `(...) is ( < 0, _) or (0, <= 0)` orders by two keys in one expression (primer, .NET basics). Java's switch patterns can't compare.
- **`new Stack<BuildableId>([start.Id])`**: a collection expression passed to a constructor taking an `IEnumerable<T>`, like `new ArrayDeque<>(List.of(x))` in Java.
- **`Except` on records** (`layout.Signals.Except(onTrack)` in `SignalErrors.Of`): set difference by `Equals`, which a record compares member by member; its lists compare by reference, and here they are the same instances. Java's `removeAll` uses `equals` the same way.
- **`internal` on a public record's method** (`Track.Polyline`): visible across the World.Domain assembly only, like Java's package-private but over the whole project.

## Design

- **Owner:** World.Domain's rail layout. `RailDesignRisks.Find(RailLayout)` keeps its interface; `SignalPatterns` is internal behind it, as `SignalErrors` is.
- **`RailLayout` widens by `JoinedTo(TrackEnd)`**: every end joined to an end, across signals too. The runs need joins a signal stands on, which `JoinedWithinItsBlock` leaves out. Deletion test: without it `SignalPatterns` would rebuild the join lookup from the snapshot's joins, which the layout doesn't expose.
- **`Track` gains `Polyline()`** (internal): the curve sampling `LengthMetres` already does, kept in one place.
- **`SignalPatterns`** passes the deletion test: deleting it puts three block rules back into `RailDesignRisks` or `SignalErrors`; kept apart since they aren't the game's errors and share the runs and the crossing test. It asks `SignalErrors` for the signals on track, a block's entry signals and whether a block holds a station (`OnTrack`, `EntriesOf`, `HoldsAStation`, made internal static there) instead of a second copy.

## Recorded answers

As #281 and #282 did: a throwaway xUnit test (deleted) serialised `SnapshotRailDesignRisks.For` on `TestWorldSnapshot.Document` and `PipeTestWorld.Document`; the two rail design risks answers in `web/e2e/fixtures/api.json` were replaced and Prettier-formatted. Neither world holds a signal, so the risks are unchanged and the kinds gained the three (count 0).

The journey `e2e/rail-design.spec.ts` now asserts the ten chips in order, the three order headings (*Stops trains*, *Can lock or collide*, *Minor*) and that the last kind listed is *path signal where a block signal would do*. The screenshot `rail-design-tab` keeps its name; it now shows the two new headings.

## Checks

`check.sh dotnet` and `check.sh web` green. `check.sh e2e`: the Rail design journey passes on every device; only `sweep.spec.ts:164` (axe on a page, iPhone) failed, waiting for the Material Symbols font. Run alone twice, it failed on a different page each time (the 3D view, the optimal arrangement) and passed on the world map: the known flaky test, outside this spec.

## Technical choices to overrule

- **Signal points at a switch belong to no run**: a lone signal right at a switch is never *two-way track signalled one way*. The rule says "a run of track between switches"; where the switch's own point sits isn't said.
- **Facings, not the save's `IsTwoWay` flag**: a point is paired when two signals there face opposite ways.
- **A lone signal's risk highlights the two tracks either side of it**, not the whole run (it's a signal-site risk, like *signal on no track*); one risk per lone signal.
- **A switch is in the block that holds its end track** (the end where the branches meet).
- **The count is of entry block signals only**, path signals into the same block not counted (a mix is already the game's error).
- **A path block holding a train station isn't also *path signal where a block signal would do***: the game's *station in a path block* already says to put a block signal there.
- **Crossing at grade**: within 2 m of height, more than 0.5 m from either track's ends, on the curves sampled at 32 steps per bend.
- **Colours**: blue `#1e88e5`, teal `#00897b`, grey `#757575` for the minor kind.
- **Summaries and sources** as written in `RailDesignRiskKinds`; the wiki sections *Bi-directional railways* and *Path signal* are named from the Train Signals page.

# The game's signal errors

The five signal errors the game shows but doesn't save, worked out from the rail layout as rail design risks (BR-A26, ticket #282 of spec #272), each quoting the game's wording; every signal into a block in error is drawn red on the map, whether or not the Rail design tab is open.

## What was built

- **Five kinds**, all in *stops trains*, listed before *dead end* (`RailDesignRiskKind` order, then `RailDesignRiskKinds.InOrder`):
  - *No exit signal*: a block with entry signals and no signal leading out. A **terminus** (a block whose every open track end is closed by a buffer stop) counts as having an exit, as BR-A26 says until the Rail Test World (#270) shows otherwise.
  - *Signal loops into itself*: from an entry signal, a train running into the block, never crossing a signal and never reversing at a switch, comes back to the same signal from behind.
  - *Mixed entry signals*: block and path signals both lead into one block; with how many of each.
  - *Station in a path block*: a path block holds a train station's track or one of its platforms' tracks.
  - *Signal on no track*: a signal that guards no track end, or observes none, of a track in the layout.
- **A block-level error** is reported once per block and kind, at its first entry signal by id (`SitsAt`, `Place` where that signal stands), with every track of the block (`Tracks`) and every entry signal (`SignalsInError`).
- **`RailDesignRisk.SignalsInError`** (answered as `signalsInError`): the signals to draw red. Empty for the kinds that aren't the game's errors.
- **Each summary starts with the game's wording in quotes**, then a line of what it means and how to fix it; the source is "The game's signal error (Satisfactory Wiki, Train Signals: States)".
- **The map**: `MapPage` gathers every risk's `signalsInError` and passes them to `RailLayer.draw`, which fills those triangles red (`#e53935`), adds class `in-error` and a tooltip line. It doesn't depend on the open tab.
- **GLOSSARY.md** *Signal error* now quotes the game's texts and names the five kinds, and says what an entry and an exit signal are.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/SignalErrors.cs` (new), `RailDesignRisk.cs`, `RailDesignRiskKind.cs`, `RailDesignRiskKinds.cs`, `RailDesignRisks.cs`, `RailLayout.cs`; `src/Modules/World/SatisfactoryLedger.World/Rails/RailDesignRiskResponse.cs`, `SnapshotRailDesignRisks.cs`; `api/openapi.json`; `web/src/app/world/rails/rail-layer.ts`, `rail-design-tab.ts`, `web/src/app/world/map/map-page.ts`; `web/e2e/rail-design.spec.ts`, `web/e2e/fixtures/api.json`. Tests: `World.Domain.Tests/Rails/SignalErrorTests.cs` (A1 to A6 of #270, wrong and right, the terminus, the turning loop, a block with two entry signals), `RailDesignRiskKindsTests.cs` (each summary quotes the game, the five come first), `World.Tests/RailDesignRisksTests.cs` (the endpoint answers the signals to draw red).

## How

- `SignalErrors.Of(RailLayout)` is called by `RailDesignRisks.Find` beside the track-end risks, so the interface the endpoint calls is unchanged; the risks are still sorted by kind order, then `SitsAt`.
- A signal **on track** has a guarded and an observed end on known tracks; only those count as a block's entry (observes into it) or exit (guards from it) signals. A signal on no track is reported on its own and left out of the block checks, so it doesn't also make a *no exit signal*.
- *Signal loops into itself* walks track ends: enter a track at one end, leave at the other, and go on only to the ends joined to it **within its block** (`RailLayout.JoinedWithinItsBlock`, new). A switch's branches aren't joined to each other, so the walk never reverses at a switch, and a turning loop with one signal is no loop: the train comes back the other way.

## .NET points worth noticing

- **`while (next.TryDequeue(out TrackEnd? into))`** (`SignalErrors.LoopsIntoItself`): the breadth-first walk, like Java's `while ((next = queue.poll()) != null)` (primer, .NET basics).
- **`into with { Index = 1 - into.Index }`**: the other end of the same track, a copy of the record with one property changed; Java records have no wither (primer, `with`).
- **A default for an optional parameter can't be a collection expression**: `IReadOnlyList<DesignRiskNumber>? numbers = null`, then `numbers ?? []` (`SignalErrors.InError`). Defaults must be compile-time constants in C#; Java has no default parameters at all and would overload.
- **`Assert.Single(items, predicate)`** picks the one risk of a kind out of a list holding others (primer, Testing).

## Design

- **Owner:** World.Domain's rail layout, as for #281. `RailDesignRisks.Find(RailLayout)` keeps its interface; `SignalErrors` is internal behind it.
- **`RailDesignRisk` widens by `SignalsInError`**: the page can't tell which signals lead into a block (a signal answers only where it stands and which way it faces), so the domain says it. Deletion test: without it the web would need each signal's observed track, a second copy of the layout's signal graph.
- **`RailLayout` widens by `JoinedWithinItsBlock(TrackEnd)`**: the joins not crossed by a signal were worked out inside `NetworksOf` to flood the blocks; they are now a field, and the walk asks the layout instead of rebuilding the set (the second copy moves home).
- **`SignalErrors`** passes the deletion test: delete it and the five rules go back into `RailDesignRisks`, which already holds the track-end rules; kept apart for locality, since the later kinds (#283 to #285) add more block rules.

## Recorded answers

As #281 did: a throwaway xUnit test (deleted, not committed) serialised `SnapshotRailDesignRisks.For` on `TestWorldSnapshot.Document` and `PipeTestWorld.Document` with the API's JSON options, and checked `SnapshotRails.For` still equals the recorded rails answer; the two rail design risks answers in `web/e2e/fixtures/api.json` were replaced and Prettier-formatted. Neither fixture world holds a signal, so the answers only gained the five kinds (count 0) and `signalsInError: []`.

The journey `e2e/rail-design.spec.ts` **edits the Development answers with `page.route`**: the station's track becomes a path block of its own, a path signal stands before it facing in, and the risks answer gains a *station in a path block* there with that signal in error. It asserts the seven chips in order, the game's wording, the picked block highlighted, the signal red with the tab open, and still red after the Info tab replaces it. Screenshot `rail-design-tab`, kept under its name, now shows the red signal and its highlighted block.

## The game's wording

From the Satisfactory Wiki's *Train Signals* page, section *States*: "Block has no exit signal", "Signal loops into itself", "Block has conflicting entry signal types", "Path block cannot contain stations", "Signal has missing connections". Not confirmed in a 1.2 game: the wiki gives them as of Update 1.1, and the glossary's older names (*contains loop*, *contains station*) suggest the texts have changed before. The owner's notes on #270 settle it.

## Checks

`check.sh dotnet` and `check.sh web` green. `check.sh e2e`: the Rail design journey passes on every device; `pipe-design.spec.ts:291` (focus on a pipe short of head lift) and `arrangement.spec.ts:239` failed on the tablet. Neither touches rails: the first fails 3 of 4 times on `feat/rail-design-risks` without this branch too, the second passed when run alone.

## Technical choices to overrule

- **The summary is the game's text in quotes, then our line** of what it means and the fix, rather than the game's text alone.
- **The source** reads "The game's signal error (Satisfactory Wiki, Train Signals: States)".
- **Entry and exit signals are signals on track**: a signal on no track is neither, so it never also makes a *no exit signal* or a mix.
- **A signal with no end on any known track** (both sides gone) has no place, so it isn't reported. A case BR-A26's rule holds for and we leave out: the save keeps no signal position of its own.
- **A terminus needs at least one open end, all closed by buffer stops**; a block with no open end and no exit (A1) is *no exit signal*; a block with a buffer stop and also an open end isn't a terminus (it is a dead end too).
- **The loop rule walks the way a train drives**, not the block: a signal whose two sides lie in the same block only through a turning loop is not reported. The game may disagree (the wiki notes it shows the error near switches with no loop): the fixture ticket compares.
- **A station in a path block** counts the station's track and its platforms' tracks.
- **Mixed entry signals carries two numbers**, block signals and path signals; the other four kinds none.
- **Red is `#e53935`**, on the triangle's fill; the tooltip adds "A signal error: see Rail design". Signals in error on an unused rail network are drawn red too, once #286 marks them, since the game shows them.
- **Kind colours** in the tab: dark red, pink, purple, deep purple and brown for the five.

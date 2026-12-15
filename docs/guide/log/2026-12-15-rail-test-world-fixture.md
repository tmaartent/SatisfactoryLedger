# 2026-12-15 · Rails: the Rail Test World as a fixture

#280. The owner's `Train Test World.sav` (the 13:50 manual save, the one every item was checked against on #270) is a fixture beside the pipe test world, with a helper that finds an item's rail network by its sign, for #287 and #293.

## What was built

- **The fixture:** `tests/SatisfactoryLedger.World.SaveFile.Tests/Fixtures/RailTestWorld.sav` (336 KB). The test projects that already copy that folder's `*.sav` pick it up; no project file changed.
- **`RailTestWorld`** (World tests), like `PipeTestWorld`: the save read once (`Lazy<T>`), its snapshot document, its `RailLayout` built as the app builds it (`SnapshotRails.LayoutOf`), and `Network(sign)`: the rail network nearest the sign, within 40 m. `SignAt(sign)` gives the sign's place, for A6, which has no network.
- **`RailTestWorldTests`:**
  - every sign but A6 finds a rail network, and each a different one;
  - A1 wrong: the two signals built facing into the track between them both observe that track's block;
  - A6 wrong: the signal left after its track was removed reads with no track ends;
  - the reader station: Train Stations 54, 55 and 56 hold a freight, a fluid and an empty platform;
  - A7: the right build's ends are closed by buffer stops, the wrong build has none, and no buffer stop's end is joined to a track;
  - T2 wrong: two trains of three wagons between two locomotives, with opposite timetables;
  - A13 right: the two-headed train reads a locomotive at each end, facing out;
  - T6 wrong: the train with its only locomotive at the rear reads with its wagon first.
- **No reader change.** Nothing in the save differs from what the reader assumed (#261). The only surprise: trains the owner never named have no `mTrainName` in the save at all, so they read with an empty name, which is right.

The tests pass as written against the reader of main: they pin what it reads, and a reader that swapped a signal's guarded and observed ends would fail the A1 test.

## .NET points worth noticing

- **`TheoryData<T>` as a collection expression** (primer): `Signs` feeds the `[Theory]` through `[MemberData(nameof(Signs))]`, and the "each a different one" test reads the same list through each row's `.Data`. JUnit's `@MethodSource`.
- **`Zip` with `Skip(1)`** pairs each curve point with the next, `curve.Zip(curve.Skip(1), (from, to) => …)`, the way you'd walk consecutive pairs; Java needs an index loop.
- **`string.Equals(a, b, StringComparison.OrdinalIgnoreCase)`**, Java's `equalsIgnoreCase`, without the culture rules `ToLower()` would bring in.

## Design

- The helper lives in the World tests, where the snapshot, `SnapshotRails` (internal, visible to these tests) and the domain's `RailLayout` all are, so #287 and #293 can match risk responses and domain objects alike.
- `Network(sign)` gives the domain's `RailNetwork` rather than a set of ids, as `PipeTestWorld` does: the tests need its stations and blocks too. A risk response's tracks compare with `network.Tracks.Select(track => track.Id.Id)`.
- **Deletion test:** without `RailTestWorld`, each of the two later tickets' tests would read the save and search the signs again. A `TrainsOn(network)` wrapper first written into it only passed on to `RailLayout.TrainsStoppingOn`, and went.

## Technical choices to overrule

- **Which save:** `Train Test World.sav` (13:50), not the autosaves after it: the #270 checks ran on it. The fixture is named `RailTestWorld.sav`, as #270 asked.
- **Signs match ignoring case**, since the owner's signs mix "A5 right" and "a10 Right"; A8 wrong's sign is matched by its full text ("A8 Wrong. This is the closest they get without snapping").
- **A sign reaches 40 m** (the pipe test world's is 25 m): T4's signs stand 28 m from their tracks, and the next network is over 60 m away. Distance is to the straight line between a track's curve points, not along its curve: `Track.Polyline` is internal to the domain, and it's close enough to tell networks apart.
- **A2's facing isn't tested:** its stub has a buffer stop at each end, so both sides of the signal end at a buffer stop and the save can't tell which way it faces. A1 tests facing instead.
- **No comment on #270**, as there's no difference from #261 to note; the PR names the fixture's source.

# 2026-12-15 · Rails: every rule on the Rail Test World

#287 of spec #272. Tests only: every rail rule run on the Rail Test World by sign, A1 to A15, and our signal errors compared with what the owner saw in the game (#270). No rule disagreed, so no rule or BR-A26 text changed.

**Design:** no interface change; tests only, at the `SnapshotRailDesignRisks` seam.

## What was built

`RailTestWorldDesignRisksTests` (World tests, `[Trait("Rule", "BR-A26")]`), at the seam `SnapshotRailDesignRisks.For(RailTestWorld.Document)` filtered to `RailTestWorld.Network(sign)`:

- **One `[Theory]` row per sign** (A1 to A15, wrong and right): the risk kinds on its network with their counts. Wrong builds hit, right builds don't, where the owner's right build is clean.
- **The game's signal errors per item** equal what the owner noted: no exit signal on A1 and A2, loops into itself on A3 wrong, mixed entry signals on A4 wrong, station in a path block on A5 wrong, none anywhere else (A10 wrong included: our junction kind is ours, not a game error).
- **A2 settles the terminus:** both builds hit *no exit signal*, as BR-A26 has said since #305.
- **A8:** neither build hits *track ends not joined*, since the game snaps ends closer than about 5 m so the item can't be built by hand; the wrong build's 1 m stays.
- **A14 right hits too** (finding 3 retracted: three blocks on its straight lock with two trains).
- **A6:** the *signal on no track* risk sits at its sign. A6 has no right build in the world.
- **Not seen on this save:** the game's causeless *signal loops into itself* bug.
- **A14:** the game shows no errors on it. Its mark in the #270 table was a one-signal circle the owner rebuilt before saving.

The tests could fail: flipping two expected rows once (A1 right, A7 wrong) turned both red, then back to green.

## Technical choices to overrule

- **One table of kind and count per sign** instead of one theory per kind: the same wrong/right rows, and a stray extra kind on a network fails too.
- **A risk belongs to an item when its tracks, or `SitsAt`, are on the item's network.**
- **A6 is found within the sign reach** (`RailTestWorld.IsWithinReachOf`, the distance `Network` uses, one copy).
- **A6 has no row in the game-errors theory:** its sign stands by no network of its own, so `Network("A6 Wrong")` would find a neighbour's 35 m away; its game error, *signal on no track*, has its own test (after the final review).
- **BR-A26 unchanged:** it already records the terminus; a pointer to the fixture test would only lengthen its row.

## .NET notes

- Test data as `TheoryData<string, string>` from a static property is the xUnit counterpart of JUnit's `@MethodSource`; see the primer's `TheoryData<T>` row.
- CA1859 (analyzers as errors) wants the concrete `HashSet<string>` for a local, not `IReadOnlySet<string>`.

## What changed after review

- The game-errors theory now has a row for every sign A1 to A15, wrong and right (A8 wrong by its constant), not a sample.
- `Near`'s own 40 box is gone: `RailTestWorld.IsWithinReachOf` measures distance with the one `SignReach`.
- `KindsOn` is `RiskGroupsOn`, `Outcomes` is `RisksPerSign`, and "A2 Wrong"/"A2 Right" are constants. The string table stays, a named choice.

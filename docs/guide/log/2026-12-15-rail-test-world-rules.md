# 2026-12-15 · Rails: every rule on the Rail Test World

#287 of spec #272. Tests only: every rail rule run on the Rail Test World by sign, A1 to A15, and our signal errors compared with what the owner saw in the game (#270). No rule disagreed, so no rule or BR-A26 text changed.

## What was built

`RailTestWorldDesignRisksTests` (World tests, `[Trait("Rule", "BR-A26")]`), at the seam `SnapshotRailDesignRisks.For(RailTestWorld.Document)` filtered to `RailTestWorld.Network(sign)`:

- **One `[Theory]` row per sign** (A1 to A15, wrong and right): the risk kinds on its network with their counts. Wrong builds hit, right builds don't, where the owner's right build is clean.
- **The game's signal errors per item** equal what the owner noted: no exit signal on A1 and A2, loops into itself on A3 wrong, mixed entry signals on A4 wrong, station in a path block on A5 wrong, none anywhere else (A10 wrong included: our junction kind is ours, not a game error).
- **A2 settles the terminus:** both builds hit *no exit signal*, as BR-A26 has said since #305.
- **A8:** neither build hits *track ends not joined*, since the game snaps ends closer than about 5 m so the item can't be built by hand; the wrong build's 1 m stays.
- **A14 right hits too** (finding 3 retracted: three blocks on its straight lock with two trains).
- **A6:** the *signal on no track* risk sits at its sign.

The tests could fail: flipping two expected rows once (A1 right, A7 wrong) turned both red, then back to green.

## Technical choices to overrule

- **One table of kind and count per sign** instead of one theory per kind: the same wrong/right rows, and a stray extra kind on a network fails too.
- **A risk belongs to an item when its tracks, or `SitsAt`, are on the item's network.**
- **A6 is found within 40 m of its sign** by position, as `RailTestWorld.Network` reaches.
- **BR-A26 unchanged:** it already records the terminus; a pointer to the fixture test would only lengthen its row.

## .NET notes

- Test data as `TheoryData<string, string>` from a static property is the xUnit counterpart of JUnit's `@MethodSource`.
- CA1859 (analyzers as errors) wants the concrete `HashSet<string>` for a local, not `IReadOnlySet<string>`.

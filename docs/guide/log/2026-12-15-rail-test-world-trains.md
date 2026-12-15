# 2026-12-15 · Rails: every train rule on the Rail Test World

#293 of spec #273. Tests only: every train rule and the route prediction run on the Rail Test World by sign (T1 to T7, A9, A13 to A15, G3), compared with what the owner saw in the game (#270). No rule disagreed, so no rule or BR-A27 text changed.

**Design:** no interface change; tests only, at the `SnapshotRails.For(RailTestWorld.Document).Trains` seam, with an item's trains from `RailTestWorld.Layout.TrainsStoppingOn(RailTestWorld.Network(sign))`.

## What was built

`RailTestWorldTrainRisksTests` (World tests, `[Trait("Rule", "BR-A27")]`):

- **One `[Theory]` row per sign:** each train of the item as heads, length, risk kinds with counts, unpredictable legs and leg count. Wrong builds hit, right builds don't (T1, T2, T4, T5, A15); A14 right is not a right build (#270 finding 3 is retracted: it locks with two trains); its row is BR-A27's edge *a wait cycle with fewer trains than blocks (no hit)*: one train. T3 has no right build of its own.
- **T6, A9, A13 wrong:** the game's "unreachable" family (no path, station unreachable with signals, invalid locomotive placement) per item; T6's mis-placed train has no legs at all.
- **Wait cycles:** A14 names 2 blocks and 2 trains, A15 names 3 and 3.
- **T6:** the one-headed train runs 48 to 49, and 49 to 48 is unpredictable as *no way*.
- **T7:** 50 to 51 is predicted, 51 to 50 is unpredictable as *equal routes*; the game took the right leg every time (#270 finding 6), we predict neither.
- **Two-headed trains** (A13 right, T2 wrong and right): both legs predicted, between the same stations, mirrored. **Unverified:** the #263 assumption about which end of a two-headed train drives can't be compared, since the owner's notes on #270 say nothing about it, and on these straight lines either end gives the same route; the test only shows both legs are predicted, mirrored. The leg back doesn't run over the same tracks as the leg out, and needn't: on T2 each direction takes its own side of the passing siding, and on A13 right the train goes round one half of the turning loop leaving and the other half coming back (checked after the review).
- **G3:** no risk, both legs predicted.

The tests could fail: flipping T7's expected kind and A15's expected cycle size once turned both red, then back to green.

## Technical choices to overrule

- **One descriptor string per train** instead of one theory per kind, so a stray risk fails too (same choice as #287).
- **Side noise is pinned, not hidden:** *longer than its platforms* sits on T1 wrong's 64 m train and on T2's 80 m trains (those stations have no platforms), and T5's trains have 2 and 3 legs.
- **A14's wait cycle is reported at three sites**, so each train carries 3 risks of the same two blocks and two trains; pinned as is.
- **Trains are found by `TrainsStoppingOn`** the sign's network, since this save's trains are unnamed.
- **Station names are the save's:** "Train Station 48" and so on, not the signs' "TS 48".

## .NET notes

- `TheoryData<string, string>` with `[MemberData]` is xUnit's typed version of JUnit's `@MethodSource` (a static method returning a stream of arguments); the primer row exists.

## What changed after review

- The train-error kinds are a class member and repeated signs are constants, as in the design-risks tests.
- `pieces` is now `cycleSize`; the null-forgiving `!` on unpredictable legs is an `Assert.NotNull`.
- The two-headed check also compares the legs' tracks as sets.
- A14 right is described as the no-hit edge, not a right build; the two-headed end is named as unverified.

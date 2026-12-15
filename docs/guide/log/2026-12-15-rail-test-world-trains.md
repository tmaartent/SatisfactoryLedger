# 2026-12-15 · Rails: every train rule on the Rail Test World

#293 of spec #273. Tests only: every train rule and the route prediction run on the Rail Test World by sign (T1 to T7, A9, A13 to A15, G3), compared with what the owner saw in the game (#270). No rule disagreed, so no rule or BR-A27 text changed.

**Design:** no interface change; tests only, at the `SnapshotRails.For(RailTestWorld.Document).Trains` seam, with an item's trains from `RailTestWorld.Layout.TrainsStoppingOn(RailTestWorld.Network(sign))`.

## What was built

`RailTestWorldTrainRisksTests` (World tests, `[Trait("Rule", "BR-A27")]`):

- **One `[Theory]` row per sign:** each train of the item as heads, length, risk kinds with counts, unpredictable legs and leg count. Wrong builds hit, right builds don't (T1, T2, T4, T5, A15); A14 (T3) has no right build of the owner's, its right sign is clean.
- **T6, A9, A13 wrong:** the game's "unreachable" family (no path, station unreachable with signals, invalid locomotive placement) per item; T6's mis-placed train has no legs at all.
- **Wait cycles:** A14 names 2 blocks and 2 trains, A15 names 3 and 3.
- **T6:** the one-headed train runs 48 to 49, and 49 to 48 is unpredictable as *no way*.
- **T7:** 50 to 51 is predicted, 51 to 50 is unpredictable as *equal routes*; the game took the right leg every time (#270 finding 6), we predict neither.
- **Two-headed trains** (A13 right, T2 wrong and right): both legs predicted, mirrored. Nothing in the owner's notes contradicts the #263 assumption.
- **G3:** no risk, both legs predicted.

The tests could fail: flipping T7's expected kind and A15's expected cycle size once turned both red, then back to green.

## Technical choices to overrule

- **One descriptor string per train** instead of one theory per kind, so a stray risk fails too (same choice as #287).
- **Side noise is pinned, not hidden:** *longer than its platforms* sits on T1 wrong's 64 m train and on T2's 80 m trains (those stations have no platforms), and T5's trains have 2 and 3 legs.
- **A14's wait cycle is reported at three sites**, so each train carries 3 risks of the same two blocks and two trains; pinned as is.
- **Trains are found by `TrainsStoppingOn`** the sign's network, since this save's trains are unnamed.
- **Station names are the save's:** "Train Station 48" and so on, not the signs' "TS 48".

## .NET notes

- Nothing new beyond `TheoryData<string, string>` (primer row exists).

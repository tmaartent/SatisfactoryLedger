# Step 155 · Head lift at the max head lift

Ticket #151 of the spec *Pipe design risks: the first twelve checks* (#133). Branch `feat/head-lift-at-max`, on top of #150's (`feat/design-risks-endpoint`), whose pipe test world helper it uses.

## What changed

- **`HeadLift.Reaches(…, HeadLiftAt.Max)`** estimates the reach at the **max head lift**: 10 % above the design (`HeadLift.MaxOverDesign`), for a fluid output (11 m) and a pump alike (Mk.1 22 m, Mk.2 55 m). The default stays the design head lift, which rule 10's *near the limit* will need (#152).
- **The map judges *short of head lift* at the max** (`PipeHeadLifts.ToSpare`), as BR-A22 says since #129. The Development world's water pipe now has 6.7 m to spare, not 5.7.
- **The pipe test world fixture** is the save of 2026-12-07 13:59, which has "10 max": a refinery fed over a +12 m rise. The "18 right" buffer's water in it is 64 m³ (it was 66 in the 12:17 save).
- No fluid buffer lifts: the app never had buffer lift, and BR-A22 says it adds none.

**Checked:** on the pipe test world's map, "10 wrong" (+11 m) isn't short of head lift and "10 max" (+12 m) is: the map agrees with what the game did there. Two new `HeadLift` tests pin 11 m for an output and × 1.1 for a pump at the max.

## Technical choices to overrule

- **An enum, not a number:** `HeadLiftAt.Design` or `Max`, so a caller can't ask for a ratio the game doesn't have.
- **The domain tests came after the code:** the map test was red first; the two `HeadLift` tests were written once the change made it green, so they never failed. They pin the domain's answer apart from the map's.
- **The head lift doesn't use `PipeLayout` yet** (the review of #150 asked): the design risks need the reaches inside the domain first, in #152 (*near the limit*, *a buffer too high to fill*), which is where the two meet.

## Review

- **Spec:** no test said a fluid buffer adds no head lift: `A_fluid_buffer_lifts_nothing_of_its_own` now. The probe compared the app's count with its "today" scenario, which the app left: it compares with the max now, and the 4 = 4 check of log 151 reads 1 = 1.
- **Standards:** the primer gets optional parameters; the log no longer calls a model result the game's.

## Design

- **The module that owns the concept:** the World domain's `HeadLift`. Its interface grows by one optional parameter; every existing caller keeps the design head lift.
- **Deletion test:** `HeadLiftAt` holds the one choice the callers make; without it, callers would pass 1.1 themselves.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **An optional parameter with a default** (`HeadLiftAt at = HeadLiftAt.Design`) keeps every existing call compiling. The default is baked into the caller at compile time, so changing it later needs the callers rebuilt. | Java has no default parameters; you'd add an overload that passes `DESIGN`. |

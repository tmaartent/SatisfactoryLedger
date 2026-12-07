# Step 152 · The probe after #129's decisions

The owner's grilling of *Which rules the probe's counts keep in the first spec* (issue #129, closed 2026-12-07) settled how each check reads. This step writes the decisions into the domain docs and brings the probe in line, so the spec (#102) starts from counts that match them. Branch `feat/probe-after-129`.

## What changed

- **Max head lift = design × 1.1** for every fluid output, extractor and pump: 11 m for an output, not the 12 m of #104. It is the Docs file's own ratio for pumps (`mMaxPressure` 22 and 55 m against 20 and 50 m). The pipe test world bracketed it: "10 wrong" gets water over +11 m, "10 max" not over +12 m. `ReachScenario.Max` lifts 11 m; BR-A22 and the glossary's **Head Lift** say so.
- **No buffer lift.** "18 right" drained a fluid buffer over a rise 7.7 m above its base down to 15 % full: once its pipe is full, a buffer feeds over a rise, and the save can't show whether it was (the pipes at the crest held 0 m³ while water still went over). `BufferFill` is gone, and with it the "as saved", "none" and "full" variants, `PipeReach`'s buffers as sources and rule 17's leaving one buffer out. Rule 17 now reads the max reach the other rules read.
- **"Secondary output comes in lowest"** (the manual's VIP, p. 16) replaces "byproduct VIP" as the check's name: a **secondary output** is per recipe, a **byproduct** per blueprint (the glossary). Three changes to what it compares:
  - an arm whose sources are **all** secondary outputs counts as one; an arm with **any** other source counts as another source (the Non-Fissile Uranium Blenders' water at "Raw Quartz", two of them on one arm);
  - **gas networks are left out**: heights don't order a gas (BR-A22), and the #129 rule speaks of a liquid. That took the owner's world from 40 hits, all on Dark Matter Residue, to 9;
  - two arms that reach a same source are joined by a loop beyond the junction and aren't compared. No hit on either world changed.
- The glossary's two **Head lift** entries are one now.

**Counts after the change.** The owner's world (`Desert Start Cleaned_autosave_1`): rule 10 3 pipes, rule 17 24 buffers, short of head lift in fed networks 1 pipe, as with 12 m; the secondary-output check 9 pairs, all at the Blenders. The pipe test world: every wrong build hits and every right one doesn't, as in #131's fourth run.

**A false hit left for the spec:** one of the 9 pairs is at the junction beside the Water Extractors at the bottom of the Blenders' network, 100 m below them, behind Mk.2 pumps pointing up. The Blenders' water can't come back down through a pump, but `PipeWorld.Side` walks every pipe link both ways. The spec's check needs a side that respects a pump's direction, as `PipeReach` already does.

## Technical choices to overrule

- **Deleted, not kept as a variant:** buffer lift was one of the probe's scenarios. The owner dropped it, so the code that computed it goes rather than staying switchable; git has it.
- **Gas networks left out of the secondary-output check:** #129's decision table doesn't say; its issue body speaks of "the same liquid", and BR-A22 gives gas no head lift. It takes the owner's world from 40 hits to 9.
- **Arms joined by a loop aren't compared:** not in #129. When two arms reach a same source, fluid comes in by either, so "which comes in lower" has no answer. It changed no count on either world.
- **The hit's unit is "pairs":** a junction can hit more than once, once per other source it has (two Water Extractors at one junction are two pairs).

## Design

- **The module that owns the concept:** the World module, when the spec moves the checks in. The probe is a draft; no interface in the app changes.
- **Deletion test:** `BufferFill` failed it once buffer lift was dropped: nothing chose between its values any more. The `Sources` helper in `FlowRules` is one line of text for a report, and passes only because three hits would otherwise repeat it.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **Deconstructing a tuple in `foreach`:** `foreach ((List<string> other, _, double otherAt) in arms…)` names two of the three elements and discards the middle one with `_`. | Java records can be deconstructed in a pattern (`if (o instanceof Arm(var s, var x, var at))`) since Java 21, but not in an enhanced `for` header. |
| **Removing a positional record parameter** (`ReachScenario`'s `BufferFill`) changes its constructor, its `Deconstruct` and its equality at once: every `new(...)` call fails to compile until it's fixed. | Removing a Java record component does the same to its canonical constructor and accessors. |

# Step 160 · A full line with no loop back, a feed pipe below the input, a fluid buffer on a gas line

Ticket #155 of the spec *Pipe design risks: the first twelve checks* (#133). Branch `feat/layout-checks`, on top of #152's (`feat/height-checks`).

## What was built

Three design risks:

- **A full line with no loop back** (pp. 11, 13): a network without a loop, whose outputs put in a full Mk.2 (600 m³/min) or more, reaches two or more inputs through one Mk.2 trunk. The first such pipe from the outputs is the hit, with what's put in.
- **A feed pipe below the input** (p. 13): an input's own pipe has its lowest point more than 1 m below its end at the machine, with how far. Not on a gas line.
- **A fluid buffer on a gas line** (p. 5).

On the pipe test world: "24+32 wrong" hits, "24+32 right" (the loop) and "24+32 under 600" don't; "6 Wrong"'s input fed from below hits, "30 right" doesn't; "7 Wrong" hits, "7 right" doesn't. "FFP Idle"'s platform fed from below hits and is **unconnected**: the case #150's review asked for.

## A fix to steps 154 and 156: a snapshot's version can't say what it knows

`SnapshotDocument.FromJson` reads every stored snapshot from version 2 to 15 back **as the current version**. So "left out before version 15 or 16" never happened for a snapshot from the database: only the tests, which set `Version` after reading, saw it. What the snapshot knows is now read from its data (`SnapshotDesignRisks.KnownFacts`): which way pumps push when it has its list of pumps, a pump's power and a valve's direction when every pump says whether it has power, which lines carry gas when it has its list of gases. The tests make an old snapshot as it really reads back (`ImportedInVersion15`: no pump power, no valve direction or limit), not by setting its version.

## How

- `PipeLayout` gets what these checks read: whether a pipe is a **Mk.2** (`PipePart.IsMk2`), its **lowest point** (`PipePart.BottomMetres`), and the height of each **pipe end** at its building (`PipeEnd.EndMetres`, from the head lift's `EndBeside`, now public). The network view counts its **links**, which tell a network without a loop (as many links as pieces less one).
- The test catalog gets **Nitrogen Gas**; the gas test lists it in the snapshot's gases itself, since the test catalog doesn't know the well it comes from.

## Technical choices to overrule

- **A network fed from below** shows one hit per input whose own pipe dips, as before; the whole-network version (a feed line below an input anywhere) is out of scope (#133).
- **One hit per full line,** on the first trunk pipe walking out from the outputs, not on every pipe of the trunk.
- **A full line on a gas line isn't flagged:** #133's table doesn't say, but #102 leaves gases out (their problems are capacity), as the probe did.
- **One commit for the checks and the fix:** the fix to steps 154 and 156 should have been its own commit; the branch was pushed before the review said so, and rewriting it would take a force-push, which the git guardrail blocks.

## Review

- **Spec:** a snapshot with valves and no pumps counted as knowing valve direction ("every pump says" holds for none): without pumps, the valves tell now. The full-line hit was the first trunk in the snapshot's order, not from the outputs: it walks out from the outputs now. The tests check both "7 right" builds and both "FFP Idle" networks (`PipeTestWorld.Networks`), and more inputs fed from below.
- **Standards:** the Mk.2 class prefix is named, an end's height is read only for an input, and a network's full-tree trunk is worked out once (`Lazy`). The primer gets the `FromJson` trap.

## Design

- **The module that owns the concept:** the World domain (`DesignRisks`). **The interface changes:** `PipePart` gains `IsMk2` and `BottomMetres`, `PipeEnd` its end's height; `PipeHeadLifts.EndBeside` becomes public. `KnownPipeFacts` stays, but the World module fills it from the data.
- **Deletion test:** `KnownFacts` holds what each fact rests on in one place; without it, each check would guess at old snapshots its own way, and the version guess was wrong.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A `switch` on a document's version that upgrades it in place** (`FromJson`: `2 or 3 or … 15 => document with { Version = CurrentVersion }`) makes every older document look current to the code after it. Code that needs to know what an old one lacks must look at the data, not the number. | The same trap with a Jackson `@JsonCreator` that migrates a DTO on read. |

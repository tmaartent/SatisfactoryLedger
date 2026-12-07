# Step 159 · Near the limit, a buffer too high to fill

Ticket #152 of the spec *Pipe design risks: the first twelve checks* (#133). Branch `feat/height-checks`, on top of #154's (`feat/buffers-and-splits`).

## What was built

Two design risks that go by how high fluid reaches (BR-A22), and a number for a third:

- **Near the limit** (p. 5): fluid reaches a pipe's top at the max head lift but not at the design head lift. Its number is the **height left** before the max.
- **A buffer too high to fill** (p. 9): a fluid buffer's top (its base plus 8 m, or 12 m for an industrial one) is above the reach at it at the max head lift. Its number is how far the top is above that reach.
- **A pump without power** now says how many of its network's pipes fluid reaches at the max head lift only while unpowered pumps still lift.

No height check on a gas line. On the pipe test world: "10 wrong" (+11 m) is near the limit with 0.0 m left, "10 right" (+8 m) isn't; "17 wrong" and "18 wrong" have a buffer too high to fill, "17 right" hasn't; "6 Wrong"'s unpowered pump lifts pipes no output reaches.

## How

- **The head lift shares its reading of the snapshot:** `PipeHeadLifts.Inputs` gives each pipe piece with its top, a pump's lift and whether it carries gas, and each fluid output at its pipe's end. The map's `ToSpare` and the design risks both call it; `PipeLayout` carries what it gives (`Heights`, `Outputs`).
- **The domain works out three reaches once** (`DesignRisks.ReachesOf`): at the design head lift, at the max, and at the max with unpowered pumps lifting 0 m. Each check compares a piece's top with them.
- **The test catalog gets the Mk.1 pump** (20 m, the Docs file's): "6 Wrong" uses one, and without its lift the unpowered comparison changed nothing. It only touches snapshots that hold one: the pipe test world.

## Technical choices to overrule

- **Heights are `double`, not `Rate`:** they're estimated metres, not rates, as BR-A22's head lift has always had them. A design risk's number holds a height apart from a rate (`DesignRiskNumber.Metres`).
- **Rule 6's number is the network's,** shared by each unpowered pump on it: what all of them together lift, as the probe counted it.
- **A tolerance of 0.05 m** before a reach counts as below a top: the save's heights are floats.

## Design

- **The module that owns the concept:** the World domain (`DesignRisks`), on top of `HeadLift`. **The interface changes:** `PipeLayout` gains the head lift's inputs, `PipePart` whether it's a pipe and a buffer's top, `DesignRiskNumber` a height. `PipeHeadLifts.Inputs` is new and public.
- **Deletion test:** `PipeHeadLifts.Inputs` earns its place twice over: without it, the design risks would read pump lifts, tops and fluid outputs from the snapshot a second way. The `Reaches` record holds the three estimates the checks compare against, computed once per snapshot, not per piece.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **`short` is a keyword** (a 16-bit integer), like `unchecked` in step 154, so it can't name a variable: the code says `above`. | Java's `short` is a keyword too. |
| **Deconstructing a returned tuple:** `(List<PipePiece> heights, List<FluidOutput> outputs) = PipeHeadLifts.Inputs(…)` names both parts in one line. | Java returns a record and reads its accessors; it can't destructure a return value. |

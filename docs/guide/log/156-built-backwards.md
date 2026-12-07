# Step 156 · A pump or valve built backwards

Ticket #153 of the spec *Pipe design risks: the first twelve checks* (#133). Branch `feat/built-backwards`, on top of #150's (`feat/design-risks-endpoint`).

## What was built

Two design risks on the endpoint:

- **A pump built backwards** (p. 7): the pump pushes towards where the fluid comes from.
- **A valve built backwards** (p. 10): the valve points towards where the fluid comes from, so its limit works the wrong way.

The rule, as the probe drafted it: walking the pipe links without passing the piece, its outlet side reaches a fluid output and its inlet side none. Both sides reaching one (a loop, a build fed from both ends) isn't judged.

On the pipe test world, "14 wrong" and "21 wrong" hit; "14 right" and "21 right" don't.

## How

- `PipeLayout` gets the **links** back (the walk needs them), each pump's and valve's **outlet** (`PipePart.Outlet`, from the snapshot's `PumpsInto`), and whether a building at a pipe end **puts fluid in** (`PipeEnd.PutsIn`, from the connection's direction).
- What the snapshot knows is one `[Flags]` enum, `KnownPipeFacts`: which way a pump pushes since version 15, a pump's power and a valve's direction since 16. A check without its facts is left out, as before.
- `DesignRisks.Find` asks each piece which design risk it is on its own (`KindOf`, a `switch` on the piece), so the next checks on a single piece add one line.

## Technical choices to overrule

- **A pump without power wins over a pump built backwards:** a piece gets one kind from `KindOf`. An unpowered pump built backwards shows as unpowered; once it has power, the next snapshot shows it backwards. The test world has no such pump.
- **The step number:** 156, since 155 is #151's on its own branch.

## Design

- **The module that owns the concept:** the World domain (`DesignRisks`), as in step 154. `PipeLayout`'s interface grows by the links, the outlet and the direction of a pipe end, and `KnownPipeFacts` replaces the one bool for pump power.
- **Deletion test:** `KnownPipeFacts` replaces what would be a bool per fact; with three facts already, a set reads better than three bools that travel together.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A `[Flags]` enum:** each value a bit, combined with `|` and asked with `HasFlag`. `KnownPipeFacts.PumpDirection | KnownPipeFacts.PumpPowerAndValveDirection` is one value holding both. | An `EnumSet<KnownPipeFact>`: Java keeps flags as a set of plain enum values rather than bits. |
| **A property pattern with a `when` guard in a `switch` expression:** `{ Kind: PipePartKind.Pump } when Backwards(…) => …` matches the shape first, then the condition. | Java 21's `case Pump p when backwards(p) ->`, on a sealed type or record. |

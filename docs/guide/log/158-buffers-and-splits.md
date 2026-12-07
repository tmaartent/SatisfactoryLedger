# Step 158 · Buffers in a row, a split with an unlimited branch

Ticket #154 of the spec *Pipe design risks: the first twelve checks* (#133). Branch `feat/buffers-and-splits`, on top of #153's (`feat/built-backwards`).

## What was built

Two design risks on the endpoint:

- **Buffers in a row** (p. 9): from a side of a fluid buffer that a fluid output feeds, another buffer lies beyond it, so fluid must pass through the one to reach the other. Not on a gas line, where *a fluid buffer on a gas line* (#155) flags each buffer.
- **A split with an unlimited branch** (p. 10): of a junction's branches fluid leaves by, some have a valve and some don't; or all have a limit, and together they let less through than the network's outputs put in. Its **numbers** say which: the branches with and without a valve, or the valve limits beside what's put in, in m³/min.

On the pipe test world: "20 wrong", "23a wrong" and "23b wrong" hit; "20 Right", "23a right" and "23b right" don't. "23b wrong" says 100 m³/min of valve limits against 240 put in.

## How

- A design risk now carries **numbers** (`DesignRiskNumber`: name, value, unit), in the domain and in the response.
- `PipeLayout` gets what these checks read: a valve's **limit** (`PipePart.FlowLimit`, as `Rate`: the save stores it per second, × 60), whether a piece's network **carries a gas** (`PipePart.CarriesGas`, the head lift's own test), and what each fluid output **puts in** on paper (`PipeEnd.Rate`, as `Rate`, ADR-0004).
- What a fluid output puts in comes from the domain's buildables (`SnapshotDocument.ToWorldGraph()`): an extractor's is its **offer** (BR-A2), a machine's its production. A provider's `Production` is always empty; the first version read it and found 0 put in, so "23b wrong" didn't hit.

## Technical choices to overrule

- **A split's numbers for the first case are counts of branches**, not rates: there's no rate to compare, only which branches have a valve.
- **The step number:** 158; 155 to 157 are on other branches.

## Design

- **The module that owns the concept:** the World domain (`DesignRisks`). `DesignRisk` gains its numbers; `PipePart` and `PipeEnd` gain the facts these checks need.
- **Deletion test:** `ValveOn` walks a branch to its first valve, stopping at the next junction or buffer; without it each check that asks about a branch would walk it again.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A type pattern with a property pattern in a `switch` expression:** `Provider { Offer: { } offer } when … => offer.PerMinute` matches a subclass, takes its non-null property into a variable, and checks a condition, in one arm. | Java 21's `case Provider p when p.offer() != null && … ->`, with the property read by hand. |
| **`Aggregate` with a seed** (`ends.Aggregate(Rate.Zero, (sum, end) => sum + end.Rate)`) sums a type that isn't a number: `Sum` only knows the built-in numbers. | `stream.reduce(Rate.ZERO, Rate::plus)`. |

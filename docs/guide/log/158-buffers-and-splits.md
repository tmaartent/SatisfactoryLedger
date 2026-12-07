# Step 158 · Buffers in a row, a split with an unlimited branch

Ticket #154 of the spec *Pipe design risks: the first twelve checks* (#133). Branch `feat/buffers-and-splits`, on top of #153's (`feat/built-backwards`).

## What was built

Two design risks on the endpoint:

- **Buffers in a row** (p. 9): every path from a fluid output to a buffer passes through another buffer; the buffer behind is flagged, with how many it must pass. Not on a gas line, where *a fluid buffer on a gas line* (#155) flags each buffer, and left out before snapshot version 16, which doesn't say which lines carry a gas.
- **A split with an unlimited branch** (p. 10): of a junction's branches fluid leaves by, some have a valve and some don't; or all have a limit, and together they let less through than the network's outputs put in. Its **numbers** say which: the branches with and without a valve, or the valve limits beside what's put in, in m³/min.

On the pipe test world: "20 wrong", "23a wrong" and "23b wrong" hit; "20 Right", "23a right" and "23b right" don't. "23b wrong" says 100 m³/min of valve limits against 240 put in.

## How

- A design risk now carries **numbers**: in the domain a `DesignRiskNumber` holds a rate (`Rate`, exact, ADR-0004) or a count; the response turns it into a value and a unit (m³/min, pieces).
- `PipeLayout` gets what these checks read: a valve's **limit** (`PipePart.FlowLimit`, as `Rate`: the save stores it per second, × 60), whether a piece's network **carries a gas** (`PipePart.CarriesGas`, the head lift's own test), and what each fluid output **puts in** on paper (`PipeEnd.Rate`, as `Rate`, ADR-0004).
- What a fluid output puts in comes from the domain's buildables (`SnapshotDocument.ToWorldGraph()`): an extractor's is its **offer** (BR-A2), a machine's its production. A provider's `Production` is always empty; the first version read it and found 0 put in, so "23b wrong" didn't hit.

## Technical choices to overrule

- **A split's numbers for the first case are counts of branches**, not rates: there's no rate to compare, only which branches have a valve.
- **The step number:** 158; 155 to 157 are on other branches.

## Review

- **Standards:** the domain's numbers held `double` (ADR-0004): a `Rate` or a count now, made a display number only in the response. The checks' shared walk (`Touching`, `Fed`, `PutIntoBy`, what's put in) is one private `NetworkView`, and "left out" is applied in one place for every kind. The primer gets the two .NET points.
- **Spec:** rule 20 flagged a buffer as soon as one fed side had another buffer beyond it; it now flags a buffer every path to which passes another, as the spec words it. The gas-line case has its test, and a snapshot before version 16 leaves the rule out. A machine with two pipe ends on one network was counted twice in what's put in: each building once now.

## Design

- **The module that owns the concept:** the World domain (`DesignRisks`). **The interface changes:** `DesignRisk` gains its numbers (`DesignRiskNumber`), `PipePart` a valve's limit and whether it carries gas, `PipeEnd` its rate, `KnownPipeFacts` the gases; `PipeHeadLifts.CarryingGas` becomes public so the design risks read gas as the head lift does.
- **Deletion test:** `ValveOn` walks a branch to its first valve, stopping at the next junction or buffer; without it each check that asks about a branch would walk it again.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A type pattern with a property pattern in a `switch` expression:** `Provider { Offer: { } offer } when … => offer.PerMinute` matches a subclass, takes its non-null property into a variable, and checks a condition, in one arm. | Java 21's `case Provider p when p.offer() != null && … ->`, with the property read by hand. |
| **`Aggregate` with a seed** (`ends.Aggregate(Rate.Zero, (sum, end) => sum + end.Rate)`) sums a type that isn't a number: `Sum` only knows the built-in numbers. | `stream.reduce(Rate.ZERO, Rate::plus)`. |

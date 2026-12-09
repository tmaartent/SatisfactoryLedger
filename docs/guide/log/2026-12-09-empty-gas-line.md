# An empty line fed a gas is a gas line

Ticket #256 of spec #254, branch `feat/256-empty-gas-line` from `feat/gas-line`. BR-A22, GLOSSARY *Gas line*.

## What was built

- **The gas decision looks at what feeds an empty network** (`src/Modules/World/SatisfactoryLedger.World/Map/PipeHeadLifts.cs`, `CarryingGas`):
  - A network where any piece holds something is a gas line when one of those holds a gas, as before.
  - A network holding nothing is a gas line when any building that puts fluid into it puts out a gas as its one fluid. A misbuild fed both a gas and a liquid therefore counts as gas; a network fed by nothing stays liquid.
  - A snapshot without the gases fact still has no gas line; ticket #255 makes the checks that need it *not checked*.
- **One rule for "the one fluid a building puts out"** (`PipeHeadLifts.OneFluidPutOutBy`): an extractor's offer when it offers a fluid, otherwise the fluids the building makes, and only when there's exactly one.
  - The map's head lift and the design risks still share `CarryingGas`, so both see the same gas lines (the two translations from the snapshot stay separate: card 3).
  - **The design risks' `NetworkFluids` now asks the same rule** (`DesignRisks/SnapshotDesignRisks.cs`). It used `ProductionOf` only, which never sees an extractor's fluid: an extractor is a `Provider`, whose `Production` is empty and whose fluid is in its `Offer`. In its own `fix:` commit.

## Design

- **Owner of the concept:** the World module's translation from the snapshot; `PipeHeadLifts.CarryingGas` is the one gas decision. Its interface is unchanged (a snapshot in, the gas line pieces out).
- **New:** `OneFluidPutOutBy(Buildable?, fluids)`. Deletion test: deleting it puts the same switch back in two places (the gas decision and `NetworkFluids`), which had already drifted apart over extractors, so it earns its place.
- **The test world helper** `PipeTestWorld.EmptiedAndFed(sign, fluids…)` empties a sign's network and swaps its water extractor for one extractor of each fluid given, with nitrogen known as a gas.

## Tests

- **Design risks from a snapshot** (`DesignRisksTests`):
  - "20 wrong" emptied and fed nitrogen: the only kind on it is *a fluid buffer on a gas line*; before the fix it had *buffers in a row* and the head lift kinds, as a liquid line.
  - The same fed nitrogen and water: still a gas line.
  - "6 Wrong" emptied and fed water, or fed by nothing: still *a pump without power*, so a liquid line.
- **The map's head lift** (`HeadLiftMapTests`): "20 wrong" emptied and fed nitrogen has no head lift status; fed water it has one.
- The nitrogen-filled "20 wrong" tests and the rest of the World tests pass unchanged, so a snapshot with the gases fact reports what it did.

## .NET points

- **A collection expression in each arm of a `switch` expression** takes its type from the variable it goes into: `List<ItemId> made = building switch { … => [offer.Item], … => [] }`. With `var made = …` it wouldn't compile, as no arm has a type. Java's `switch` would need `List.of(…)` in each arm.
- **`OfType<ItemId>()` drops the nulls** from the feeders' fluids in `NetworkFluids` (primer: *`OfType<T>()` drops nulls*).
- **`[InlineData]` with no arguments** fills a `params string[]` parameter with an empty array, so one theory covers "fed water" and "fed by nothing".

## Technical choices to overrule

- **Where the one-fluid rule lives:** in `PipeHeadLifts`, beside `CarryingGas`, as a public static the design risks call. The pipe network module of #257 may be a better home.
- **`NetworkFluids` counts an extractor's fluid** now, so a consumer on a network fed only by an extractor takes that fluid rather than its first demanded one. No test shows the difference on the Pipe Test World; it is a `fix:` commit of its own.
- **A network holding anything decides by what it holds**, even when what it holds is a liquid and a feeder makes a gas: the save's contents win over the feeders.
- **No test of a machine feeding a gas:** the rule for machines is the one the design risks already used (`ProductionOf`); the Pipe Test World's catalog has no recipe that makes a gas.
- **The gas decision builds its own `WorldGraph`** to read the feeders, so the map builds one per request; it was built already for the design risks.

# Review fixes for the gas line

The code review findings of spec #254 (tickets #255-#257), branch `fix/254-review` from `feat/gas-line`. One revert, one test and three refactors; the owner sees no change from the refactors.

## What changed and why

- **The design risks no longer count an extractor's fluid among what feeds a network** (`revert:` of 2240939). That commit made `SnapshotDesignRisks.NetworkFluids` ask `PipeHeadLifts.OneFluidPutOutBy`, which also reads a provider's `Offer`. It changed which fluid a pipe end is given, which story 15 of #254 rules out ("nothing else changes"). The owner reverted it. The gas line decision keeps its own use of `OneFluidPutOutBy`: an extractor of a gas still makes an empty line a gas line (BR-A22). Whether the design risks should count an extractor's fluid too is held in **#262**.
- **A pump that lifts nothing has a hand-made gas line case** (`GasLineTests`): the same level line with one pump reports the kind as a liquid line and leaves it out as a gas line, like the other twelve kinds. It was shown able to fail: with the head lift's gas skip (`HeadLift.Reaches`) and the gas line's early `yield break` in `DesignRisks.PumpsThatDoNothing` both taken out, the gas case goes red. Either one alone keeps it green, so both guard the kind.
- **A design risk request builds the world graph once.** `PipeHeadLifts.CarryingGas` takes the graph its caller built, and `PipeHeadLifts.Inputs` takes the gas line pieces instead of working them out again. Before, a request built the graph three times (`LayoutOf`, and `CarryingGas` twice). The map's head lift builds its own, once.
- **The feed line walk runs only when a check needs it**, as before the pipe network refactor: `FeedLineDips` is a `Lazy<T>` read only for a segment of a liquid network. The heaps, the full tree's trunk and the other per-network results already return early, and stay as they are.
- **`DesignRiskKinds.NotCheckedBecause` reads as one sentence.** The validity check names the facts that have a reason (`FactsWithAReason`) instead of folding them away with `Aggregate`, and the closing words sit in the sentence instead of an `ImportAgain` constant. Every sentence reads as before.
- **`PipeNetwork`'s public members all have a caller in `src/`**, so none was removed: `TryGetPart` is read by the walk to a branch's valve (`DesignRisks.ValveOn`), `PutIntoBy` by a backwards pump or valve (`DesignRisks.IsBackwards`).

## Left as they are

- **"Held or fed fluids" is worked out twice**, once by the gas line decision (`PipeHeadLifts.CarryingGas`) and once by the design risks (`SnapshotDesignRisks.NetworkFluids`), and **the design risks call map code for the gas line.** Merging the two translations is card 3 of the architecture review; doing it here would bring back what the revert takes out, since the two now differ on purpose in how they read an extractor.

## Design

- **Module:** the World module's translation from the snapshot (`SnapshotDesignRisks`, `PipeHeadLifts`) and the World domain's design risks (`DesignRisks`, `DesignRiskKinds`).
- **Interface:** `PipeHeadLifts.CarryingGas` gains the graph and `Inputs` the gas line pieces; both are `internal` to the World module. `DesignRisks.Find` and `NotCheckedBecause` are unchanged.
- **Deletion test:** nothing new was added.

## .NET points worth noticing

- **A `Lazy<T>` local handed to a method** (`DesignRisks.PartRisks`) defers a walk until the first `.Value`, and a `&&` before it decides whether that read happens. Java: a `Suppliers.memoize` passed in. See the primer.
- **A subset check on a `[Flags]` enum:** `(missing & ~FactsWithAReason) != KnownPipeFacts.None` says `missing` holds a bit no reason covers. Java: `!known.containsAll(missing)` on an `EnumSet`. See the primer's *A set difference on `[Flags]`*.

## Technical choices to overrule

- **The new test sits in `GasLineTests`' theory**, next to the other kinds' cases. `PumpOnAGasLineTests` already had a gas-only assertion on the same line; it stays, as it states BR-A25's "never also".
- **`Inputs` takes the gas line pieces**, not the graph, so a request decides the gas lines once.

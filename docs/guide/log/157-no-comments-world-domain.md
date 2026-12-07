# Step 157 · No comments in World.Domain

Ticket #139 of spec #134 (no comments, ADR-0036). `SatisfactoryLedger.World.Domain` and `SatisfactoryLedger.World.Domain.Tests` hold no comment any more: about 1,800 lines out, 118 files off `comment-allowlist.txt`, and 40 business rules off `untested-rules.txt`. Branch `refactor/no-comments-139`, three `refactor:` commits, one per part of the project.

## What changed

- **Comments out**, in three commits: the flow, tracing and pipes (with `SteadyStateTests`, `WorldFlowTests`, the trace tests and `HeadLiftTests`); the arrangement (with its six test classes); the rest (buildables, the factory definition and handovers, inventories, drones, and their tests). Every comment in the batch was a whole line (`//` or `///`): no trailing comment, no `/* */`, no `<inheritdoc/>` to keep.
- **No rename reached the contract or the database.** The domain types aren't stored or sent as they are: `NetworkToDocument`, `AnalysisReadings`, `BuildableDocument` and the arrangement documents map them by position, so no migration, no client regeneration and no regenerated analysis fixture was needed. The renames that a comment explained, all inside World.Domain and its tests:

| Before | After | What the comment said |
|---|---|---|
| `FluidOutput.HeightMetres` | `PipeEndHeightMetres` | the height of the pipe's end there |
| `FlowReadings(…, bottlenecks, spare, unknownSupply, into)` | `offeredMoreAtBottlenecks`, `spareByProvider`, `deliveredByUnknownSupply`, `flowingInto` | per bottleneck what's offered on top; per provider what it could deliver more; … |
| `SteadyState.Settle` | `NoDifference` | a difference smaller than this is no difference |
| `SteadyState.Forms` (`[false, true]`) | `SolidsThenFluids` | solids, then fluids: `true` means fluid |
| `Solver.Both` | `CarriedBetween` | a connection carries what both its ends allow |
| the board's sides `0`–`3` | `South`, `East`, `North`, `West` (constants in `Board`) | sides of a square: 0 south, 1 east, 2 north, 3 west |
| `BeltRouter.Tries` | `MostTries` | how often the belts are laid at most |
| `Distance` (router, problem) | `TwiceTheDistance` | twice the distance along the grid between the centres |
| `Distance` (supply lines) | `HalfSquaresApart` | how far apart, in half squares |

- **Rule traits.** Every `BR-…` a comment named was on code a test already covers, so no new test was needed; the trait went on the tests that check the rule:
  - **per test**, where a class checks several rules: `SteadyStateTests` (its section headers named them), `WorldFlowTests`, `BuildableRatesTests`, `FactoryDefinitionTests`, `FactoryHandoversTests` (inputs side BR-A19, outputs side BR-A18), `FlowReadingsTests` (BR-A17 on top), `SupplyLinesTests`;
  - **on the class**, where every test checks one rule: `HeadLiftTests` (BR-A22), `InventoryTests` (BR-A7), `DroneRouteTests` and `DroneRefuellingTests` (BR-A16), `InputSourcesTests` (BR-A19), `OutputDestinationsTests` (BR-A18), `FlowReadingsTests` (BR-A23), `ShortageTraceTests` and `MoreCapacityTests` (BR-A20), `BlockageTraceTests` (BR-A21), `ArrangementProblemTests` (BR-O1), the router, floor, routed belt, supply belt and supply line tests (BR-O2).
  - Rules off the untested list: BR-A1 to BR-A14, BR-A16 to BR-A23, BR-B11, BR-O1, BR-O2, BR-S1, BR-S3, BR-S4, BR-S5, BR-S11, BR-W1 to BR-W4, BR-W8 to BR-W11, BR-W13, BR-W14.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/**`, `tests/SatisfactoryLedger.World.Domain.Tests/**`, `comment-allowlist.txt`, `tests/SatisfactoryLedger.ArchitectureTests/untested-rules.txt`, `docs/guide/primer.md` (Testing).

## Technical choices to overrule

- **Traits for rules no comment named.** BR-A20, BR-A21, BR-A23, BR-O1, BR-O2, BR-W13 and BR-W14 were named only by a date ("decided 2026-11-20") in this batch, but their tests are plainly theirs, so they carry them now. Their tickets for the untested list are done by this step.
- **`[Fact]` first, then `[Trait]`**: the trait reads as a label on the test, under what makes it one.
- **Renames stay where a comment explained a name the code didn't.** A doc comment that only restated a good name (`TraceCause.TooFewProducers`, `FuelBurn.NotKnown`) went without a rename. `Burns` (the fuel items a station burns) kept its name: it runs through the save reader, the snapshot documents and the analysis documents, a contract rename for a name that reads fine.
- **The in-test notes went too** ("The smelter makes 30 ingots at full speed; the constructor needs 60"): the test names and the numbers in the arrange step carry the scenario.
- **The `FlowText` fixture format lost its description.** The parser is the format now; the fixture is test-only.

## Design

- **The module that owns the concept:** World.Domain; no interface changes beyond the renames above. `FlowReadings`' constructor keeps its parameters and order.
- **Deletion test:** the four side constants in `Board` pass it: each replaced a bare number in four switches and the anticlockwise walk (`side is North or West`). Nothing else new.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A trait on the class** applies to every test in it, and a test can stack several with the same name; `--filter Rule=BR-A22` runs a class-level trait's tests (primer: A trait on the class). | JUnit 5's `@Tag` on a class is inherited by its methods, and `@Tag` repeats on a method. |
| **`private const int` in a pattern:** `side is North or West` and `South => y > 0` in a `switch` use constants as patterns, so the numbers get names without an `enum` and its casts. | A `switch` on an `int` takes `case NORTH, WEST ->` with `static final int` constants too, but no `is … or …` pattern outside a switch. |

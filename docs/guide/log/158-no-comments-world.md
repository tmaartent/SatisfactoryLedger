# Step 158 · No comments in the World module and World.Contracts

Ticket #140 of spec #134 (no comments, ADR-0036). `SatisfactoryLedger.World`, `SatisfactoryLedger.World.Contracts` and `SatisfactoryLedger.World.Tests` hold no comment any more: about 1,300 lines out, 177 files off `comment-allowlist.txt`, and BR-A15 off `untested-rules.txt`. Branch `refactor/no-comments-140`, one `refactor:` commit.

## What changed

- **Comments out** of the module's analysis, arrangement, factories, map and snapshots, of every contract document, and of the World tests. Every comment was a whole line (`//` or `///`).
- **No rename reached the contract or the database.** Removing the doc comments left `api/openapi.json` as it was (the build writes it, and it didn't change), so no client regeneration, no migration and no regenerated analysis fixture. The contract's `<param>` comments mostly said a unit or when a value is null (`Capacity`: per minute; `Utilisation`: between 0 and 1); they went without a rename.
- **Numbers a comment explained got names**, all private to the module:

| Where | Before | After |
|---|---|---|
| `ArrangementEndpoints` (request defaults) | `48`, `32`, `2`, `0.5`, `32`, `60` | `SixFoundationsMetres`, `FourFoundationsMetres`, `DefaultTogether`, `HalfABeltBetweenFactories`, `StackOfSixteenBeltsMetres`, `DefaultSeconds` |
| `WorldArrangement` (a spot's entry) | `2` | `SquaresBesideAnEntry` |
| `MachineMatch` | `100` | `RebuiltWithinCentimetres` |
| `SnapshotAnalysis` | `Decimals` | `MeaningfulDecimals` |

- **Rule traits.** Every `BR-…` a comment named was on code a test already covers, so no new test was needed:
  - **on the class**, where every test checks one rule: `ClaimedMachinesTests` (BR-W5), `DronePortFindingsTests` and `DroneSnapshotTests` (BR-A16), `FactoryAnalysisTests` (BR-A14), `FactoryInputsTests` (BR-A19), `FactoryOutputsTests` (BR-A18), `FactoryTracesTests` (BR-W3, BR-W4, BR-W11), `GeneratorFactoryTests` (BR-W2), `GeneratorFindingsTests` (BR-A15), `GeneratorSnapshotTests` and `UploaderSnapshotTests` (BR-A8), `SnapshotAnalysisTests` (BR-A9, BR-A11 to BR-A13), `SnapshotFactoriesTests` (BR-W5, BR-W11), `StockFindingsTests` (BR-A17), `WorldArrangementTests` (BR-O1);
  - **per test**: `SnapshotDocumentTests` (BR-W10 on the unknown recipe tests, BR-A7 on the inventory tests, BR-W9 on the extractors' offers, BR-A6 on the pipe network tests; its section headers named the first two), `WorldMapTests` (BR-A22 on head lift, BR-W1 on providers, BR-W8 on consumers), `WorldArrangementTests` (BR-O2 on the supply line tests), `DroneSnapshotTests` (BR-A9), `GeneratorSnapshotTests` (BR-A17), `SnapshotAnalysisTests` (BR-A10).
  - Rule off the untested list: **BR-A15**, the only one the batch named that no test carried.

Files: `src/Modules/World/SatisfactoryLedger.World/**`, `src/Modules/World/SatisfactoryLedger.World.Contracts/**`, `tests/SatisfactoryLedger.World.Tests/**`, `comment-allowlist.txt`, `tests/SatisfactoryLedger.ArchitectureTests/untested-rules.txt`.

## Technical choices to overrule

- **No contract renames for units.** `Capacity`, `Utilisation`, `StockMinutes` and the like keep their names: renaming them to `CapacityPerMinute` and so on would change the stored analyses, the API and the web client for names that read fine on the page that shows them.
- **BR-S** (a comment in `WorldArrangement` on supply lines) is no rule id; the supply lines are BR-O2, whose trait their tests carry.
- **BR-A1, BR-A3, BR-A4 and BR-A5**, named on contract documents, stay carried by the World.Domain tests (step 157); World.Tests has no test of those documents alone.

## Design

- **The module that owns the concept:** World; no interface changes. The named constants are private.
- **Deletion test:** each constant replaces a bare number that a comment explained; nothing else new.

## .NET points

Nothing new beyond step 157: class-level and stacked `[Trait("Rule", …)]` (primer, Testing: A trait on the class).

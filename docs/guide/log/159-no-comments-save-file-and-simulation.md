# Step 159 · No comments in World.SaveFile and World.Simulation

Ticket #141 of spec #134 (no comments, ADR-0036). The save-file adapter (`SatisfactoryLedger.World.SaveFile`), the analysis service's solver (`SatisfactoryLedger.World.Simulation`) and their two test projects hold no comment any more: about 570 lines out, 43 files off `comment-allowlist.txt`, and BR-A15 off `untested-rules.txt`. Branch `refactor/no-comments-141`, one `refactor:` commit.

## What changed

- **Comments out.** Every comment in the batch was a whole line (`//` or `///`): no trailing comment, no `/* */`, no directive to keep. The section headers in `SaveFileReaderTests` and `FindingsEndToEndTests` went too, and so did `TestWorldSave`'s drawing of the test world: the step logs that built it (07, 14, 23) describe it.
- **No rename reached the contract or the database.** The renames are all private or internal; the public records the adapter hands to World (`SavedWorld`, `SavedLogistics`, `SavedBuildable`, …) keep their names, which read fine without their comments. No migration, no client regeneration, and `AnalysisFixturesTests` passes on the stored analyses as they were, so none was regenerated.

| Before | After | What the comment said |
|---|---|---|
| `ItemsOnConnections.Both` | `CarriedBetween` | a connection carries what both its ends allow |
| `ItemsOnConnections.Asked` | `AskedPerMinuteOfUnknownSources` | per source of unknown rate, how much is asked a minute |
| `LinearProgramme.Circling` | `PenaltyPerFlowAgainstCircling` | against flows that circle for nothing |
| `1e-9` in `LinearProgramme.Keep` | `RelativeSlackForTheNextObjective` | a relative slack of 10⁻⁹ for the objective after it |
| `ArrangementDocuments.Placements` | `MostPlacements` | how many placements are tried at most |
| `Left`, `Crossings` | `BeltsAndPipesLeftOver`, `LastResortCrossingsOf` | how many belts and pipes a routing left over; how many last-resort crossings it needed |
| `unloads` (save reader) | `stationUnloads` | only for stations |
| `StartsWith("SnapOnly")` | `IsSnapPointThatCarriesNothing` | snap points hold up belts and pipes; they carry nothing |
| `?? 0` for a pipe network's id | `NetworkIdTheGameLeavesOut` | the game leaves the default out, so network 0 has no id |
| `C(…)` in `ConnectionBuilderTests` | `OwnerPort(…)` | a connector "owner.port" |

- **Rule traits.** Each `BR-…` a comment named in the batch now sits on a test that covers that code:
  - **new tests** in `RunningStartTests`, for the rules `LinearProgramme`'s doc comment listed and no running-start test carried: BR-A2 (no more from a provider than it offers), BR-A3 (no more on a belt than it carries; a product with no line of its form holds the machine at 0), BR-A4 (a smart splitter's rules), BR-A9 (an unknown source gives only what the machines it reaches ask), BR-A16 (a drone port of known rate), BR-A17 (a machine on stock) and BR-W10 (a machine without a known recipe). They describe what the code already does, so each passed at once; `BR-A1` and `BR-A7` went on the two tests that were there;
  - **per test** on `SaveFileReaderTests` (BR-W1 for stations that unload, BR-W8 for those that load, BR-A6, A7, A8, A9, A16, A17, A22), `GameClassesTests`, `TestWorldFactoryTests` (BR-W3, BR-W4), `TestWorldFlowTests` (BR-A1, A4 to A7, A9 to A11, A13, A16, W8) and `FindingsEndToEndTests` (BR-A15 for the generators, BR-A17 for machines on stock, BR-A11);
  - **on the class** for `ConnectionBuilderTests` (BR-A6) and `DroneRoutesTests` (BR-A16).
  - Off the untested list: BR-A15, which only `FindingsEndToEndTests`' doc comment named.

Files: `src/Modules/World/SatisfactoryLedger.World.SaveFile/**`, `src/Modules/World/SatisfactoryLedger.World.Simulation/**`, `tests/SatisfactoryLedger.World.SaveFile.Tests/**`, `tests/SatisfactoryLedger.World.Simulation.Tests/**`, `comment-allowlist.txt`, `tests/SatisfactoryLedger.ArchitectureTests/untested-rules.txt`.

## Technical choices to overrule

- **The save format's notes are gone with the comments.** `SaveFileReader` explained the save's properties (`mPrefabTextElementSaveData`, the conveyor chains' rings, which pump port pushes); the property names stay in the code as strings, and the tests on the test worlds pin what they mean. Nothing was moved to a fixtures README.
- **The new running-start tests are characterisation tests:** they carry rules for code that was already there, so there was no red step.
- **Public record names kept** (`Burns`, `Contents`, `LooseEnds`, `PumpsInto`, `FlowLimit`): they flow into the snapshot documents, and they read well.

## Design

- **The modules that own the concepts:** World.SaveFile (the anti-corruption layer over the save) and World.Simulation (the solver behind the analysis service). No interface changes: every rename is private or internal.
- **Deletion test:** `IsSnapPointThatCarriesNothing` and the three constants each name one literal used once; inlined again, they'd need the comment back, so they stay.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **`private const` for a magic number** (`RelativeSlackForTheNextObjective = 1e-9`): a compile-time constant, inlined at each use, so naming it costs nothing at run time. | A `private static final double` is the same, and `javac` inlines it too. |
| **`[Trait("Rule", …)]` on a characterisation test:** `dotnet test --filter Rule=BR-A9` runs every test of a rule across the solution, the save reader's and the solver's alike. | JUnit 5's `@Tag("BR-A9")` with `--include-tag`. |

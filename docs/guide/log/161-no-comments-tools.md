# Step 161 · No comments: the tools

Ticket #143 of spec #134 (no comments, ADR-0036). The three tools, the eval runner (`Assistant.Evals`), the pipe probe (`PipeProbe`) and the map extractor (`MapExtractor`), and the test projects of the first and last, hold no comment any more. Their 73 files are off `comment-allowlist.txt`. Branch `refactor/no-comments-143`.

## What changed

- **Comments out,** some 590 lines over 73 files, nearly all `///` summaries. What they said is in ADR-0035 (the eval set: checks, guardrails, pooled keep or drop, the confirm run, the closing paragraph), ADR-0015, ADR-0020 and ADR-0032 (the map extractor's tables), and step logs 151 and 152 (the probe's rules).
- **Names that took over from a comment:**

  | Where | Was | Now |
  |---|---|---|
  | `SmallWorld` | `Unused`, `Into` | `UnusedSupply` (the glossary's term), `FlowingInto` |
  | `EvalCatalog` | `ContainerSlots` | `StorageContainerSlots` |
  | `ExplanationChecks`, `PlainWords` | regexes `Position()`, `Entry()` | `PositionInWords()`, `NextGlossaryEntry()` |
  | `EvalGuardrails`, `PooledRate` | `Rounding` | `ResultsRounding` |
  | `TimedChatClient` | `Take()` | `TakeLatencies()` |
  | `OllamaContainer` | `Image`, `VolumePrefix`, `VolumeSuffix`, `// docker run --gpus all` | `AppHostImage`, `AppHostVolumePrefix`, `AppHostVolumeSuffix`, `WithAllGpus` |
  | the runner's `Program` | `previous`, `Report`, `GetDirectoryName(GetDirectoryName(path))` | `previousCommittedRun`, `ReportGuardrails`, `runsFolder` and `featureFolder` |
  | `EvalRunner` | `fingerprint` | `fingerprintOfEveryCase` |
  | `GameMap` | `MapTextures`, `IconSize`, `new FAesKey(new byte[32])` | `SlicedMapFolder`, `IconSizePixels`, `UnencryptedFilesKey` |
  | `UsmapPatcher` | `Skip(8); // name and super struct` and the like | `Skip(StructNameAndSuperStructBytes)`, one constant per field skipped |
  | `PipeWorld`, `PipeReach` | `SignReach`, `Side`, `BufferHeight`, `* 60` | `SignReachMetres`, `ReachedWithoutPassing`, `BufferHeightMetres`, `* SecondsPerMinute` |
  | `FlowRules`, `HeadLiftRules`, `TopologyRules` | `Dip`, `Level`, `Tolerance`, `FullMk2` | `InputPipeDipMetres`, `LevelWithinMetresOfEachOther`, `FloatHeightToleranceMetres`, `Mk2CapacityPerMinute` |
  | `UsmapPatcherTests`, `MapArtTableTests` | trailing `// enums`, `// array dim`, the capture actor's numbers | named constants (`NoEnums`, `ArrayDimensionOne`, `GameCaptureActorX`, …) |

- **One test split:** `ResourceNodeTableTests`' `RP_Inpure` row, whose comment said it was the game's own spelling, is its own test, `The_game_s_own_spelling_of_impure_is_translated`.
- **Nothing reached the API contract or the database:** no rename is stored or sent, so no migration and no client regeneration. The eval runs' JSON keeps its names: every record it serialises (`EvalRun`, `CaseResult`, `AnswerResult`, `Judgement`, `Baseline`, the `Check` enum) is unchanged.
- **No test written for a rule,** and `untested-rules.txt` is unchanged: see the first choice below.

Checked: `dotnet test` over the solution; `--regrade` of the newest committed run writes the same run back (only its line endings differ); the probe runs over the pipe test world.

## Technical choices to overrule

- **The tools' `BR-…` references got no `Rule` trait.** There were three: BR-A12 and BR-A13 on `SmallWorld.Bottleneck` and `.Unused`, and BR-A22 across the pipe probe. Neither tool carries those rules: `SmallWorld` sets by hand the findings the World module's analysis gives, and the probe sets variants of the World module's head lift beside each other (`ReachScenario.Today` is the app's, `PipeReach` a copy of `HeadLift.Reaches`). A trait on a tool's test would mark BR-A12, BR-A13 and BR-A22 as tested while the code that holds them isn't, which is what the coverage check exists to catch. The rules stay on the list for the World batches' tests (`HeadLiftTests` and the analysis tests). The probe also has no test project; a test of `PipeReach` against `HeadLift` on the pipe test world would be the one to add, if the probe's copy is kept.
- **The probe's report still prints `today (BR-A22)`:** a string the probe writes, not a comment.
- **The `.csproj` comments stay:** project files are config, out of the ban's scope.
- **The comments went by script, the renames by hand:** a script deleted every line that was only a comment (not inside a raw string), then the diff was read to find the comments that explained a name. Trailing comments were done by hand.

## Design

- **The module that owns the concept:** each tool owns its own names; no interface outside a tool changes. The `Check` names and the run records are the eval results' file format, so they stay as they are.
- **Deletion test:** the new constants (`UsmapPatcher`'s byte counts, `PipeWorld.SecondsPerMinute`, `GameMap.UnencryptedFilesKey`) and `OllamaContainer.WithAllGpus` each name one fact the comment used to state; inlined again, the fact would need its comment back.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A `const` built from other consts** (`CustomVersionBytes = GuidBytes + 4`) is folded by the compiler; it can be used in a `case` label, as `case > LastKnownProperty` is. | A `static final int` of constant expressions is a compile-time constant too, and allowed in a `switch` `case`. |
| **A method group as a delegate:** `.WithCreateParameterModifier(WithAllGpus)` passes a `private static void` method where an `Action<CreateContainerParameters>` is expected. | A method reference, `this::withAllGpus` or `OllamaContainer::withAllGpus`, for a `Consumer<…>`. |
| **`decimal` doesn't mix with `double`:** `perSecond * SecondsPerMinute` needs `(double)perSecond` when the constant is a `double`, while `* 60` (an `int`) worked with either. | `BigDecimal` doesn't mix with `double` either, but needs `multiply(…)` at all; C#'s `decimal` has operators, only no implicit conversion to `double`. |

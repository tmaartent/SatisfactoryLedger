# Step 166 · Review fixes on the no-comments branch

The code review of spec #134 (no comments, ADR-0036) on its integration branch `refactor/no-comments`. Branch `refactor/no-comments-review`. No rename here reaches the API contract or the database.

## Spec fixes

- **Inline styles are checked.** The spec says "inline templates and styles included"; the ESLint rule read only inline templates. `web/eslint-rules/no-comments.js` now also scans the `styles` of a `@Component` (a template string, a string, or an array of them) for SCSS comments, `//` and `/* */`, skipping strings and `url(...)`, the same way `CommentFinder` scans `.scss` files in the architecture tests. Chosen over the architecture test because the rule already owns everything inline in a `.ts` file, and the error lands on the line in the editor. Three `RuleTester` cases in `no-comments.test.js`.
- **The migration test reads through the API.** `CatalogMigrationTests` read the renamed pump column back through `ICatalogQueries`. No endpoint returns pumps, so the test now goes the way a pump's head lift reaches a user: it imports the catalog, migrates down to before the rename, seeds both pumps in the old shape (`head_lift_metres`, 100 m above the game), migrates up, imports `PipeTestWorld.sav` and reads a pipe after a pump on `GET /world/snapshots/{id}/map`: its `headLiftToSpare` is 100 m more than with the game's pumps (7 → 107).

## Renamed

| Was | Now | Where |
|---|---|---|
| `WorldCallAttemptWithRoomForABigWorld` | `WorldCallAttemptTimeout` | `AnalysisService.cs` |
| `LongestArrangementWithRoom` | `ArrangementTimeout` | `AnalysisService.cs` |
| `ApostrophesAsWrittenNotForHtml` | `PromptJson` | `ExplanationPrompt.cs` |
| `DefaultTogether`, `DefaultSeconds`, `HalfABeltBetweenFactories` | `DefaultTogetherWeight`, `DefaultSolveSeconds`, `DefaultSpotWeight` | `ArrangementEndpoints.cs` |
| `MostTries` | `RoutingAttempts` | `BeltRouter.cs` |
| `MostPlacements` | `PlacementSeeds` | `ArrangementDocuments.cs` |
| `NoDifference` | `Epsilon` (`Tolerance` was taken in `SteadyState`) | `SteadyState.cs`, `Solver.cs` |
| `npmPassesTheRestToTheScript`, `everyNetworkThePcIsOn` | `npmScriptArguments`, `allInterfaces` | `AppHost.cs` |
| `South`/`East`/`North`/`West`/`Lift` as ints 0–4 | a `file enum Side`, with `Compass` for the four that are directions | `BeltRouter.cs` |
| `ResultsRounding` twice | `EvalRun.RateRounding`, next to the rounding it allows for (`RateDecimals`) | Evals `Results/` |
| `NoCommentTests.FilesUnder`, `RuleCoverageOverTheTreeTests.TestSources`/`IsUnder` | one `Repository.FilesUnder`, skipping `bin`, `obj`, `node_modules` | Architecture tests |

## Skipped

- **`SolidsThenFluids`**: it says what it holds and in what order, and `foreach (bool fluid in SteadyState.SolidsThenFluids)` reads as it runs.
- **`NamesSuggestedOnAMiss`**: short, and it already says what it is for: how many names a miss suggests.

## .NET points

- **`file enum`**: like `file sealed class Board`, a type visible in its own file only, which is what makes the enum cheap: nothing outside `BeltRouter.cs` changes. Java has no file scope; the nearest is a package-private nested enum.
- **Enum arithmetic needs casts**: C# enums are numbers underneath (unlike Java's objects), so `<` and `++` work on them, but `%` and array indexes take `(int)side`.

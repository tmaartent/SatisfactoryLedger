# Step 160 · No comments: the hosts and services

Ticket #142 of spec #134 (no comments, ADR-0036). The analysis service, the API host, the AppHost, the service defaults, the shared kernel, the MCP server and the Assistant, with the API integration tests, the architecture tests and the test projects of the Assistant, the MCP server and the shared kernel, hold no comment any more. Their 124 files are off `comment-allowlist.txt`. Branch `refactor/no-comments-142`.

## What changed

- **Comments out,** some 540 lines over 124 files, mostly `///` summaries. What they said is in ADR-0018 and its amendment (inline delivery, one message at a time, the retries for an hour), ADR-0030 and ADR-0035 (the Assistant and its fingerprint), ADR-0007, ADR-0019, ADR-0033 and the step logs (99 for the integration contracts, 137 and 142 for the prompt's simplifications). The Aspire template's own comments in `ServiceDefaults`, commented-out code included, went too.
- **A `#pragma` lost its text:** `ChatModelSetup`'s `#pragma warning disable EXTEXP0001 // Experimental in 10.10; …`. The primer's entry on experimental APIs now says a directive carries no text.
- **Names that took over from a comment:**

  | Where | Was | Now |
  |---|---|---|
  | `AnalysisService` | `"https+http://"`, `FromMinutes(2)`, `FromMinutes(4)`, `FromMinutes(15)`, `Repeat(FromMinutes(5), 12)`, `configureWorld` | `HttpsThenHttp`, `WorldCallAttemptWithRoomForABigWorld`, `WorldCallAttemptWithRoomForABigWorld * 2`, `LongestArrangementWithRoom`, `EveryFiveMinutesForAnHour`, `configureWorldClientForTests` |
  | the API's `Program` | `!= "GetDocument.Insider"`, `badRequest` | `buildTimeOpenApiGenerator`, `generatingOpenApiWithoutDatabaseOrRabbitMq`, `clientMistakeThrownInDevelopment` |
  | `AppHost` | `"16384"`, `"--"`, `"0.0.0.0"` | `contextTokensForALargeTrace`, `npmPassesTheRestToTheScript`, `everyNetworkThePcIsOn` |
  | `ExplanationPrompt` | `NoneSet`, `Way`, `Kind`, `new JsonSerializerOptions { Encoder = … }` | `NoRecipeSetAtItsMachines`, `PathAsASentence`, `MachinesAskedAbout`, `ApostrophesAsWrittenNotForHtml` |
  | `FindingExplainer` | `note`, the "no start" test, `paragraphs` | `traceAnswersItself`, `aModelGivenNoCauseWouldMakeOneUp`, `oneParagraphPerStart` |
  | `ChatModelSetup` | `LocalConnection` | `LocalModelConnectionName` |
  | `GameData` (MCP) | `Suggestions` | `NamesSuggestedOnAMiss` |
  | `SnapshotChoice` (MCP) | `snapshots` | `newestFirst` |
  | `SourceLayoutTests` | `Exceptions` (path to namespace, the reason a comment), `!declared.Success` | `OtherNamespaces` (path to namespace and reason), `topLevelStatements` |
  | `ModuleBoundaryTests` | `@"\.Persistence\.Migrations$"`, `The_save_file_reader_is_where_the_library_is_used`, `The_linear_programme_is_where_OR_Tools_is_used` | `MigrationsEfGeneratesAsPublic`, `…_uses_the_library_so_the_rule_above_is_not_vacuous`, `…_uses_OR_Tools_so_the_rule_above_is_not_vacuous` |
  | `EvalToolTests` | `App`, `Allowed` | `AppAssembliesTheToolCouldReach`, `NamespacesTheToolMayRead` |
  | `FakeLedgerApi` | `Handler()` | `NewHandler()` |
  | the integration tests | `UnreachableCalls = 5`, `100_000` | `MoreThanTheWorldClientsOwnRetries`, `HundredKilometresSoTheAreaHoldsOnePlot` |

- **Nothing reached the API contract or the database:** every rename is a private name, a local, a parameter or a test. The MCP server's records (`LedgerApi/*Response`, `Answers/*`) are what it reads from the API and writes to a model, so they keep their names; `api/openapi.json` is unchanged. No migration, no client regeneration.
- **Rules carried by tests.** The API integration tests run the real World module behind the API, so a test there that checks a rule carries it:

  | Rule | Tests |
  |---|---|
  | BR-A7 | **new:** `A_smelter_whose_output_slot_has_room_for_its_next_batch_runs_and_is_not_output_blocked` (Smelter A of the test world: 98 of 100 in its slot, so it runs) |
  | BR-A11 | `The_analysis_of_a_snapshot_counts_its_machines_by_how_they_run`, `A_machine_below_100_percent_comes_with_its_cause_…`, `The_findings_list_every_machine_the_running_ones_last` |
  | BR-A13 | `Unused_supply_says_what_a_provider_could_deliver_more` |
  | BR-A20, BR-A21 | the shortage trace, and the blockage trace of machines not held back |
  | BR-W2 | defining a factory by its machines, a generator as one of them |
  | BR-W4 | `A_traced_factory_lists_its_outputs_and_inputs` |
  | BR-W5 | a machine of one factory refused in another, when defined and when edited |
  | BR-W10 | every import kept; a save with unknown recipes still imported |
  | BR-W11 | traced in snapshots before and after it was defined; listed per world |

  BR-A7, A11, A13, A20, A21, W2, W4, W10 and W11 are off `untested-rules.txt`.

Checked: `dotnet test SatisfactoryLedger.slnx`, all green, before and after merging the integration branch.

## Technical choices to overrule

- **Not every `BR-…` reference got a trait.** The MCP server's (BR-A11, A12, A17, A20, A21, W2, W3 on records and tools) and the Assistant's (BR-A11, A20, A21 on `HeldBack`) name rules those types present, not rules they implement: a trait on their tests would mark the rule tested where it isn't held. The integration tests' class summaries named BR-A9 and BR-A12 too, but no test there checks either, so they stay on the list for the World batches.
- **The BR-A7 test is a characterization test:** it passed on its first run, as the behaviour exists. Its expected values come from the save (Smelter A's slot), not from the code.
- **The reason of `SourceLayoutTests`' one exception is a tuple's second field,** as the spec asked ("the entry's value"), rather than a record of its own.
- **Pre-existing double blank lines** in `Rate`, `ArrayArgumentException`, `RateTests`, `ModuleBoundaryTests` and `SolutionAssemblies` went with the comments: the script that closed the gaps the comments left closed those too.

## Design

- **The module that owns the concept:** each host owns its own setup; no interface between modules changes. `AddAnalysisService`'s parameter is renamed, its one caller (the integration tests) passes it by position.
- **Deletion test:** each new constant names one number or string the comment used to explain; inlined again, it would need the comment back. `ApostrophesAsWrittenNotForHtml` is also one options object instead of one per prompt, the same output.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A `const` local in top-level statements** (`const string everyNetworkThePcIsOn = "0.0.0.0";` in `AppHost.cs`): `Program.cs` without a class is a method body, so its constants are locals, camelCase. | `public static void main` has local `final String`s; Java has no file without a class. |
| **A dictionary of named tuples** (`Dictionary<string, (string Namespace, string Reason)>`), filled with `("…", "…")` and read as `other.Namespace`: the names exist only at compile time. | No tuples; a `record AllowedNamespace(String namespace, String reason)` as the value type. |
| **`TimeSpan * 2`:** `TimeSpan` has arithmetic operators, so a derived duration says how it's derived. | `Duration.multipliedBy(2)`. |
| **A method group passed as a factory** (`ConfigurePrimaryHttpMessageHandler(api.NewHandler)`): the name now says each call makes a new handler, which the client factory disposes. | A `Supplier<HttpMessageHandler>` as `api::newHandler`. |

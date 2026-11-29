# Step 134 · An eval set for the Assistant's explanations

AI enhancement 2 (`docs/domain/ai-enhancements.md`), for *explain a finding* (ADR-0030); issue #92, grilled 2026-11-28; ADR-0035. Steps 1 to 5 of the spec's order: the ADR and the glossary lines, the checks, the cases, the runner, the results and the guardrails. Step 6, the first full run judged as the baseline, needs the GPU and is done with the owner. Branch `impl/92`, on `feat/assistant-evals`.

## Design

- **Its own module, a tool:** `tools/SatisfactoryLedger.Assistant.Evals`, a console app beside the map tool (ADR-0015's pattern). No part of the app references it; an architecture test (`SourceLayoutTests.Only_the_eval_tool_s_own_tests_reference_it`) keeps it so. CI builds it and runs its tests, never it. Four parts:
  - **The checks** (`Checks/`): `ExplanationChecks.Grade(explanation, facts, words)` gives one `CheckOutcome` per check, pass or fail with why: *numbers* (the Assistant's own `NumberCheck`), *names* (each start's item and the building where it starts, as the facts give them), *cause* (the glossary term or its In plain words), *panel* (no positions, no list), *sentences* (a paragraph per start, two or three sentences each, no Markdown). `PlainWords` reads the cause wordings from the glossary's Cause entry.
  - **The cases** (`Cases/`): an `EvalCase` is a name, a story, a world, the machines to explain by class name, what holds them back, and the starts expected. `PredictableCases` has one per cause term, each a `SmallWorld` built in code: what a save would say, stored with `EvalCatalog`, and its analysis set by hand. `AdvancedCases` reads the stored test worlds (`Development.sav`, `Generators.sav`) with their stored analyses: three cases, after the owner's D3.
  - **The facts:** `CaseTools` hosts the real MCP server in memory (`AddLedgerMcp`, `UseTestServer`) and hands the Assistant's own `LedgerToolsClient` to its `FindingExplainer`. The MCP server's API is a `CaseLedger`, an `HttpMessageHandler` that answers the snapshot, the Catalog's names and the traces; the traces are the World module's own `SnapshotTraces`, written as the API writes JSON.
  - **The runner** (`Running/`, `Program.cs`): `OllamaContainer` starts Ollama through Testcontainers with the GPU, on the AppHost's model volume; `EvalRunner` explains each case three times, timing each call (`TimedChatClient`), and grades each answer.
  - **The results** (`Results/`): an `EvalRun` per run in `evals/explain-a-finding/runs/<started, UTC>.json`, beside `baseline.json`. `EvalGuardrails.Check` is what CI asks.
- **The Assistant's interface:** one member more, `ExplanationPrompt.FingerprintOf(prompts)`, a SHA-256 of every message of the prompts given (after the review; at first a hash of the rules alone), which the runner records and the guardrail compares. Its callers are the eval tool and its tests, not `src/`: the spec puts it in the explaining code so both compute it the same way. The owner accepted that, and the standard now reads *a caller in `src/` or in a tool in `tools/`* (D1). The HTTP API and what a player sees don't change. The Assistant, the World module and the Catalog each name the tool in an `InternalsVisibleTo`.
- **The glossary:** an **In plain words:** line for each of the 15 cause terms, under the Cause entry, and the terms **Eval case**, **Check**, **Eval run** (with the fingerprint and the judge) and **Baseline**.
- **Deletion test:**
  - Delete `ExplanationChecks`, and the runner and a judge grade by hand again: the five rules of ADR-0030's prompt that code can decide are written once, here.
  - Delete `PlainWords`, and the wordings move into the checks, where the glossary and the eval can drift apart: ADR-0035 says they mustn't.
  - Delete `CaseLedger` and `CaseTools`, and the runner needs the real API on PostgreSQL and RabbitMQ in containers, which can't import a world built in code. They are shallow, adapters, but the only way in for a small world.
  - Delete `SmallWorld`, and fifteen cases build `SavedWorld`s and `AnalysisDocument`s in full. It is shallow too: a builder.
  - Delete `EvalGuardrails`, and CI can't tell an unevaluated prompt from an evaluated one.
- **Seams (agreed in the spec):** the checks, tested with fixed answers, one test per check passing and failing, reading In plain words included; the guardrails over fixed results files, in the normal `dotnet test` run; the runner only built in CI. One test class beyond those, named as a choice below: `EvalCasesTests`.

## How it was built

1. **The ADR and the glossary** first, two `docs:` commits. ADR-0035 is in the shape of ADR-0030 and *Accepted*, as the owner decided its points on 2026-11-28; the In plain words wordings are drafts for the owner to review in the PR.
2. **The checks, one slice at a time**, each red before green. The first test, *an explanation in words passes the numbers check*, failed on a `NotImplementedException`. Then the names check (passing, an item named otherwise, the building left out), the cause check with `PlainWords` (by the term, by its plain words in any case, not named), the panel and the sentences checks (a tier mark's point isn't a full stop; two starts need two paragraphs). `PlainWordsTests` reads a glossary fixture and, once, the real `GLOSSARY.md`: every cause term the entry lists has its wordings. 18 tests.
3. **The cases.** `EvalCasesTests` asks the real MCP server and the Assistant's `FindingExplainer`, with a fixed chat client, for each case: its trace gives the starts expected, and no class name (`…_C`) reaches the facts. All 15 predictable cases gave their cause the first time; the advanced cases' expected starts were read from the trace and written in (a characterisation, for cases from a real world). 40 tests.
4. **The runner**, without a test of its own, as agreed. One run of one case against Qwen proved it (below).
5. **The guardrails**, red first: *with no run committed yet, the guardrails pass and say so* failed on a `NotImplementedException`; then a run at the baseline, a check below it, only the newest held to it, another prompt, no baseline, a case missing, pass rates that don't follow from the answers, too few answers for the repeats, and the committed results. 10 tests.

**One case against Qwen, to prove the runner** (not committed): `dotnet run --project tools/SatisfactoryLedger.Assistant.Evals -- --case "too few producers" --repeats 1 --volume satisfactoryledger.apphost-8efc104d2d-ollama-ollama --results <scratch>`. Ollama started on the GPU from the AppHost's volume in about 5 s, the answer took 6.9 s. Qwen wrote: *"The Constructor (Iron Plate) machines are short of Iron Ingot because there are too few Smelter machines producing Iron Ingot. The Smelter machines run at full speed and all of their output arrives at the Constructor machines, but there aren't enough of them to meet the demand."* Numbers, names, panel and sentences passed; the cause failed, as "too few Smelter machines producing" is in neither the term nor its plain words. That is the question ADR-0035 leaves to the glossary: a fair wording is added there, on purpose. It gave no next step either, which is the judge's to say.

**Test run:** `dotnet build SatisfactoryLedger.slnx` 0 warnings, 0 errors; `dotnet test SatisfactoryLedger.slnx` 1442 passed, 0 failed (integration tests included, Docker running), 68 of them in `Assistant.Evals.Tests`. With no run committed, the guardrail over `evals/` passes and says so.

## .NET points

| Here | In Java / Spring (or TypeScript) |
|---|---|
| **Testcontainers for any image** (`new ContainerBuilder("ollama/ollama:0.34.4")`), the GPU through `WithCreateParameterModifier(p => p.HostConfig.DeviceRequests = …)`, a named volume through `WithVolumeMount`. Primer: *Testing → Testcontainers for any image*. | Testcontainers for Java: `new GenericContainer<>("ollama/ollama:0.34.4").withCreateContainerCmdModifier(cmd -> cmd.getHostConfig().withDeviceRequests(…))`. Same library, same ideas. |
| **`UseTestServer()` in a console tool**: the MCP server runs in memory, no port, its client from `app.GetTestClient()`. Primer: *Backend → `UseTestServer()` outside a test*. | `MockMvc` or a `@SpringBootTest` context, which Spring keeps in `spring-test`. |
| **An `HttpMessageHandler` as the API** (`CaseLedger`): the MCP server's typed client is given it as its primary handler, so every call it makes is answered in process. Primer: *Backend → An `HttpMessageHandler` that is the server*. | A WireMock stub or OkHttp's `MockWebServer`, but a plain class. |
| **`DelegatingChatClient`** wraps the model to time each call (`TimedChatClient`). Primer: *Backend → `DelegatingChatClient`*. | A Spring AI advisor around the call. |
| **`InternalsVisibleTo` for a tool**: the World module and the Assistant name the eval tool as a friend, as they name their tests. | A Java module's `exports … to` a named module, or a test-jar. |
| **A repository file copied beside the DLL** (`<Content Include="..\..\GLOSSARY.md" Link=… />`), read from `AppContext.BaseDirectory`; and the test worlds the same way. Primer: *Testing → A repository file copied beside the DLL*. | A resource under `src/main/resources`, or Maven's resources plugin pointing elsewhere. |
| **`SHA256.HashData` and `Convert.ToHexStringLower`**, after `ReplaceLineEndings("\n")`: one line for a stable hash of a raw string literal. Primer: *Backend*. | `MessageDigest.getInstance("SHA-256")` and `HexFormat.of().formatHex(…)`. |
| **`HttpUtility.ParseQueryString`** reads `?building=…&recipe=…` in the handler, from `System.Web`, which .NET still ships for this. | `UriComponentsBuilder.fromUri(uri).build().getQueryParams()`; `new URLSearchParams(url.search)` in TypeScript. |
| **`Regex.Count(text)`** instead of `Matches(text).Count`, asked by analyzer CA1875: it counts without making match objects. | `matcher.results().count()`. |

**Eval terms** (primer, *Testing*): eval set, code check and LLM judge, pass rate, flaky case and baseline, prompt fingerprint.

## How to run it

```
dotnet run --project tools/SatisfactoryLedger.Assistant.Evals -- [--case <name>] [--repeats 3] [--volume <name>] [--results <dir>] [--baseline]
```

Docker Desktop with the GPU, and the AppHost's Ollama volume holding `qwen2.5:7b` (the runner pulls it when it isn't there). With more than one AppHost volume (a worktree's AppHost makes its own), name the main checkout's with `--volume`; `docker volume ls` lists them. A run of every case writes `evals/explain-a-finding/runs/<started>.json`; `--baseline` also writes `baseline.json`, only for a run of every case. A trial (`--case`) writes to `evals/explain-a-finding/trials/`, which git ignores. The runner ends with what CI will say of the run.

**The loop:** run the eval; a Claude Code session reads the run and writes each answer's `judgement` (`faithful`, `nextStepFollows`, `reason`) and the run's `proposals` into the file; change the prompt or the facts' wording; run again; keep the change only if no check got worse.

## Review fixes

From `/code-review` of PR #94, test-first where behaviour changed.

1. **The fingerprint covers what the model reads** (`fix(evals):`): `ExplanationPrompt.FingerprintOf` hashes every message of the prompts given, each with its role. `EvalFingerprint.OfAsync` runs each case through the Assistant's `FindingExplainer` with a `PromptRecorder` instead of a model and hands it the prompts: the rules, the question, the tool's description and the facts as `Simplify`, `Way` and `NextStep` rewrite them. Red first: `EvalFingerprintTests`, *another trace for a case gives another fingerprint though the rules are the same*, didn't compile until `EvalFingerprint` existed. A trial of one case still records the fingerprint of all.
2. **Flaky cases reported:** each `CaseResult` has its pass rate per check and its `Flaky` checks, those passed in some repeats but not all; the guardrail checks both follow from the answers, and its summary names the flaky cases (*Flaky: bottleneck (cause)*). The runner prints them as it goes.
3. **Every check against the baseline:** a check missing from the baseline, or from the newest run's pass rates, fails the guardrail.
4. **A trial goes to `trials/`**, git-ignored (`.gitignore`), unless `--results` says otherwise, so a run of one case can't land among the runs the guardrail reads.
5. **Names from the Catalog** (`refactor(evals):`): `GameNames` reads `en-US.json` with the Catalog's `SatisfactoryImporter` and `SatisfactoryTranslator`, once. The hand table is gone. The Catalog names the tool in an `InternalsVisibleTo`.
6. **No third `Id(name)`** (`refactor(evals):`): a small world's buildables are named by their ids, not by a save's `Persistent_Level:…` id, so no helper is needed. `WorldClient.Id` and `TestWorldSave.Id` stay where they are: sharing them would need a project the tests and the tool both reference, for one line.
7. **The checks are an enum**, `Check`, written by name (`"numbers"`) as values and as dictionary keys (`JsonStringEnumConverter` with camelCase). *A run reads back as written, its checks by name* guards the JSON.
8. **An architecture test for `tools/`** (`test(architecture):`): `EvalToolTests` checks with ArchUnitNET that the tool's types depend on no internal type of the app outside the World's snapshots and traces, the Assistant's explaining code and MCP client, and the Catalog's Docs file parser; and that only those three projects name it as a friend. Narrowing the allowed namespaces by one made it fail on `CaseLedger`'s use of `SnapshotTraces`, so it isn't vacuous.
9. **The eval tests reach no Assistant internals:** `EvalCasesTests` reads a case's facts through the tool's `CasePrompts`, the guardrail test the fingerprint through `EvalFingerprint`. The Assistant's `InternalsVisibleTo` for `Assistant.Evals.Tests` is gone.
10. **CLAUDE.md** isn't changed here: see *Choices to overrule* for the line.
11. **ADR-0035 and the glossary** say what the fingerprint now covers, the flaky cases, the trials and the Catalog's parser.

Left for the owner, as the review asked: the World's `InternalsVisibleTo` for the tool, the rule that every member in `src/` has a caller there (against `FingerprintOf`), the In plain words wordings, and the strict `sentences` check.

**Test run after the review fixes:** dotnet build SatisfactoryLedger.slnx 0 warnings, 0 errors; dotnet test SatisfactoryLedger.slnx 1453 passed, 0 failed (integration tests included, Docker running), 77 of them in Assistant.Evals.Tests and 2 new in ArchitectureTests.

## Decided by the owner (2026-11-28)

After the review fixes, three decisions, each its own commit.

- **D1, the World's `InternalsVisibleTo` for the tool is kept** (ADR-0035), and `CODING_STANDARDS.md` › Modules now says *every member in `src/` has a caller in `src/`, or in a tool in `tools/`*: `ExplanationPrompt.FingerprintOf`'s caller is the eval tool.
- **D2, "too few Smelter machines producing Iron Ingot" names *too few producers*.** The term's In plain words gains "too few … producing", and a wording's "…" now stands for any words within the same sentence (`PlainWords.Says` turns it into `[^.!?]*?` between the escaped parts). Red first: *a wording with a gap takes any words in it within one sentence*, and Qwen's own answer from the trial, against the real glossary, in `PlainWordsTests` and `ExplanationChecksTests`.
- **D3, the Turbofuel Packager case is dropped.** Checked against the ledger: its trace on `Generators.sav` gives two starts at the Packager itself, *nowhere to go* for Empty Canister and for Turbofuel. The Empty Canister one holds: the Packager has no belt out for its canisters, which pile up (12 at save time). The Turbofuel one doesn't: a pipe takes Turbofuel to the Fuel-Powered Generator, which is starved of it. The trace follows a machine with two products only along lines that carry the item, and with the Packager standing still the pipe carries nothing, so the trace finds none. That start is the ledger's reading of a stopped machine, not a known answer, so the case can't grade an explanation. Whether `BlockageTrace` should follow an empty pipe of a stopped machine is a question for the World module and the owner; with it settled, the case can come back. No case has two starts now (user story 7): a world built in code with two, as in step 65, would cover it.

**Test run after the owner's decisions:** `dotnet build SatisfactoryLedger.slnx` 0 warnings, 0 errors; `dotnet test SatisfactoryLedger.slnx` 1454 passed, 0 failed (integration tests included), 78 of them in `Assistant.Evals.Tests`.

## Choices to overrule

- **The facts come from the World module's traces, answered in process, not from the real API on PostgreSQL.** The API can only import a save, and a small world built in code isn't one. `CaseLedger` answers what the MCP server asks with the World's `SnapshotTraces`, the function the trace endpoints call, written with the API's JSON options. What it leaves out is the API's host: the database, the 202 while analysing.
- **The Catalog's names come from its own Docs file parser** over `en-US.json` (after the review; at first a table by hand). The rates a snapshot copies (`EvalCatalog.Catalog`) are still written out: the Catalog turns its entries into `CatalogCopy` through its database queries, which the tool doesn't run. A test checks no class name reaches a case's facts.
- **The predictable cases' analyses are set by hand** (as `StockFindingsTests` does), not solved: predictable, and the tool needs no reference to the solver, which `SourceLayoutTests` keeps to the analysis service.
- **The advanced cases are three:** the test world's rod constructor (*nothing brings it*) and smelters (*supplied by others*), and the world with generators' Fuel-Powered Generator (*producer output blocked*, Turbofuel). None has two starts: the one that had was dropped (D3).
- **The names check asks for each start's item and the building of its first place** (`at[0].building`), exactly as written. A start at a belt (*nothing brings it*, *bottleneck*) then needs the belt named.
- **The panel check fails on a position word** (position, coordinates, metres) **or a line that starts a list**; the sentences check on Markdown, and on a paragraph count other than the starts'.
- **The cause wordings match as text, ignoring case,** and a "…" in a wording stands for any words within the same sentence (no `.`, `!` or `?` between), nothing cleverer. The glossary decides.
- **The guardrail's rules beyond the spec:** once a run is committed, a baseline must be too; the newest run must have every current case and no other, so adding a case needs a run; every run, not just the newest, must be valid. Pass rates are compared to four places.
- **The fingerprint covers all the model reads for the cases** (after the review): a trace's change that changes a case's facts also needs a run, though the prompt didn't change.
- **A run records each case's facts once** (the trace tool's full answer), for the judge and for fine-tuning later, and each answer's latency per call.
- **The results live at the root, `evals/explain-a-finding/`**, one folder per feature, so a second feature adds its own.
- **The runner finds the AppHost's volume by its name** and stops when there are several, rather than guess which checkout's is meant.
- **`EvalCasesTests`**, a test beyond the agreed seams: it runs every case's facts through the real MCP server and explaining code, with a fixed chat client, so a case can't quietly stop giving the start it claims.
- **CLAUDE.md's commands** don't list the runner yet: the review asked for a line, but CLAUDE.md is the owner's to change. The line: `dotnet run --project tools/SatisfactoryLedger.Assistant.Evals -- [--case <name>] [--baseline]   # the Assistant's eval set: Docker with the GPU, the AppHost's Ollama volume`.
- **The `sentences` check is strict:** a paragraph per start, two or three sentences each, no Markdown. Kept after the review, as a choice for the owner.

**Files:** `tools/SatisfactoryLedger.Assistant.Evals/` (new: `Checks/`, `Cases/`, `Running/`, `Results/`, `Program.cs`); `tests/SatisfactoryLedger.Assistant.Evals.Tests/` (new); `src/SatisfactoryLedger.Assistant/Explaining/ExplanationPrompt.cs`, `SatisfactoryLedger.Assistant.csproj`; `src/Modules/World/SatisfactoryLedger.World/SatisfactoryLedger.World.csproj`; `tests/SatisfactoryLedger.ArchitectureTests/SourceLayoutTests.cs`; `Directory.Packages.props`; `SatisfactoryLedger.slnx`; `GLOSSARY.md`; `docs/adr/0035-an-eval-set-for-the-assistant.md`, `docs/adr/README.md`; `docs/domain/ai-enhancements.md`; `docs/guide/primer.md`; this log.

# Step 144 · The explanation quotes the glossary's meaning of each cause (dropped)

Issue #114, of spec #109 (ADR-0035): the judge's proposal 4 (step 137). Branch `feat/glossary-in-description`, on `feat/judge-proposals`. One change, one eval run, judged by the pooled keep-or-drop rule of step 141. Two pooled rates fell, and cause fell again in the confirm run, so the change is reverted, the run isn't committed and the proposal goes back to the owner.

## The change (reverted)

- **The glossary in the assembly:** `SatisfactoryLedger.Assistant.csproj` embeds `GLOSSARY.md` (`<EmbeddedResource … LogicalName="GLOSSARY.md" />`).
- **`Explaining/CauseGlossary`** reads the Cause entry: the *Upstream:* and *Downstream:* terms of its first line, and each term's definition, its line up to **In plain words:** (those wordings are the eval's). `Quote(HeldBack)` writes one line per term the trace for the finding can answer with, `- taken by others: enough is made, but other machines get part of it first.`, and throws for a listed term without a definition.
- **The prompt:** `ExplanationPrompt.For` adds, after the tool's description, "What each cause means, in the ledger's glossary:" and those lines. The MCP server's tool descriptions are unchanged.
- **Tests first:** `ExplanationTests.Quotes_the_glossary_s_meaning_of_each_cause_the_upstream_trace_can_answer_with` and `…_downstream_trace_…` failed before the change and passed after. `CauseGlossaryTests.Every_cause_the_trace_tools_answer_with_has_a_meaning_in_the_glossary_to_quote`, a theory over the MCP server's `TraceCauses` constants, was seen to fail by removing *unclear*'s definition from the glossary for one run; `A_cause_listed_without_a_meaning_cannot_be_quoted` holds `Quote`'s throw. All went out with the revert; they are in commit `50837e7`.

## Design

- **The module that owns it:** the Assistant's `Explaining`, beside `ExplanationPrompt`, the one place the model's prompt is written. The glossary stays the one source of the terms' meanings.
- **Interface:** `ExplanationPrompt.For` unchanged; `CauseGlossary` new and internal.
- **Deletion test:** delete `CauseGlossary` and the model reads only the tool description's short notes again, which can drift from the glossary. It earns its place only if the meanings help the model; the run says they don't, as given.
- **A second parser:** the eval's `Checks/PlainWords` reads the same entry, copied beside its `.dll`. Had the change been kept, `PlainWords` could have read through `CauseGlossary` (the evals see the Assistant's internals).

## The run

Qwen (`qwen2.5:7b`) on the GPU, every case, 3 repeats (`2026-11-29T13-33-49Z`, not committed), held to the previous committed run `2026-11-29T11-11-10Z` (step 142).

- **The changed cases:** all 19: every prompt carries the quoted meanings.

| Check | Pooled before | Pooled after | Confirm |
|---|---|---|---|
| numbers | 100% | 100% | 100% |
| names | 91% | 96% | 98% |
| cause | 89% | **61%** | **60%** |
| panel | 100% | 100% | 100% |
| sentences | 95% | **89%** | 96% |

- **Verdict:** *Drop: a check's pooled rate fell, and fell again in the confirm run.*
- **Cases that fell on cause:** *too few producers* (3 of 3 to 0), *taken by others* (3 to 0), *consumer starved* (3 to 0), *generators: fuel generator* (2 to 0), *two starts* (1 to 0), *without a recipe*, *unclear* and *too few consumers* (3 to 1 each), *unknown supply* (3 to 2). On sentences: *nowhere to go* (3 to 0), *unclear*, *supplied by others*. Better: names in *unknown supply* (1 to 3 of 3) and *storage full* (0 to 2).
- **What the answers say now:** the definition, in its own words, instead of the term. *Too few producers*: "the Smelter machines are running at full speed and producing all the Iron Ingot they can, but it isn't enough". *Unclear*: "the path traced back does not provide a clear reason". *Consumer starved*: "they are short of Screws … runs at full speed on the Iron Plate it receives, taking no more". The check fails them with "The cause isn't named: …", since none of these is the term or one of its **In plain words:** wordings.
- **One read wrongly still:** *taken by others*: "enough Iron Ingot is produced, but the Smelter machines get some of it first", pinning *other machines* on the producers.

## For the owner

- **Most of the fall is the check, not the meaning.** The answers paraphrase the quoted definitions, which are faithful but aren't wordings the eval accepts: "producing all … can, but it isn't enough", "no clear reason" is accepted but "does not provide a clear reason" isn't, "short of Screws" for *consumer starved*. The judge would likely find several of them faithful; the code check can't.
- **Options:**
  - keep the meanings, and add their own words to **In plain words:** first (a glossary edit, which the owner decides: "a fair wording that isn't here is added here"), then rerun this ticket;
  - quote the meaning but tell the model to say the term itself, e.g. "Name the cause by its term, then say what it means";
  - leave the description as it is: proposals 2 and 3 (*taken by others*, *supplied by others*) and 7 (the next steps) don't need it.
- **The rule's limit:** with every case changed, this is the whole set's pool, not a few cases; noise alone doesn't drop cause by 28 points twice.

## .NET points

| Here | In Java / Spring (or TypeScript) |
|---|---|
| **An embedded resource** is built into the `.dll` and read with `Assembly.GetManifestResourceStream("GLOSSARY.md")`. `Include` can take a file from outside the project folder, and `LogicalName` sets its name, which is otherwise `RootNamespace` plus folders plus file name, and a wrong name gives `null`. Primer: *Embedded resource*. | A file in `src/main/resources`, read with `getClass().getResourceAsStream("/GLOSSARY.md")`; from outside the module, a Maven `<resource>` entry. TypeScript: an `import` of the file with a bundler's raw loader. |
| **Embedded vs. copied:** the eval's `.csproj` uses `<Content … CopyToOutputDirectory>`, a file beside the `.dll` read with `File.ReadAllText`; the embedded one can't go missing at runtime, and an edit of it rebuilds the assembly, so the fingerprint follows the glossary. | A classpath resource inside the jar vs. a file next to it on disk. |
| **A theory over a class's constants:** reflection's `GetFields(…).Where(f => f.IsLiteral)` and `GetRawConstantValue()` feed `[MemberData]`, so a cause added to `TraceCauses` later is tested without touching the test. Primer: *A theory over a class's constants*. | JUnit 5's `@MethodSource` with `Modifier.isStatic` / `isFinal` fields; Java inlines constants the same way. |

## Choices to overrule

- **The meanings are added after the tool's description, not in it:** the MCP server's descriptions stay as other clients read them, and the spec has the Assistant read the glossary.
- **Which terms:** the Cause entry's *Upstream:* list for a starved finding, *Downstream:* for an output-blocked one, so the glossary also says which terms each trace answers with. The test ties them to the MCP server's `TraceCauses`.
- **The definition ends where **In plain words:** begins:** the wordings are for the eval, and quoting them would let the model pass the check by copying.
- **The whole change is reverted** (it changes every prompt, so the guardrail needs the committed run to match).

**Test run:** `dotnet test SatisfactoryLedger.slnx` with the change: 1507 of 1508, the guardrail failing as it should until a run is committed. After the revert, 1490 of 1490 (Docker running), guardrails included.

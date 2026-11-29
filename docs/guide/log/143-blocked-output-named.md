# Step 143 · A producer output blocked start names the output that can't leave (dropped)

Issue #113, of spec #109 (ADR-0035): the judge's proposal 6 (step 137). Branch `feat/blocked-output-named`, on `feat/judge-proposals`. One change, one eval run, judged by the pooled keep-or-drop rule of step 141. A pooled rate fell and fell again in the confirm run, so the change is reverted, the run isn't committed and the proposal goes back to the owner.

## The change (reverted)

- **The trace:** `ShortageTrace` gives a *producer output blocked* start a `CannotLeave`: the producers' other outputs that can't all leave, with the share that can, from the analysis's `BlockedOn`. The start's own item is left out, and it's empty when nothing else is blocked.
- **The API and the MCP answer:** World's `TraceStartResponse` and the MCP tool's `TraceStartAnswer` each get a `cannotLeave` beside `shortOf`, in percent in the MCP answer, as `shortOf` is. `api/openapi.json` gains the field. The web app reads neither, so the panel doesn't change.
- **The facts:** `ExplanationPrompt.Simplify` turns `cannotLeave` into names, `{"Water": 0}` to `["Water"]`. When a *producer output blocked* start has none, it writes `"cannotLeave": "another of their outputs than Empty Canister"`.
- **Tests first:** `ShortageTraceTests.A_producer_whose_output_is_blocked_says_which_of_its_other_outputs_cannot_leave` and `…_blocked_only_on_the_item_that_is_short_names_no_other_output`, `SnapshotTracesTests.A_packager_blocked_on_its_empty_canisters_says_they_cannot_leave`, `TraceToolsTests.Names_the_other_output_a_producer_whose_output_is_blocked_cannot_get_away`, `ExplanationTests.Names_the_output_a_blocked_producer_cannot_get_away_without_its_share` and `ExplanationTests.Says_a_blocked_producer_cannot_get_away_another_output_than_the_one_that_is_short_when_the_trace_does_not_say_which`. Each failed before its part of the change and passed after. The trace tests and the `SnapshotTraces` test were begun by an earlier, interrupted run; they were kept as they were. They went out with the revert, and they are in commit `9557cd4` if the owner keeps the proposal.

## Design

- **The modules that own it:** World's trace (`Tracing/ShortageTrace`), which knows which outputs are blocked; the MCP server's `TraceTools`, which names them; the Assistant's `Explaining/ExplanationPrompt`, which rewrites them for the model.
- **Interface:** one field more on `TraceStart`, on the API's trace response and on the MCP answer; nothing removed. `ExplanationPrompt.For` is unchanged.
- **Deletion test:** `CannotLeave` is the only way the trace's start can say which output is stuck: the analysis knows it per machine, but nothing on the way to the model carries it. Delete it and the fact is gone again. The revert does exactly that, because the run says the model does worse with it.

## The run

Qwen (`qwen2.5:7b`) on the GPU, every case, 3 repeats (`2026-11-29T13-22-38Z`, not committed), held to the previous committed run `2026-11-29T11-11-10Z` (step 142).

- **The changed cases:** 2 of 19, *producer output blocked* and *generators: fuel generator*. They are the only cases with a `producerOutputBlocked` start. In both the trace knows the output: Water and Empty Canister.

| Check | Pooled before | Pooled after | Confirm |
|---|---|---|---|
| numbers | 100% | 100% | 100% |
| names | 100% | 100% | 100% |
| cause | 83% | **0%** | **33%** |
| panel | 100% | 100% | 100% |
| sentences | 100% | 100% | 100% |

- **Verdict:** *Drop: a check's pooled rate fell, and fell again in the confirm run.*
- **Overall rates** (every case, against step 142's run): numbers 100%, names 93% (from 91.23%), cause 82% (from 89.47%), panel 100%, sentences 89% (from 94.74%).
- **What the answers say now:** none names the output that can't leave, and none uses the term. *Producer output blocked*: "the Packager (Unpackage Water) machines can't get their Empty Canister output away", or "the Empty Canisters … cannot leave the building". *Fuel generator*: "the Turbofuel cannot leave the Packager, likely due to an issue with the Empty Canister blocking the way". The check fails them all with "The cause isn't named: producer output blocked."
- **What they said before:** "The Empty Canisters produced by the Unpackage Water recipe can't be taken away" (3 of 3), and "the Turbofuel producers are unable to get their output away" (2 of 3). These pass the check, because *can't be taken away* and *unable to get … output away* are the term's wordings, but they still pin it on the item that's short, as step 137 found.

## For the owner

- **The fall is likely real.** Unlike step 139, only the two changed cases read a new prompt, and both fell 3 of 3 in the run.
- **The model reads `cannotLeave` the wrong way round.** Given `"item": "Empty Canister"` and `"cannotLeave": ["Water"]`, it still says the Empty Canister can't leave, and now in its own words, not the term's. A bare field name may be read as being about the start's item.
- **Options:** keep the trace and MCP field (the facts are right) but give the model a sentence instead, such as the start's `way` ending "…, which can't get Water away"; or wait for proposal 7, where a fixed `nextStep` per cause could name the output ("Give the Packager's Water a way out"); or leave *producer output blocked* as it is.
- **Not needed for the panel:** `cannotLeave` would also suit the panel, but the spec keeps the panel as it is.

## .NET points

| Here | In Java / Spring (or TypeScript) |
|---|---|
| **`ToDictionary()` without arguments** turns a filtered sequence of `KeyValuePair` back into a dictionary (.NET 8): `reading.BlockedOn.Where(blocked => blocked.Key != item).ToDictionary()`. Primer: *`ToDictionary()` without arguments*. | `Collectors.toMap(Map.Entry::getKey, Map.Entry::getValue)`. TypeScript: `Object.fromEntries(Object.entries(o).filter(…))`. |
| **An `init` property on a positional record** adds an optional field without touching the constructor or its callers: `new TraceStart(…) { CannotLeave = … }`, as `ShortOf` does. | A Java record has no optional components: a second constructor, or a builder. TypeScript: an optional property `cannotLeave?:`. |
| **The OpenAPI file follows the record:** a build of the API writes `api/openapi.json`, and every positional parameter is `required` there. The MCP tests' fake API checks its answers against that file, so the fake's trace starts needed `cannotLeave` too. | springdoc's generated spec, with `@Schema(requiredMode = …)` per field. |

## Choices to overrule

- **The start's own item is left out of `CannotLeave`:** the proposal asks for the output that can't leave, which is another than the one that's short.
- **The fallback sentence**, "another of their outputs than …", follows the proposal's wording. No case reaches it: both cases' traces know the output.
- **The tool's description is unchanged:** it doesn't mention `cannotLeave`, so the other upstream cases read the same prompt, and the pool stays at the two cases the facts change. A description change was what tipped *supplied by others* in step 139.
- **The whole change is reverted,** the trace and MCP field with it: a field the model reads, even as an empty `{}`, changes the fingerprint, and the guardrail needs the committed run to match.

**Test run:** `dotnet test SatisfactoryLedger.slnx` passed after the revert, 1490 of 1490 (Docker running), guardrails included. With the change it was 1495 of 1496, the guardrail failing as it should until a run is committed.

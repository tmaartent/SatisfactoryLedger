# Step 145 · A producer output blocked start says in its way which output can't leave (dropped)

Issue #113, of spec #109 (ADR-0035), second attempt: the owner's decision after step 143 was to give the model the output that can't leave as a sentence in the start's `way`, not as a field. Branch `feat/blocked-output-way`, on `feat/judge-proposals`. One change, one eval run, judged by the pooled keep-or-drop rule of step 141. The pooled cause rate fell and fell again in the confirm run, so the change is reverted, the run isn't committed and the proposal goes back to the owner.

## The change (reverted)

- **The trace, the API and the MCP answer:** as in step 143, from commit `9557cd4`, unchanged: `TraceStart.CannotLeave`, `cannotLeave` on World's `TraceStartResponse`, on the MCP tool's `TraceStartAnswer` and in `api/openapi.json`. The tests of those parts came back with them.
- **The facts:** `ExplanationPrompt.Simplify` removes a *producer output blocked* start's `cannotLeave` and ends its `way` with a sentence instead: "The Packager (Packaged Fuel) machines are short of Empty Canister. The Packager (Unpackage Water) machines' Water can't leave, so they stop making Empty Canister too." When the trace doesn't know the output: "An output of the Packager (Unpackage Water) machines other than Empty Canister can't leave, so they stop making Empty Canister too." A new private `BlockedOutput` writes the sentence from the start's `at`, its `cannotLeave` and its item.
- **Tests first:** the two `ExplanationTests` of step 143 were rewritten to the new facts, `Says_in_the_way_which_output_of_a_blocked_producer_cannot_leave_so_it_stops_making_the_one_that_is_short` and `Says_in_the_way_that_another_output_than_the_one_that_is_short_cannot_leave_when_the_trace_does_not_say_which`. Each asserts the `way` and that `cannotLeave` isn't in the prompt. Both failed before the `ExplanationPrompt` change and passed after. The change is commit `bc30617`, reverted in `f1d1624`.

## Design

- **The modules that own it:** World's trace for which outputs are blocked, the MCP server's `TraceTools` for naming them, the Assistant's `Explaining/ExplanationPrompt` for wording them for the model, as in step 143.
- **Interface:** one field more on the trace start, the API response and the MCP answer; `ExplanationPrompt.For` unchanged. The model's facts lose a field and the `way` gains a sentence.
- **Deletion test:** `BlockedOutput` is the only place the sentence is written, called once; inlined it would make `Simplify` longer still. Deleting the whole change gives the model the facts of step 142 again, which the run says it does better with.

## The run

Qwen (`qwen2.5:7b`) on the GPU, every case, 3 repeats (`2026-11-29T13-48-06Z`, not committed), held to the newest committed run `2026-11-29T11-11-10Z` (step 142). The runner ran the confirm run of the changed cases itself.

- **The changed cases:** 2 of 19, *producer output blocked* and *generators: fuel generator*, the only ones with a `producerOutputBlocked` start. Both traces know the output: Water and Empty Canister.

| Check | Pooled before | Pooled after | Confirm |
|---|---|---|---|
| numbers | 100% | 100% | 100% |
| names | 100% | 100% | 100% |
| cause | 83% | **33%** | **0%** |
| panel | 100% | 100% | 100% |
| sentences | 100% | 100% | 100% |

- **Verdict:** *Drop: a check's pooled rate fell, and fell again in the confirm run.*
- **Overall rates** (every case, against step 142's run): numbers 100%, names 91%, cause 82% (from 89%), panel 100%, sentences 93% (from 95%).
- **What the answers say now:** *producer output blocked*: two of three still pass by saying the Unpackage Water machines "are unable to get their Empty Canister output away", which is the wrong output; the third gets it right, "the Packager (Unpackage Water) machines' output of Water is blocked", and fails the check, since *output … is blocked* isn't one of the term's wordings. *Fuel generator*: all three fail; they say the Packager "can't empty their canisters", and one that "their Empty Canisters can't carry the Turbofuel away".
- **Compared with step 143:** cause did better in the run (33% against 0%), the same in the confirm run (0% against 33%). The sentence reached one answer, the field none.

## For the owner

- **The model now repeats the sentence's facts but drops the term.** Every answer that fails says what the sentence says in its own words ("output of Water is blocked", "can't empty their canisters"), and the check wants *producer output blocked* or one of its wordings. Those that pass do so by keeping the term's wording and the old, wrong output.
- **Part of the fall is the check, as in step 144.** "The Packager (Unpackage Water) machines' output of Water is blocked" is right; a judge would likely pass it. Adding wordings such as "output … is blocked" to **In plain words:** is a glossary edit, the owner's to make.
- **Options:** add the wordings and rerun this ticket; have the sentence carry the term itself ("…, so the producer's output is blocked: its Water can't leave"); wait for proposal 7 (#115), whose `nextStep` could name the output; or leave *producer output blocked* as it is.

## .NET points

| Here | In Java / Spring (or TypeScript) |
|---|---|
| **A pattern variable can't reuse a name in its switch section:** `properties["item"] is JsonValue item` in one `case` clashed with `foreach (JsonNode? item in items)` in another (CS0136), so it is `shortItem`. Primer: *A pattern variable can't reuse a name anywhere in its switch section (CS0136)*. | Java's classic `switch` also shares one scope across its `case` labels; TypeScript's `let` in a `case` too. |
| **`is JsonValue way && way.TryGetValue(out string? before) ? … : …`** reads an optional string and branches in one expression, `before` in scope only in the true branch. | Jackson's `node.has("way") ? node.get("way").asText() + … : …`. TypeScript: `typeof o.way === "string" ? … : …`. |
| **A range on a string:** `producers[1..]` is `Substring(1)`, `^1` the last index. | `s.substring(1)`. TypeScript: `s.slice(1)`. |

## Choices to overrule

- **The sentence names the producers:** the owner's example began "Its Water", but the `way` ends at the machines that are short, not at the producers, so "its" would point at the wrong machines. The sentence names them from the start's `at`, "The Packager (Unpackage Water) machines' Water".
- **Without `at`,** the sentence says "the machines that make Empty Canister". No case reaches it.
- **Without a path,** the sentence is the whole `way`. No case reaches it.
- **The whole change is reverted,** the trace and MCP field with it, as in step 143: the guardrail needs the committed run to match the prompt.

**Test run:** `dotnet test SatisfactoryLedger.slnx` with the change: 1495 of 1496, the guardrail failing as it should until a run is committed. After the revert, 1490 of 1490 (Docker running), guardrails included.

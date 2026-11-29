# Step 146 · Taken by others and supplied by others, from the producers' side (taken by others kept by the owner, supplied by others dropped)

Issue #115, of spec #109 (ADR-0035): the judge's proposals 2 and 3 (step 137). Branch `feat/others-from-producers`, on `feat/judge-proposals`. Two changes, one eval run each, judged by the pooled keep-or-drop rule of step 141. In both runs the pooled cause rate fell, and fell again in the confirm run. Both changes were reverted and went back to the owner. The owner then kept *taken by others* against the rule; see *Kept by the owner's decision*. *Supplied by others* stays dropped.

## The changes (both reverted)

The glossary isn't quoted to the model, since step 144 was dropped, so each change went into two places. One is the MCP tool's description, which the model reads. The other is the glossary's definition, which says the same thing. The term stays in the description as `term (meaning)`, so the model still reads the cause by its term (the lesson of steps 143 to 145).

1. ***Supplied by others*** (`trace_downstream`). Was: "the consumers also take from other producers; 'others' says who and how much". Now: "the consumers also take this item from other producers, so they take less of it from the machines asked about". The glossary says "…from the blocked machines". Commit `fca4452`, reverted in `390a993`.
2. ***Taken by others*** (`trace_upstream`). Was: "enough is made, but other machines get part of it first; 'others' says who and how much". Now: "the producers make enough for the machines asked about, but other machines get part of it first". The glossary says "…for the starved machines". Commit `3e6f584`, reverted in `52ca5d9`.

- **Neither change mentions `others`.** `ExplanationPrompt.Simplify` drops that field, so the model never sees it.
- **Tests first:** `TraceToolsTests.Describes_supplied_by_others_from_the_side_of_the_machines_asked_about_without_the_others_field` and `Describes_taken_by_others_as_enough_made_for_the_machines_asked_about_without_the_others_field`. Each reads the description through the MCP client and asserts the new wording and that it has no `'others'`. Each failed before its change (`Assert.Contains` found no such sub-string) and passed after. Both went out with their reverts. They are in the feat commits.

## Design

- **The module that owns it:** the MCP server's `Tools/TraceTools`, the tool description every client reads. The glossary still holds the meaning.
- **Interface:** a description's text. No type and no field changed.
- **Deletion test:** nothing new to delete. Each change replaces a parenthesis.

## The runs

Qwen (`qwen2.5:7b`) on the GPU, every case, 3 repeats. Both runs are held to the newest committed run, `2026-11-29T11-11-10Z` (step 142, `edf15d9`). The second starts from it again because the first was dropped. The runner ran each confirm run itself.

**1. Supplied by others** (`2026-11-29T13-57-56Z`, not committed). Changed cases: the 7 that call `trace_downstream`: *too few consumers*, *supplied by others*, *consumer starved*, *storage full*, *nowhere to go*, *no drone refuels here*, *test world: smelters*.

| Check | Pooled before | Pooled after | Confirm |
|---|---|---|---|
| numbers | 100% | 100% | 100% |
| names | 86% | 90% | 90% |
| cause | 86% | **76%** | **76%** |
| panel | 100% | 100% | 100% |
| sentences | 95% | 100% | 100% |

- **Overall:** numbers 100%, names 96%, cause 82% (from 89%), panel 100%, sentences 96%.
- **Where cause fell:** *consumer starved* (3 of 3 in the run, 2 in the confirm), *nowhere to go*, *no drone refuels here* and *test world: smelters* (one answer each). *Supplied by others* passed 3 of 3, before and after.
- **What the answers say now:** the reading is still backwards, in another way. Before, the Constructors were "providing Iron Ingot to other consumers". Now "the Constructor machines are also producing Iron Ingot, so they are taking less Iron Ingot from the Smelter machines". The model gets "less from the machines asked about" right, but calls the consumers the other producers.

**2. Taken by others** (`2026-11-29T14-01-54Z`, not committed). Changed cases: the 12 that call `trace_upstream`.

| Check | Pooled before | Pooled after | Confirm |
|---|---|---|---|
| numbers | 100% | 100% | 100% |
| names | 94% | 100% | 100% |
| cause | 92% | **83%** | **81%** |
| panel | 100% | 100% | 100% |
| sentences | 94% | **86%** | 97% |

- **Overall:** numbers 100%, names 95%, cause 86% (from 89%), panel 100%, sentences 89% (from 95%).
- **Where cause fell:** *producer output blocked* (2 of 3), *generators: fuel generator* (2), *two starts* (2), and in the confirm run *unknown supply* and *unclear* (2 each). *Taken by others* passed 3 of 3, before and after. Sentences fell on *two starts* (3 of 3 on its paragraph of its own, proposal 8) and *fuel generator*.
- **What the answers say now:** the surplus reading is gone. Before, two of three said "the Smelter is producing more Iron Ingot than the Constructor needs". Now "the Smelter is producing enough Iron Ingot for the Constructor, but other machines are also claiming their share first".

## For the owner

- **Proposal 3 does what it was for, and the rule drops it anyway.** In *taken by others* the model reads the start right now, 3 of 3. The cause rate fell in cases whose prompt differs only in that one sentence of the description. Those cases are *producer output blocked*, *fuel generator*, *unknown supply* and *unclear*, which were already flaky (steps 142 to 145). The failing answers word their own cause no worse than before ("the Turbofuel producers are blocked", which isn't a wording of *producer output blocked*). The pooled rule can't tell that apart from a real fall. The owner decides whether it is noise.
- **Proposal 2 doesn't fix the reading.** The model still puts the *other producers* on the consumers. A next step (proposal 7, #116) or the judge would show more than the code checks do: *supplied by others* passes cause 3 of 3 while wrong.
- **Options:**
  - keep proposal 3 by the owner's decision against the rule, and commit a run with it;
  - rerun proposal 3 once more to see whether the fall repeats;
  - drop both and go on to #116.
- **The glossary, at the time of the drops:** both definitions went out with their reverts. Neither change touched an **In plain words** wording; the guardrails, those included, passed after the reverts. The full suite wasn't run with a change in, where the fingerprint guardrail fails until a run is committed (steps 144, 145).

## Kept by the owner's decision

The owner decided after the two runs to keep the *taken by others* change against the keep-or-drop rule. The reason is faithfulness over the check: all 3 answers now read the cause from the producers' side, with no surplus. *Supplied by others* stays dropped.

- **The change:** `3e6f584`, back by reverting its revert. *Taken by others*'s definition in `GLOSSARY.md` and its parenthesis in `trace_upstream`'s description change, and nothing else. Its test, `Describes_taken_by_others_as_enough_made_for_the_machines_asked_about_without_the_others_field`, is back with it.
- **The committed run:** the run files of the two earlier runs had been deleted with the drop, so the eval ran once more with `--baseline`. That run's first run, `2026-11-29T14-14-53Z`, is committed and is the new baseline. The runner's confirm run writes no file.

| Check | Pooled before (step 142) | Pooled after | Confirm |
|---|---|---|---|
| numbers | 100% | 100% | 100% |
| names | 94% | 100% | 100% |
| cause | 92% | 89% | 81% |
| panel | 100% | 100% | 100% |
| sentences | 94% | 89% | 89% |

- **Verdict:** the runner said *Drop* again, and the owner's decision overrules it. The pool is the 12 upstream cases.
- **Overall rates** (every case): numbers 100%, names 95%, cause 88%, panel 100%, sentences 93%. Before, against step 142's run: 100%, 91%, 89%, 100%, 95%.
- **What the answers say:** "The Smelter is producing enough Iron Ingot for the Constructor, but other machines are also claiming their share first", 2 of 3. The third says "taken by other machines first" and doesn't mention the surplus.
- **Known wrong, for #118:** *supplied by others* still passes every check 3 of 3 and still reads the cause backwards: "These Constructor machines are providing Iron Ingot to other consumers, leaving none for the Smelter machines". The code checks can't catch it. The judge can.

## .NET points

| Here | In Java / Spring (or TypeScript) |
|---|---|
| **A tool's description as a client reads it:** `server.Client.ListToolsAsync()` gives `McpClientTool.Description`, the `[Description]` text the server sends in `tools/list`. The test checks what the model gets, not the attribute. Primer: *A tool's description, read as a client reads it*. | Spring AI: `ToolCallback.getToolDefinition().description()` from the registered callbacks. TypeScript MCP SDK: `client.listTools()`. |
| **An interpolated constant split over lines:** `$"…{TraceCauses.TakenByOthers} (the producers make " + $"enough …"` stays a compile-time constant, so it can stay inside `[Description(…)]`. Primer: *Constants inside an attribute*. | Java's `"…" + CONSTANT + "…"` inside an annotation. |

## Choices to overrule

- **"The machines asked about"** instead of the proposal's "these": the description is read beside the tool's question ("the machines of a building (and recipe)"), and "these" would point at the consumers just named. The glossary has no question, so it says "the blocked machines" and "the starved machines".
- **The full-speed half of *supplied by others* is left out,** as proposal 2 words it: "the consumers run at full speed" is the part the model read as "they take everything".
- **The second run starts from step 142's run,** not from the first change, because the first was dropped.

**Test run:** with each change, `dotnet test tests/SatisfactoryLedger.Mcp.Tests` passed 31 of 31. After both reverts, `dotnet test SatisfactoryLedger.slnx` passed 1490 of 1490. With *taken by others* kept and its run committed, it passed 1491 of 1491 (Docker running), with the guardrails, *In plain words* included, accepting the new baseline.

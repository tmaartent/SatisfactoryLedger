# Step 147 · Every start carries a next step from its cause (dropped)

Issue #116, of spec #109 (ADR-0035): the judge's proposal 7 (step 137). Branch `feat/next-step-every-cause`, on `feat/judge-proposals`. One change, one eval run, judged by the pooled keep-or-drop rule of step 141. The pooled cause rate fell from 87% to 56%, and fell again in the confirm run (59%). The change is reverted and goes back to the owner.

## The change (reverted)

- `ExplanationPrompt.Simplify` gives every start that has no `nextStep` yet one sentence, written from its cause code and filled in with the start's `item` and the building of its first `at` group. A bottleneck keeps the `nextStep` it had from `moreCapacity`, unchanged. A start whose `at` is empty gets none. Commit `47157c7`, reverted in `e95a8c2`.
- **Tests first:**
  - `ExplanationTests.Gives_the_model_a_next_step_written_from_the_start_s_cause_its_item_and_its_building`, a theory with the 14 sentences below as literals.
  - `Gives_the_model_a_next_step_for_a_start_of_every_cause`, a theory over every cause code the MCP server has a term for (`TraceCauses.Codes`, new). A cause added later without a sentence fails here.
  - Both failed before the change (28 of 59; the bottleneck passed, as it had a next step already) and passed after. They went out with the revert.

### The sentences, for the owner's review

`{building}` is the first `at` group's building, `{item}` the start's item. The examples are the eval cases'.

| Cause term | Sentence | In the eval |
|---|---|---|
| *too few producers* | Build more {building} machines that make {item}. | Build more Smelter machines that make Iron Ingot. |
| *bottleneck* | unchanged: from `moreCapacity` | Rebuild it as Conveyor Belt Mk.2. |
| *source at its limit* | Upgrade the {building}, or build another one for {item}. | Upgrade the Miner Mk.1, or build another one for Iron Ore. |
| *taken by others* | Build another {building} that makes {item}, for the machines asked about alone. | Build another Smelter that makes Iron Ingot, for the machines asked about alone. |
| *nothing brings it* | Connect a producer of {item} to the {building}. | Connect a producer of Iron Ingot to the Conveyor Belt Mk.1. |
| *without a recipe* | Set the {building}'s recipe to one that makes {item}. | Set the Smelter's recipe to one that makes Iron Ingot. |
| *unknown supply* | Check that enough {item} reaches the {building}. | Check that enough Iron Ingot reaches the Storage Container. |
| *producer output blocked* | Give every output of the {building} machines a way out, so they keep making {item}. | Give every output of the Packager machines a way out, so they keep making Empty Canister. |
| *unclear* | Look at the {building} in the game to see what holds back the {item}. | Look at the Miner Mk.1 in the game to see what holds back the Iron Ore. |
| *too few consumers* | Build more {building} machines that take {item}. | Build more Constructor machines that take Iron Ingot. |
| *supplied by others* | Send the {building} machines less {item} from other producers. | Send the Constructor machines less Iron Ingot from other producers. |
| *consumer starved* | Bring the {building} machines more of their other inputs, so they take more {item}. | Bring the Assembler machines more of their other inputs, so they take more Iron Plate. |
| *storage full* | Empty the {building}, or build a line that takes the {item} on from it. | Empty the Storage Container, or build a line that takes the Iron Ingot on from it. |
| *nowhere to go* | Connect the {building} to a machine that takes {item}. | Connect the Conveyor Belt Mk.1 to a machine that takes Iron Ingot. |
| *no drone refuels here* | Send a drone to refuel at the {building}, or take the {item} out of its fuel slot. | Send a drone to refuel at the Drone Port, or take the Packaged Fuel out of its fuel slot. |

Each sentence is an action alone and doesn't word the cause again, so the cause term stays where it is (the lesson of steps 143 to 146).

## Design

- **The module that owns it:** the Assistant's `Explaining/ExplanationPrompt`, which rewrites the trace for the model, as for the bottleneck's `nextStep` (`NextStep`), the `way` and *none set* (step 142). One new private function, `NextStepFrom(cause, item, building)`, a `switch` on the API's cause code.
- **Interface:** unchanged. `For` takes the same arguments; only the facts it writes change, and the fingerprint with them. `TraceCauses` in the MCP server got `Codes`, the codes it has a term for, read only by the test.
- **Deletion test:** delete `NextStepFrom` and the model reads every start but a bottleneck without a step, as before. That is what the run measured as better on *cause*, so after the drop it is deleted.

## The run

Qwen (`qwen2.5:7b`) on the GPU, every case, 3 repeats (`2026-11-29T14-24-43Z`), held to the newest committed run, `2026-11-29T14-14-53Z` (step 146). The prompt changed for 18 of 19 cases: every one but *bottleneck*. The runner ran the confirm run itself.

| Check | Pooled before | Pooled after | Confirm |
|---|---|---|---|
| numbers | 100% | 100% | 100% |
| names | 94% | 100% | 100% |
| cause | 87% | **56%** | **59%** |
| panel | 100% | 100% | 100% |
| sentences | 93% | 93% | 93% |

- **Verdict:** *Drop: a check's pooled rate fell, and fell again in the confirm run.*
- **Overall rates** (every case): numbers 100%, names 98% (from 95%), cause 58% (from 88%), panel 100%, sentences 93% (unchanged).
- **The run's file is kept, not committed:** `evals/explain-a-finding/trials/147/2026-11-29T14-24-43Z.json`, in the git-ignored `trials/`, so the guardrail doesn't read it. The run had been written with `--baseline`; `baseline.json` went back to step 146's.
- **Where cause fell** (passes of 3, before → after): *too few producers* 3 → 0, *nowhere to go* 3 → 0, *no drone refuels here* 3 → 0, *test world: rod constructor* 3 → 0, *producer output blocked* 2 → 0, *two starts* 2 → 0 (its *unknown supply* start), *too few consumers* 3 → 2, *fuel generator* 3 → 2. It rose on *unknown supply*, 2 → 3. *Consumer starved* stays at 0.
- **What the answers say now:** every answer gives its next step, nearly as written ("To address this, build more Smelter machines that make Iron Ingot."). The cause is worded around it, in words the glossary doesn't have:
  - *too few producers*: "there are not enough Smelter machines producing Iron Ingot", 3 of 3;
  - *nowhere to go*: "the Conveyor Belt Mk.1 at the output is leading to nothing", or "connected to nowhere";
  - *no drone refuels here*: "a drone does not refuel at the Drone Port";
  - *nothing brings it* (rod constructor): "there is no supply of Iron Ingot available";
  - *producer output blocked*: "the Empty Canisters they produce are not getting away from the building".

## For the owner

- **The next steps got better; the cause check fell.** Every answer now has a step that follows from its cause, where before many chased a cause the facts don't give (step 137: "check the recipe for Iron Plate" for *unknown supply*, "adding a different type of belt" for *nowhere to go*). *Without a recipe* now sets the Smelter's recipe to Iron Ingot, the wrong step step 142 left. The code checks can't see this; the judge (#118) can.
- **The falls look like wordings, not wrong causes.** Each failing answer above says its cause right, in a paraphrase the glossary's **In plain words** lacks. Adding them ("not enough … machines producing", "leading to nothing", "connected to nowhere", "does not refuel", "no supply of", "not getting away") would change only what the check accepts, so it would be the owner's choice, as proposals 10 to 12 of step 137 were.
- **Options:**
  - keep the change by the owner's decision, and commit a run with it (as step 146 did);
  - add the wordings to the glossary, re-grade this run, and decide on that;
  - drop it and go on to #117.
- **Supplied by others** is still read backwards ("they are supplied by others, specifically the Constructor machines"), and the step "send the Constructor machines less Iron Ingot from other producers" doesn't fix the reading: it passes every check 3 of 3, as in step 146.

## .NET points

| Here | In Java / Spring (or TypeScript) |
|---|---|
| **`?[0]` on an empty `JsonArray` throws:** `properties["at"]?[0]` is a null check on `at`, not a bounds check, and the downstream tests' `"at": []` threw `ArgumentOutOfRangeException`. The fix tests the count in the pattern: `properties["at"] is JsonArray { Count: > 0 } groups`. Primer: *`?[0]` on an empty `JsonArray` throws*. | Java's `list.get(0)` throws too; Jackson's `node.path("at").path(0)` gives a missing node. TypeScript's `at?.[0]` gives `undefined`. |
| **CS0136 again:** `item` and `code` were taken by other locals of `Simplify`'s `switch`, so the pattern variables became `startItem` and `causeOfStart`. Primer: *A pattern variable can't reuse a name anywhere in its switch section*. | Java's classic `switch` shares one scope across its cases too. |
| **A theory over a dictionary's keys:** `public static TheoryData<string> Causes => [.. TraceCauses.Codes];` with `[MemberData(nameof(Causes))]` runs once per code; the collection expression fills `TheoryData`. `TraceCauses` is internal and visible through `InternalsVisibleTo`. | JUnit 5's `@MethodSource` returning a `Stream<String>`. |
| **A `switch` expression with string patterns** returns the sentence, and `_ => null` makes a cause without one give none. | Java 14's `switch` expression with `case "tooFewProducers" -> …; default -> null;`. |

## Choices to overrule

- **The building is the first `at` group's.** Every eval case has one group. With several, the step names the first.
- **A start with an empty `at` gets no step:** there is no building to fill in.
- **The rule in the prompt stays as it was** ("A start with a nextStep: that is the next step for it…"), so the run measures the facts alone.
- **Keyed on the API's cause code,** not on the term, as step 142's *none set*.
- **`TraceCauses.Codes`** was added to the MCP server for the test; it went out with the revert.

**Test run:** with the change, `dotnet test tests/SatisfactoryLedger.Assistant.Tests` passed 59 of 59. After the revert, `dotnet test SatisfactoryLedger.slnx` passed 1491 of 1491 (Docker running), with the guardrails reading step 146's run.

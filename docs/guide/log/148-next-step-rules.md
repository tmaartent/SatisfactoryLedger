# Step 148 · Two prompt rules on the next step (both dropped)

Issue #117, of spec #109 (ADR-0035): the judge's proposals 8 and 9 (step 137). Branch `feat/next-step-rules`, on `feat/judge-proposals`. Two changes, one eval run each, judged by the pooled keep-or-drop rule of step 141. In both runs a pooled rate fell, and fell again in the confirm run. Both changes are reverted and go back to the owner.

Step 147 was dropped, so only a bottleneck start carries a `nextStep`. The rules still went into the prompt, as the ticket asks: rule A speaks of every next step, rule B of a `nextStep` the facts give.

## The changes (both reverted)

Both are lines of `ExplanationPrompt.Rules`, the system prompt.

1. **The paragraph** (proposal 8). A new rule after the one on the cause: "Keep the next step in the same paragraph as its cause: no blank lines." Commit `d3e60c3`, reverted in `746d8f3`.
2. **A sentence of its own** (proposal 9). The `nextStep` rule said "Give it as written, and suggest no other belt, lift or pipe." It now says "Give it as the facts word it, in a sentence of its own, and suggest…". Commit `a700e9a`, reverted in `a73cfc1`. A was dropped, so B ran on the baseline, without A.

- **Tests first:** `ExplanationTests.Tells_the_model_to_keep_the_next_step_in_its_cause_s_paragraph_with_no_blank_lines` and `Tells_the_model_to_give_a_next_step_as_the_facts_word_it_in_a_sentence_of_its_own`. Each reads the system message the fake chat client got and asserts the rule's text. Each failed before its change and passed after. Both went out with their reverts and are in the feat commits.

## Design

- **The module that owns it:** the Assistant's `Explaining/ExplanationPrompt`, whose `Rules` constant is what the model is told.
- **Interface:** unchanged. Only the prompt's text changes, and the fingerprint with it.
- **Deletion test:** nothing new to delete. Each change is one line of the rules.

## The runs

Qwen (`qwen2.5:7b`) on the GPU, every case, 3 repeats. Both are held to the newest committed run, `2026-11-29T14-14-53Z` (step 146, re-graded in step 147, `04c57f0`). A rule is in the system prompt, so the prompt changed for all 19 cases and the pool is every case. The runner ran each confirm run itself.

**A. The paragraph** (`2026-11-29T14-55-09Z`)

| Check (pooled, 19 cases) | Before | After | Confirm |
|---|---|---|---|
| numbers | 100% | 100% | 100% |
| names | 95% | 93% | 96% |
| cause | 91% | **88%** | **84%** |
| panel | 100% | 100% | 100% |
| sentences | 93% | 95% | 98% |

- **Verdict:** *Drop: a check's pooled rate fell, and fell again in the confirm run.*
- **The cases changed** (passes of 3, before → after): cause on *producer output blocked* 3 → 1, *unclear* 3 → 2, and *unknown supply* 2 → 3; names on *nothing brings it* 3 → 2; sentences on *consumer starved* 3 → 2, *test world: smelters* 3 → 2, *two starts* 1 → 2 and *fuel generator* 1 → 3.
- **What the answers say:** the rule did what it was for where it could. *Two starts* still puts each start in a paragraph of its own, but #2 and #3 no longer split a start's next step from its cause. *Producer output blocked* fell on "the Empty Canister producers are blocked", the same wording that isn't *producer output blocked* in step 146. In the confirm run cause failed on *consumer starved* (3), *unclear* (2), *fuel generator* (2), *unknown supply* and *test world: smelters* (1 each).

**B. A sentence of its own** (`2026-11-29T15-01-40Z`)

| Check (pooled, 19 cases) | Before | After | Confirm |
|---|---|---|---|
| numbers | 100% | 100% | 100% |
| names | 95% | **89%** | **91%** |
| cause | 91% | **77%** | **82%** |
| panel | 100% | 100% | 100% |
| sentences | 93% | **56%** | **70%** |

- **Verdict:** *Drop: a check's pooled rate fell, and fell again in the confirm run.*
- **The cases changed:** sentences fell in 11 cases, to 0 of 3 on *without a recipe*, *unclear*, *no drone refuels here* and *two starts*. Cause fell on *producer output blocked* 3 → 1, *nowhere to go* 3 → 1, *fuel generator* 3 → 1, *two starts* 2 → 0 and *nothing brings it* 3 → 2; it rose on *unknown supply*, 2 → 3. Names fell on *unknown supply* 3 → 1 and *unclear* 3 → 2.
- **What the answers say:** the model read "a sentence of its own" as a paragraph of its own. It puts every next step after a blank line, the bottleneck's included: "…leading to a shortage of the necessary input.\n\nTo address this, you should set a recipe for Iron Plate at the Smelter." That's what the *sentences* check fails. The one case with a `nextStep`, *bottleneck*, passes every check 3 of 3, before and after, and one answer still pastes it mid-sentence ("so the next step is to Rebuild it as Conveyor Belt Mk.2").

**Overall rates** (every case, the same as pooled here): A 100%, 93%, 88%, 100%, 95%; B 100%, 89%, 77%, 100%, 56%; before 100%, 95%, 91%, 100%, 93% (numbers, names, cause, panel, sentences).

**The run files are kept, not committed**, in the git-ignored `trials/`: `evals/explain-a-finding/trials/148/paragraph/2026-11-29T14-55-09Z.json` and `trials/148/sentence/2026-11-29T15-01-40Z.json`. Each was written with `--baseline`, and `baseline.json` went back to step 146's after each. The runner writes no file for its confirm runs.

## For the owner

- **Rule A is close.** Cause fell by one answer in 57 (52 to 50), then by four in the confirm run; sentences rose in both. The fall is in the flaky cases of steps 142 to 147 (*producer output blocked*, *unclear*, *consumer starved*), not in an answer the rule touched. The owner can keep it by decision, as in step 146, or rerun it.
- **Rule B harms as worded.** "In a sentence of its own" turned into a blank line before the step. It could only help beside rule A, which forbids the blank line, or with step 147's next steps, which give it a `nextStep` to place. Running B on top of A is the obvious next try if A is kept.
- **The bottleneck answer that pastes the step mid-sentence** (proposal 9's reason) is still there in B: the rule didn't reach the one case it was written for.

## .NET points

None new: both changes are a line of a raw string literal (`"""`, primer: *Raw string literals*), and the tests read the system message the fake chat client got. No primer entry.

## Choices to overrule

- **Rule A says "its cause"** rather than the proposal's "the cause", so with two starts each step stays with its own.
- **Rule B rewords the `nextStep` rule** rather than adding a line, so the model reads one rule about a `nextStep`, not two.
- **B ran without A,** as the loop says for a dropped change.

**Test run:** with each change, `dotnet test tests/SatisfactoryLedger.Assistant.Tests` passed 31 of 31, and `dotnet test SatisfactoryLedger.slnx` passed 1506 of 1507: only the fingerprint guardrail failed, as it does until a run is committed. After both reverts, `dotnet test SatisfactoryLedger.slnx` passed 1506 of 1506 (Docker running), with the guardrails reading step 146's run.

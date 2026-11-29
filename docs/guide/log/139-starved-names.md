# Step 139 · A starved consumer names what it lacks (dropped)

Issue #111, of spec #109 (ADR-0035): the judge's proposal 1 (step 137). Branch `feat/starved-names`, on `feat/judge-proposals`. Run by the loop per proposal: one change, one eval run. A check fell, so the change is reverted, the run isn't committed and the proposal goes back to the owner.

## The change (reverted)

- `ExplanationPrompt.Simplify` turned a start's `shortOf` object into the names of what it lacks (`{"Screws": 0}` became `["Screws"]`), where before it dropped the numbers and the object reached the model empty.
- `trace_downstream`'s description said "'shortOf' says which" in place of "…, in percent".
- **Tests first:** `ExplanationTests.Names_the_inputs_a_starved_consumer_lacks_without_their_numbers` and `TraceToolsTests.Describes_what_a_starved_consumer_lacks_by_name_alone`. Both failed before the change and passed after. They went out with the revert, because they pin the behaviour that was taken back. They are in commit `753067c` if the owner keeps the proposal.

## The run

Qwen (`qwen2.5:7b`) on the GPU, every case, 3 repeats (`2026-11-29T09-54-59Z`, not committed). Held to the baseline `2026-11-29T08-18-12Z`:

| Check | Before | After |
|---|---|---|
| numbers | 100% | 100% |
| names | 94.74% | 94.74% |
| cause | 89.47% | **78.95%** |
| panel | 100% | 100% |
| sentences | 92.98% | **85.96%** |

**The cases that changed**, with the tool each asks:

- `trace_downstream` (the facts or the description changed):
  - *test world: smelters*: cause 3/3 to 0/3. All three say the smelters are "supplied by the Constructor", which is the cause turned around.
  - *storage full*: names 1/3 to 0/3.
  - *consumer starved*: no check moved. All three answers now say the Constructors lack Screws. Before, all three said Iron Plate.
- `trace_upstream` (the same prompt as in the baseline, word for word):
  - *generators: fuel generator*: cause 2/3 to 0/3, sentences 2/3 to 3/3.
  - *producer output blocked*: cause 3/3 to 2/3, sentences 3/3 to 2/3.
  - *unclear*: cause 2/3 to 1/3, sentences 3/3 to 1/3.
  - *unknown supply*: cause 2/3 to 3/3, names 2/3 to 3/3, sentences 3/3 to 1/3.
  - *without a recipe*: sentences 3/3 to 2/3.
  - *two starts*: sentences 0/3 to 1/3.

## For the owner

- **Most of the fall is noise.** Every `trace_upstream` case read the same prompt as before, yet the *sentences* fall comes from them alone, and so does part of the *cause* fall. Ollama doesn't sample the same way twice, and at 3 repeats one answer moves a case by 33 points. The guardrail already calls *producer output blocked*, *unknown supply*, *without a recipe*, *unclear* and *two starts* flaky.
- **One fall could be real:** *test world: smelters* lost *cause* 3 of 3 after the downstream description changed, by "in percent" alone. *Supplied by others* is the one the model turns around in step 137 (proposal 2), so a small wording change may tip it.
- **The proposal does what it was meant to:** the *consumer starved* answers name the input that's missing.
- **Options:** run again to tell the noise from the fall, keep the `shortOf` change without the description edit, or raise the repeats for this kind of decision.

**Test run:** `dotnet test SatisfactoryLedger.slnx` passed after the revert, 1473 of 1473 (Docker running), guardrails included.

# Step 149 · The final run, judged

Issue #118, of spec #109 (ADR-0035): the spec's last ticket. Branch `feat/judge-final-run`, on `feat/judge-proposals`. No code changed. A Claude Code session read the last committed run, `evals/explain-a-finding/runs/2026-11-29T14-14-53Z.json` (#115's *taken by others* run, which the owner kept, re-graded in `04c57f0`). It is the newest file in `runs/` and the one `baseline.json` points to. The session wrote into it a `judgement` per answer and the run's `proposals`, as step 137 did for the first run.

## How it was judged

As in step 137, with the same strictness:

- **Faithful:** the answer says nothing the facts don't give, and nothing against them. The facts are read as the model reads them (`ExplanationPrompt.ForTheModel`, as it is on this branch: `shortOf` as names, *none set* at a start without a recipe, the start's `way`), and the case's story settles what they leave open.
- **Next step follows:** the answer gives a step the player can take, and every step it offers deals with the cause the facts give. A step must follow in full. An answer with no step fails, and so does a step that checks what the facts already settle.
- **The proposals** point to their answers as `<case> #<repeat>`, at the end of each proposal's text. A script checked that every pointer names an answer in the run, and that the run still parses.

## Verdicts

Of the 57 answers, **28 are faithful** (the first run: 28) and in **24 the next step follows** (the first run: 28). 19 are both (22), 24 are neither (23).

| Case | Faithful, first → final | Next step follows, first → final |
|---|---|---|
| too few producers | 1 → 1 | 0 → 0 |
| bottleneck | 3 → 3 | 3 → 3 |
| source at its limit | 3 → 3 | 3 → 3 |
| taken by others | 1 → **3** | 0 → 0 |
| producer output blocked | 0 → 0 | 1 → 0 |
| unknown supply | 0 → 0 | 0 → 0 |
| nothing brings it | 2 → 1 | 3 → **1** |
| without a recipe | 0 → 0 | 0 → 0 |
| unclear | 2 → 1 | 3 → **0** |
| too few consumers | 3 → **1** | 0 → **3** |
| supplied by others | 0 → 0 | 1 → 0 |
| consumer starved | 0 → 0 | 0 → **2** |
| storage full | 2 → 3 | 3 → 3 |
| nowhere to go | 3 → 3 | 3 → 2 |
| no drone refuels here | 3 → 3 | 3 → 3 |
| two starts | 0 → 0 | 0 → 0 |
| test world: rod constructor | 3 → 3 | 3 → 2 |
| test world: smelters | 0 → 0 | 0 → 0 |
| generators: fuel generator | 2 → 3 | 2 → 2 |
| **Total** | **28 → 28** | **28 → 24** |

**The explanations didn't get better; the checks did.** *Cause* rose from 71.93% to 91.23% over the spec, and the answers that pass all five checks from 35 to 45. Faithfulness stayed at 28 and the next steps fell by four. At 3 repeats one answer moves a case by 33 points, and the control run (step 140) moved five of nineteen cases with nothing changed, so most single-answer moves above are noise. Three moves aren't:

- ***Taken by others* is read right now**, 3 of 3, with no surplus (#115, kept by the owner). Its steps still don't follow: each asks for more Iron Ingot production, which the facts say is enough.
- ***Too few consumers* gives a step now and says something wrong with it**: two answers copy the description's "on all that's sent" and add that the Iron Ingot "is fully consumed".
- ***Consumer starved* names Screws now** (#111), and the step "ensure enough Screws for the Assembler" follows in 2 of 3. All three still put the lack on the Constructor ("they lack Screws"), so none is faithful.

*Without a recipe* has the cause right in 3 of 3 since #112 ("no recipe set for the Smelter"), and is still unfaithful in 3 of 3: it adds that the Smelter "is not producing Iron Plate" and sets Iron Plate at the Smelter.

## What changed since the first run

Kept:

| Ticket | Step | Change | Rates |
|---|---|---|---|
| #110 | 138 | Three more **In plain words** wordings (re-grade only) | cause 71.93% → 89.47% on the first run, re-graded |
| #111 | 139 | A starved consumer's `shortOf` as names | first attempt dropped (cause 89.47% → 78.95%, sentences 92.98% → 85.96%, before the pooled rule). Second attempt kept: pooled cause 81% → 86% over 7 cases; overall names 92.98%, cause 84.21%, sentences 96.49% |
| #112 | 142 | `"recipe": "none set"` at a start without a recipe | pooled sentences 67% → 100% (1 case); overall names 91.23%, cause 89.47%, sentences 94.74% |
| #115 | 146 | *Taken by others* from the producers' side, **kept by the owner against the rule** | the rule's runs: pooled cause 92% → 83%, confirm 81%. The committed run: pooled cause 92% → 89%, confirm 81%; sentences 94% → 89%, confirm 89%; overall names 95%, cause 88%, sentences 93% |
| #116 | 147 | The wider **In plain words** wordings (re-grade only) | this run's cause 88% → 91% |

Dropped:

| Ticket | Step | Change | Rates (pooled, before → after, confirm) |
|---|---|---|---|
| #113 | 143 | `cannotLeave` as a field | cause 83% → 0%, confirm 33% |
| #113 | 145 | The blocked output in the start's `way` | cause 83% → 33%, confirm 0% |
| #114 | 144 | The glossary's meanings quoted in the prompt | cause 89% → 61%, confirm 60%; sentences 95% → 89%, confirm 96% |
| #115 | 146 | *Supplied by others* from the producers' side | cause 86% → 76%, confirm 76% |
| #116 | 147 | A `nextStep` for every cause | cause 87% → 56%, confirm 59%; re-graded with the wider wordings 91% → 89%; a confirm run 80%, the runner's confirm 85% |
| #117 A | 148 | Keep the next step in its cause's paragraph | cause 91% → 88%, confirm 84% |
| #117 B | 148 | The `nextStep` in a sentence of its own | cause 91% → 77%, confirm 82%; names 95% → 89%, confirm 91%; sentences 93% → 56%, confirm 70% |

The final run's rates, against the first run's: numbers 100% (100%), names 94.74% (94.74%), cause 91.23% (71.93%), panel 100% (100%), sentences 92.98% (92.98%).

## Checks against faithfulness, for the owner

- **22 answers pass every check and are unfaithful** (the first run: 16 of 35). Only 14 of the 45 that pass every check are both faithful and give a step that follows (the first run: 14 of 35). The cause check reads the term, and the model names the term, often copied from the tool's description, and then says something against it:
  - *without a recipe* #1–#3: "no recipe set for the Smelter", then Iron Plate at the Smelter;
  - *supplied by others* #1–#3 and *test world: smelters* #1–#3: the term, then the cause turned around;
  - *producer output blocked* #1–#3: the Empty Canisters can't get away (the wrong output);
  - *too few consumers* #1, #2: "on all that's sent", then "fully consumed";
  - *too few producers* #1, #2: "all the Iron Ore they receive is processed";
  - *unknown supply* #1, #3, *nothing brings it* #1, #3, *unclear* #1, #3: the term, then a meaning the facts don't give.
- **The reverse, 5 answers fail a check and are faithful:** *storage full* #1–#3 on *names* ("storage container" in lower case; the check is right, step 137) and *generators: fuel generator* #1, #3 on *sentences* (four sentences). No faithful answer fails *cause* in this run. The dropped changes of steps 144, 145 and 147 are where *cause* failed answers that read as faithful; those runs weren't committed, so they aren't judged here.
- ***Supplied by others* is still read backwards, in all 6 answers.** The first run's reading ("the Constructor takes everything", "provides Iron Ingot to other consumers") is still there in *supplied by others* #2, #3, and a new one joins it: the Constructor is named as the "other" that supplies the Smelters, and the Smelters "lack Iron Ingot to process" (#1, *test world: smelters* #2, #3). Every one passes *cause*.
- **No check sees the next step.** 33 of 57 answers give none that follows, and 28 of them pass every check.

## Proposals for the owner

Each one is in the run's `proposals`, with the answers that call for it.

1. **Facts, *supplied by others*:** say it in the start's `way`, naming both sides: "…, to the Constructor (Iron Plate) machines, which also take Iron Ingot from other producers, so they take less from these." The description alone didn't fix it (step 146).
2. **Facts, *consumer starved*:** end the downstream `way` at the consumer's lack ("…, to the Assembler (Reinforced Iron Plate) machines, which are short of Screws"), so the lack isn't put on the machines asked about.
3. **Facts, the bare terms:** give *unknown supply*, *nothing brings it* and *unclear* a short meaning in the tool's description, in the `term (meaning)` form #115 kept, not the whole glossary that #114 quoted.
4. **Facts, the parentheses the model copies:** reword *too few consumers* ("they run at full speed and can't take more") and *too few producers* ("all they make arrives, but it is too little").
5. **Facts, the next step:** 33 answers give no step that follows. Step 147's next steps followed in its trial and were dropped on the cause check alone: keep them by decision, or rerun step 147 and judge it.
6. **Facts, *producer output blocked*:** rerun step 145's `way` sentence with the term in it ("… so their output is blocked: their Water can't leave") and judge it. It got one answer in three right, where every other attempt got none.
7. **Loop:** keep or drop a change aimed at faithfulness (as #113 to #116 were) on a judged run of the cases it touches, since the cause check passes 22 unfaithful answers and can't tell such a change from noise.

## Choices to overrule

- **A step must follow in full,** as in step 137. A more lenient judge would pass *taken by others* #1, #3 (more Smelter capacity, or the Constructor first), *nowhere to go* #1 ("a different type of belt or a storage station") and *unclear* #2 ("ensure it has enough resources").
- ***Too few consumers* #1, #2 are unfaithful** on "fully consumed", which reads as all the Iron Ingot being used. A reader who takes it as the Constructor running flat out would pass them, and the faithful total would be 30.
- ***Consumer starved* #1, #3 are unfaithful** on "they lack Screws" said of the Constructor, as step 147 read it, though the same sentence names the Assembler's need.
- **The step-147 trial isn't judged:** it is git-ignored and not on this branch. Proposal 5 rests on step 147's own reading of it.

**Test run:** `dotnet test SatisfactoryLedger.slnx` passed, 1506 of 1506 (Docker running), with the guardrails reading the judged run: its judgements and proposals don't change what they check.

**Files:** `evals/explain-a-finding/runs/2026-11-29T14-14-53Z.json`, this log.

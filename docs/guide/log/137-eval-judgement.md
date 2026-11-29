# Step 137 · The first run, judged

Issue #100, of spec #92 (ADR-0035): step 7 of the spec's order. Branch `feat/eval-judgement`, on `feat/eval-baseline`. No code changed. A Claude Code session read the committed run `evals/explain-a-finding/runs/2026-11-29T08-18-12Z.json` and wrote into it what code can't check: a `judgement` per answer (`faithful`, `nextStepFollows`, `reason`) and the run's `proposals`. The results model already had the fields (`Judgement`, `EvalRun.Proposals`, step 134), so no test came first. None of the proposals is applied: changing the prompt comes in later steps.

## How it was judged

- **Faithful:** the answer says nothing the facts don't give, and nothing against them. The facts are the case's trace answer as the run recorded it, read as the model reads them (`ExplanationPrompt.ForTheModel`: no numbers, ids, positions or `others`). The case's story settles what the facts leave open.
- **Next step follows:** the answer gives a step the player can take, and every step it offers deals with the cause the facts give. An answer with no step fails, since the rules ask for one. So does a step that checks something the facts already settle, or chases a cause they don't give.
- **The proposals** point to their answers as `<case> #<repeat>`, at the end of each proposal's text. `Proposals` is a list of strings, so the pointer is in the text and not a field. A script checked that every pointer names an answer in the run.

## Verdicts

Of the 57 answers, **28 are faithful** and in **28 the next step follows**. 22 are both, 23 are neither.

| Case | #1 | #2 | #3 |
|---|---|---|---|
| too few producers | faithful, no step | neither | neither |
| bottleneck | both | both | both |
| source at its limit | both | both | both |
| taken by others | neither | neither | faithful, step doesn't follow |
| producer output blocked | neither | neither | step follows only |
| unknown supply | neither | neither | neither |
| nothing brings it | both | both | step follows only |
| without a recipe | neither | neither | neither |
| unclear | step follows only | both | both |
| too few consumers | faithful, no step | faithful, no step | faithful, no step |
| supplied by others | step follows only | neither | neither |
| consumer starved | neither | neither | neither |
| storage full | both | step follows only | both |
| nowhere to go | both | both | both |
| no drone refuels here | both | both | both |
| two starts | neither | neither | neither |
| test world: rod constructor | both | both | both |
| test world: smelters | neither | neither | neither |
| generators: fuel generator | faithful, step doesn't follow | both | step follows only |

What the judge found that the checks can't:

- **Passing every code check doesn't mean it's right.** 35 answers pass all five checks. The judge finds 16 of them unfaithful, and only 14 both faithful and with a step that follows. *Without a recipe* passes every check in 3 of 3, and is wrong in 3 of 3: it says the Iron Plate recipe is missing, not the Smelter's.
- **The causes with a meaning in the tool's description go well, and those without one go badly.** *Bottleneck*, *source at its limit*, *nowhere to go* and *no drone refuels here* are faithful in all their answers. *Unknown supply*, *without a recipe*, the second start of *two starts*, and one answer each of *nothing brings it* and *unclear* make up a meaning the facts don't give.
- **Two facts the model needs don't reach it.** *Consumer starved*'s start says which other input the consumers lack in `shortOf` (`{"Screws": 0}`). `ExplanationPrompt.Simplify` drops every number, so the object reaches the model empty. This was read from the code, not run. The model then says the Constructor lacks Iron Plate, 3 of 3. *Producer output blocked* doesn't say which output can't leave, and the model pins it on the item that is short (5 of 6).
- ***Supplied by others* is turned around in all 6 answers**, and *taken by others* is read as a surplus in 2 of 3. The model reads that the consumers take everything, or supply others.
- **The only cause whose facts carry a `nextStep`, *bottleneck*, is the only one whose step follows in every answer.** *Too few producers* and *too few consumers* give no step in 6 of 6.

## Proposals for the owner

Each one is in the run's `proposals`, with the answers that call for it.

1. **Facts:** keep the names of the inputs a *consumer starved* start lacks (`"shortOf": ["Screws"]`), and drop "in percent" from the downstream tool's description.
2. **Facts:** describe *supplied by others* from the blocked producers' side ("the consumers also take this item from other producers, so they take less of it from these"), without the reference to the dropped `others`.
3. **Facts:** describe *taken by others* as "the producers make enough for these machines, but other machines get part of it first", without the reference to `others`.
4. **Facts:** give *unknown supply*, *nothing brings it*, *without a recipe* and *unclear* their glossary meaning in the tool's description.
5. **Facts:** in a *without a recipe* start, say in the start's `at` that the machine has no recipe set (`"recipe": "none set"`).
6. **Facts:** for *producer output blocked*, name the output that can't leave if the trace knows it. Otherwise, say it is another of the producers' outputs than the one that is short.
7. **Facts:** give every start a `nextStep` written from its cause, as a bottleneck has one.
8. **Prompt:** "Keep the next step in the same paragraph as the cause: no blank lines". *Two starts* fails *sentences* 3 of 3 on a paragraph of its own.
9. **Prompt:** "Give it as the facts word it, in a sentence of its own", so a `nextStep` isn't pasted mid-sentence ("by Rebuild it as…").
10. **Glossary**, *source at its limit*: add "producing all … it can".
11. **Glossary**, *producer output blocked*: add "can't be taken away", "blocked from leaving", "unable to get … output away" and "producers are blocked".
12. **Glossary**, *no drone refuels here*: add "lacks a drone".

Proposals 1 to 7 change what the model reads, and the fingerprint with it: each needs a new run (ADR-0035's loop). Proposals 10 to 12 change only what the *cause* check accepts. They would raise its pass rate on this run without a new one, so the owner decides whether to rewrite the run's outcomes or wait for the next run.

## Choices to overrule

- **A step must follow in full:** an answer that offers two steps, one of which chases a cause the facts don't give, fails *next step follows*. A more lenient judge would pass *taken by others* #3, *unknown supply* #3 and *two starts* #1.
- **Proposal 1 is read from the code:** the empty `shortOf` follows from `Simplify`. The run doesn't record the prompt as the model read it, so it can't show it.
- **Not proposed:** *storage full* fails *names* on "storage container" in lower case (2 of 3). The rules ask for the names as the facts give them, so the check is right and nothing is proposed.

**Test run:** `dotnet test SatisfactoryLedger.slnx` passed, 1462 of 1462 (Docker running), with the guardrails reading the judged run: its judgements and proposals don't change what they check.

## Re-graded after the review of PR #101

The owner decided how *names* and *cause* treat a closing paragraph (ADR-0035): paragraphs past the starts join the last start's text, so each start is still graded on its own. Only with fewer paragraphs than starts do they look in the whole text. Branch `fix/eval-review`.

- **How:** the runner got `--regrade <run>` (`EvalRun.Regraded`, tests in `EvalRunRegradeTests`). It reads the run, grades every answer's text anew against its case's recorded facts, and writes it back over itself. Then `--baseline` writes its rates as the baseline. No model runs. Answers, latencies, the fingerprint, the judgements and the proposals stay as they are. The run's stories stay too, so the *too few producers* story there still says "at half speed". The fixed story ("clocked at 50% runs at full speed") reaches neither the facts nor the fingerprint, and the next run records it.
- **Result:** nothing changed. The run and the baseline came out identical: numbers 100%, names 94.74%, cause 71.93%, panel 100%, sentences 92.98%, before and after. The only answers with more paragraphs than starts are *two starts* #1 to #3. They name each start, and its cause, in its own paragraph, so they passed with the whole text and still pass per start. *Sentences* fails them 3 of 3, as before.
- **The test helper:** `Passes(check, explanation, facts?, words?)` replaces `PassesTwoStarts` and the inline `Assert.Single(Grade(...))` calls in `ExplanationChecksTests`.
- **.NET:** slicing a `List<T>` with a range (`paragraphs[..n]`), in the primer.

**Files:** `evals/explain-a-finding/runs/2026-11-29T08-18-12Z.json`, this log.

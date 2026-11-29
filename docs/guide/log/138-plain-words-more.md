# Step 138 · Three more fair wordings

Issue #110, of spec #109 (ADR-0035): the judge's proposals 10 to 12 (step 137). Branch `feat/plain-words-more`, on `feat/judge-proposals`. Only **In plain words** lines in `GLOSSARY.md` changed, no definition, so what the model reads and the prompt fingerprint stay as they were.

## What changed

- *source at its limit* accepts "producing all … it can".
- *producer output blocked* accepts "can't be taken away", "blocked from leaving" and "unable to get … output away". Not "producers are blocked": the owner decided (2026-11-29) that a producer blocked on its input is another cause.
- *no drone refuels here* accepts "lacks a drone".
- **Tests first:** `PlainWordsTests.A_fair_wording_the_judge_proposed_says_its_cause` reads the real glossary (`PlainWords.FromGlossary`), one case per new wording, and `Producers_are_blocked_does_not_say_producer_output_blocked` pins the one the owner left out. All five cases failed before the glossary edit.

## Re-graded

The committed run `evals/explain-a-finding/runs/2026-11-29T08-18-12Z.json` was graded anew with `--regrade … --baseline`. No model ran.

- ***cause*: 71.93% before, 89.47% after** (41 to 51 of 57 answers). The other checks are unchanged: numbers 100%, names 94.74%, panel 100%, sentences 92.98%.
- By case: *source at its limit* 1/3 to 3/3, *producer output blocked* 0/3 to 3/3, *no drone refuels here* 0/3 to 3/3, *generators: fuel generator* 0/3 to 2/3.
- The run's judgements and proposals stay as they were: a regrade only rewrites the code checks' outcomes. The baseline now holds the new rates, so the next run must keep *cause* at 89.47%.

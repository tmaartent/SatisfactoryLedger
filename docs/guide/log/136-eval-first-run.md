# Step 136 · The first full eval run, committed as the baseline

Issue #99, of spec #92 (ADR-0035): step 6 of the spec's order. Branch `feat/eval-first-run`, on `feat/eval-baseline`. No code changed. The runner ran once against the real model and its output was committed, so the guardrails in `dotnet test` now check a real run. Before this they passed with "no run committed".

## What was run

```bash
dotnet run --project tools/SatisfactoryLedger.Assistant.Evals -- --baseline --volume satisfactoryledger.apphost-8efc104d2d-ollama-ollama
```

- **The model:** `qwen2.5:7b` on Ollama 0.34.4, on the GPU (an RTX 4070 Laptop, 8 GB; about 6.7 GB in use while it ran), using the AppHost's model volume.
- **The cases:** all 19, the two-start case included, 3 repeats each, so 57 answers from 60 calls (the two-start case makes one call per start). The median call took 1.3 s and the slowest 6.9 s. The whole run took about a minute and a half.
- **The prompt's fingerprint:** `9ccc2c7d…a9ccb28e`.
- **Written:** `evals/explain-a-finding/runs/2026-11-29T08-18-12Z.json` (each answer's text, each check's outcome and why, the latency of each call, the fingerprint) and `evals/explain-a-finding/baseline.json`, which `--baseline` wrote from the same run.

## Pass rates per check (the baseline)

| Check | Pass rate | Answers that failed it |
|---|---|---|
| numbers | 100% | none |
| names | 95% | 3 of 57: *storage full* (2), *unknown supply* (1). Each time the building wasn't called "Storage Container" |
| cause | 72% | 16 of 57, see below |
| panel | 100% | none |
| sentences | 93% | 4 of 57: *two starts* (3), *generators: fuel generator* (1) |

## Flaky cases

These cases passed a check in some repeats and failed it in others:

- **source at its limit**: *cause*, failed 2 of 3
- **unknown supply**: *names* and *cause*, each failed 1 of 3
- **unclear**: *cause*, failed 1 of 3
- **storage full**: *names*, failed 2 of 3
- **generators: fuel generator**: *sentences*, failed 1 of 3

## Failing every time

These failures aren't flaky. They are the model's steady weak points, and they're now part of the baseline:

- ***cause* fails 3 of 3** on *producer output blocked*, *consumer starved*, *no drone refuels here* and *generators: fuel generator* (also producer output blocked). In each, Qwen describes the situation but uses neither the glossary term nor its In plain words.
- ***sentences* fails 3 of 3 on *two starts***, with "3 paragraphs for 2 starts": the answer for the second start ends with a paragraph of advice of its own ("Next, you should check…"). *Names* and *cause* pass in all three repeats, because they fall back to the whole text when the paragraph count is off (step 135's choice). **For the owner:** this is the model's behaviour, but it also means a start's answer can't contain a blank line without failing *sentences*. Whether to change the prompt or the check is a question for a later step (#100 or after). *(Since the review of PR #101, a closing paragraph joins the last start's text instead: see step 137's re-grade.)*

## Closing verdict

The runner, and the guardrail test in `dotnet test`, both say: *1 run(s); the newest, 2026-11-29T08-18-12Z.json, held to the baseline of 2026-11-29T08-18-12Z.json.* followed by the flaky cases above, and *The guardrails hold.*: the run is valid, it is at the baseline, and it uses the current fingerprint.

**Test run:** `dotnet test SatisfactoryLedger.slnx` passed, 1462 of 1462 (Docker running), with the guardrails checking this run.

## Choices to overrule

- **The baseline is this run as it is,** weak points included: ADR-0035 makes the baseline the floor a change must reach, not a target. Raising it is for a prompt change that is run and evaluated.

**Files:** `evals/explain-a-finding/runs/2026-11-29T08-18-12Z.json`, `evals/explain-a-finding/baseline.json`, this log.

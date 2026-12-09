# 2026-12-09 · Keep or drop on a judged run

Issue #122 (spec #121), the judge's proposal 7 from step 149: the eval loop keeps or drops a change aimed at faithfulness on the judgements, since the cause check passes unfaithful answers. The rule was settled with the owner first and is in ADR-0035, under *The loop*.

## The rule

- **When:** both the run and the newest committed run before it have a judgement for every answer of the pooled cases (changed, and in the previous run). There's no flag. Otherwise the code-check rule stands, and the verdict never reaches back to an older judged run.
- **Keep** only if, pooled, faithful rose (one answer is enough) and next step follows didn't fall.
- **Numbers, names, panel and sentences still gate**, with the confirm run; **cause gives way** to faithful.
- **Taken after the judging**, with `--verdict <run>`, without the model. A kept run is still written with `--baseline`, so a kept judged change may lower the cause baseline, and only that way.

## What was built

- `Results/RunComparison.cs`: `Of` also computes `Judged` (the judged rates, when both runs are judged) and reads a confirm run the run recorded against the same previous run. `Keep` gates on `GatingFalls` (every fall, or every fall but cause when judged) and then on `Judged.Keeps`. `Verdict()` adds the faithful and next-step lines, says "judged in both runs", gives the reason for a drop, and, when only the previous run is judged, says to judge this run and take the verdict again. `Recorded` is what the runner writes of its confirm run.
- `Results/JudgedRates.cs`, `JudgedRate.cs`: the two judged counts as pooled rates, then and now, with `Rose` and `Fell` at the runs' rounding.
- `Results/ConfirmRun.cs`, and `EvalRun.Confirm`: the confirm run's pooled pass rates and the run it was compared with. Its answers are still never written.
- `Results/EvalResults.cs`: `RunBefore(file)`, the committed run a verdict compares with.
- `Program.cs`, `Running/RunOptions.cs`: `--verdict <run>`. The runner now compares before it writes, so the run file holds its confirm run.
- Tests: `RunComparisonTests` (the judged rule, the recorded confirm run, the verdict's wording), `EvalResultsTests` (the run before, a confirm run written and read).

On the committed runs: `--verdict` on `2026-11-29T14-14-53Z.json` compares with `11-11-10Z`, which isn't judged, so it drops on sentences by the code-check rule (no confirm run recorded then). On `10-06-49Z` it says the previous run, `08-18-12Z`, is judged and this one should be judged too.

## Design

- **Owner of the concept:** `RunComparison`, in the eval tool. Its interface gains `Judged`, `GatingFalls` and `Recorded`; `Of`, `JudgeAsync`, `Keep` and `Verdict` keep their shape, so the runner and `--verdict` share one comparison.
- **Deletion test:** delete `JudgedRates` and its counting moves into `RunComparison` next to the pass rates; it stays because the judged counts have their own then-and-now and rounding. Delete `ConfirmRun` and `--verdict` can't see the confirm run without a GPU run (decided with the owner, Q6).

## .NET and C# points

- **A spread of `?:` with `[]` on both sides** needs a cast on one branch: `.. judged ? (string[])["a", "b"] : []`. New primer row beside the other collection-expression rows.
- **A new optional record parameter is a backwards-compatible JSON field:** `ConfirmRun? Confirm = null` on `EvalRun`; System.Text.Json reads older run files without it as `null`, as Jackson does for a missing field on a `@JsonCreator` record. `Proposals` went in the same way.

## Technical choices to overrule

- **A run only partly judged counts as not judged**, and the code-check rule applies.
- **The runner's closing lines** give the code-check verdict, plus the hint to judge when the previous run is judged.
- **`--regrade` keeps the recorded confirm run as it was**, graded by the checks of its day; a regrade changes check outcomes, not the confirm run.
- **The wording** of the verdict lines: "judged in both runs", "(fell, gives way to faithful)", "Keep, on the judgements: …", "Drop, on the judgements: …".

## Review fixes

`/code-review` (spec on the main model, standards on Sonnet) found these, fixed in one commit:

- **A kept judged run had no way to the baseline:** `--verdict <run> --baseline` now writes a kept run's pass rates as the baseline, and says "the baseline stays" on a drop.
- **A failed confirm run lost the run:** the runner writes the run first, then again with the confirm run's rates.
- **A recorded confirm run without every check** (one added since) is left out instead of throwing.
- **`--verdict` takes committed runs only**, so a trial isn't compared with trials. `Program.Verdict` no longer works out the results folder from the file's path.
- **"One answer more"** is a rate in the ADR: the same thing only with the same repeats in both runs.
- **The fallback test** the spec names: the new run unjudged, the code checks decide.
- **The glossary's Eval run** names keep or drop, the confirm run and the judged verdict.

Left as they are: `Judged is null` is asked in a few places in `RunComparison` (a strategy for two rules would be more code than the checks it replaces), and the names `PreviousJudged` and `Recorded`.

**Checks:** `scripts/agent/check.sh dotnet` passes (build, and every test with Docker running).

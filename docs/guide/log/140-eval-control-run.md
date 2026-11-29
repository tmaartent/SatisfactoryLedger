# Step 140 · A control run, and keep or drop on the changed cases

Issue #120, of spec #109 (ADR-0035). Branch `feat/eval-control-run`, on `feat/judge-proposals`. Step 139 showed that a fresh run of an unchanged prompt falls below a baseline that came from re-graded answers, and that 3 repeats move a check some 5 points on one flaky case. The owner decided (2026-11-29) that keep or drop is judged on the cases a change touched, against the previous committed run, and that the baseline comes from a measured run.

## Design

- **The module that owns it:** the eval tool's `Results/`. `RunComparison.Of(previousName, previous, current)` decides keep or drop, and `Verdict()` gives the runner's closing lines; `Fall` is one changed case that passes a check less often than before. `EvalFingerprint.OfCaseAsync` gives a case's own fingerprint, and `CaseResult` records it as `promptFingerprint`.
- **Interfaces:** the run's `promptFingerprint` means what it did, the hash of every case's prompts, so the guardrail is unchanged. `CaseResult` has one optional member more. `ExplanationPrompt.FingerprintOf` in the Assistant is reused as it is: a case's fingerprint is that hash over its own prompts. The app doesn't change.
- **A changed case** is one whose fingerprint differs from the previous run's, that the previous run lacks, or that either run has no fingerprint for. A changed case whose pass rate on a check fell (by more than the results' rounding) drops the change; a new case can't fall, having nothing to fall from.
- **Deletion test:**
  - Delete `RunComparison`, and whoever runs the loop compares two run files case by case by hand, as step 139 did. It holds the rule ADR-0035 now states, in one place.
  - Delete `Fall`, and the verdict needs a tuple in its place: shallow, a record of four values, kept for a name the tests and the verdict read.
  - Delete `OfCaseAsync`, and the runner writes `OfAsync([evalCase])`: shallow too, one line, kept so the per-case fingerprint has a name that its doc and `CaseResult`'s point to.
- **Seams (from the ticket):** the comparison over fixed runs, and the fingerprint over the real cases. The runner's wiring has no test of its own, as before; the control run proved it.

## How it was built

1. **The per-case fingerprint**, red first: `EvalFingerprintTests.A_case_s_own_fingerprint_is_of_what_its_model_reads_alone_not_of_the_run` failed to compile on the missing `OfCaseAsync`. `CaseResult.Of` takes it as an optional last argument, and `EvalRun.Regraded` keeps it (`EvalRunRegradeTests` now says so).
2. **The comparison**, one slice at a time in `RunComparisonTests`: a changed case that fell drops the change (red on the missing type); an unchanged case that falls doesn't; against a run without case fingerprints every case is changed; a case the previous run lacks is changed but can't fall; the verdict text; and the verdict with nothing changed. The verdict test failed once more on `P0`, below.
3. **The runner:** `EvalRunner` records each case's fingerprint; `Program` reads the newest committed run before writing the new one and prints the verdict after the guardrails' report. A trial (`--case`) is compared with the newest committed run too, on its one case.

## The control run

`dotnet run --project tools/SatisfactoryLedger.Assistant.Evals -- --baseline`: Qwen (`qwen2.5:7b`) on the GPU, every case, 3 repeats, on `feat/judge-proposals` with nothing the model reads changed. The run's fingerprint is the one before, `9ccc2c7d…a9ccb28e`, and every case now has its own. About a minute and a half. Written: `evals/explain-a-finding/runs/2026-11-29T10-06-49Z.json` and `baseline.json`.

| Check | Re-graded baseline (`2026-11-29T08-18-12Z`, step 138) | Control run (`2026-11-29T10-06-49Z`) |
|---|---|---|
| numbers | 100% | 100% |
| names | 94.74% | **92.98%** |
| cause | 89.47% | 89.47% |
| panel | 100% | 100% |
| sentences | 92.98% | 92.98% |

**The cases that moved,** with nothing changed:

- *storage full*: names 1/3 to 0/3. The building isn't called "Storage Container" (step 136's weak point).
- *unknown supply*: cause 2/3 to 3/3.
- *unclear*: cause 2/3 to 3/3, sentences 3/3 to 2/3.
- *nowhere to go*: cause 3/3 to 2/3.
- *generators: fuel generator*: cause 2/3 to 1/3, sentences 2/3 to 3/3.

So noise alone moves five of nineteen cases and one overall rate, by 1.75 points; *cause* and *sentences* land on the same rates by cancelling out. The guardrail calls *unknown supply* (names), *unclear* (sentences), *nowhere to go* (cause) and *generators: fuel generator* (cause) flaky.

**The closing verdict** was *Drop*: the previous run has no case fingerprints, so all 19 cases count as changed, and four of them fell (names in *storage full*, cause in *nowhere to go* and *generators: fuel generator*, sentences in *unclear*). That is the rule working on an older run, not a change to judge: the control run is the baseline on purpose. The next run, #111's re-run, is compared with this one on the cases its change touches only.

The guardrails hold: *2 run(s); the newest, 2026-11-29T10-06-49Z.json, held to the baseline of 2026-11-29T10-06-49Z.json.*

**Test run:** `dotnet test SatisfactoryLedger.slnx` passed, 1480 of 1480 (Docker running), the guardrails checking the control run; 102 of them in `Assistant.Evals.Tests`, 6 new in `RunComparisonTests` and 1 in `EvalFingerprintTests`.

## .NET points

| Here | In Java / Spring (or TypeScript) |
|---|---|
| **`P0` in the invariant culture** puts a space before the `%` (`67 %`), so the verdict formats `{rate * 100:0}%` inside `string.Create(CultureInfo.InvariantCulture, $"…")`, and a test can compare it as text on any machine. Primer: *Testing → `P0` in the invariant culture*. | `String.format(Locale.ROOT, "%.0f%%", rate * 100)`. |
| **A list pattern for the last item:** `committed.RunFiles() is [.., string newest] ? newest : null`. Primer: *Testing → A list pattern to take the last item*. | No list patterns in Java; `files.isEmpty() ? null : files.getLast()`. TypeScript: `files.at(-1) ?? null`. |
| **An optional positional member on a record** (`string? PromptFingerprint = null` last in `CaseResult`): System.Text.Json reads an older run without it as `null`, and every existing `new CaseResult(…)` still compiles. | A Java record has no default values: a second constructor, and Jackson's `@JsonProperty` with a null default. |
| **Collection expressions with a spread** build the verdict: `[first, .. checks.Select(…), last]`. | `Stream.concat(Stream.of(first), …)` or a `List` built with `add`; TypeScript `[first, ...lines, last]`. |

**Eval term** (primer, *Testing*): changed case, keep or drop.

## Choices to overrule

- **Older runs count every case as changed.** A run without case fingerprints can't say which cases a change touched, so the comparison judges them all, which is how the loop worked before. Only the run before this one is affected: from the control run on, every run records them.
- **Per case, not pooled:** a check falls when it falls in one changed case, as the ticket says. With 3 repeats one answer moves a case by 33 points, so a change that touches many cases still meets some noise; pooling the changed cases' answers would be the softer rule. *Overruled by the owner: step 141 pools, with a confirm run.*
- **A trial is compared too,** with the newest committed run on its one case, as a hint; only a full run is committed.

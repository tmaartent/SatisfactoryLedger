# Step 141 · Keep or drop, pooled and confirmed

Issue #120, follow-up, of spec #109 (ADR-0035). Branch `feat/eval-pooled-confirm`, on `feat/judge-proposals`. Step 140 judged keep or drop per case, and named pooling as the softer rule. The owner decided (2026-11-29) to pool, with a confirm run: in the control run 5 of 19 unchanged cases moved, and #114/#117 change every case's prompt, so a rule per case would drop on noise.

## Design

- **The module that owns it:** the eval tool's `Results/`, as before. `RunComparison.Of` now pools; `RunComparison.JudgeAsync(previousName, previous, current, rerun)` is keep or drop with the confirm run; `PooledRate` is one check's pooled rate then and now, and says whether it `Fell`. `Fall` is gone.
- **Interfaces:** `RunComparison` keeps `Changed`, `Falls`, `Keep` and `Verdict()`, and gains `Pooled` (the changed cases the previous run has) and `Confirm` (the confirm run's pooled rates, or none). A fall is now per check, not per case and check. The runner calls `JudgeAsync` with a lambda that runs the pooled cases on the model it already has. The app doesn't change.
- **The rule:** per check, the pass rate over every answer of the pooled cases, against the previous run's over the same cases. If one fell, the pooled cases run once more and are compared with the same previous run; drop only if a check that fell falls in the confirm run too.
- **Deletion test:**
  - Delete `PooledRate`, and `Rates`, `Falls` and the verdict each carry a `(Check, double, double)` tuple and repeat the rounding rule: it is small, but it holds the one place that says what "fell" means.
  - Delete `JudgeAsync`, and `Program` does the fall check, the re-run and the second comparison inline, where no test reaches it. It is the decision the ticket asked to test, so it stays.
- **Seams (from the ticket):** the decision over fixed runs with no model, through `JudgeAsync` and a `rerun` function the test controls. The runner's lambda has no test, as before.

## How it was built

1. **The pooled comparison**, red first: the rewritten `RunComparisonTests` failed to compile on the missing `PooledRate` and `Pooled`. Pooling, an unchanged case left out of the pool, an older run with every case changed, and a new case changed but not pooled.
2. **The confirm run**, red on the missing `JudgeAsync`: no fall keeps and makes no confirm run; a fall the confirm run doesn't repeat keeps, and the re-run gets the pooled cases only; a fall repeated drops; a confirm run that falls on another check only keeps.
3. **The verdict** gives the pooled rates per check, with the confirm run's when one was made, and why it keeps or drops; a change that touched only new cases has nothing to compare and keeps.
4. **The runner:** `Program` reads the previous run, writes this one, and then calls `JudgeAsync`, whose `rerun` runs the pooled cases with the same model and repeats and prints that a confirm run started.

No GPU run: the decision is tested on fixed runs, and the runner's wiring is the same `EvalRunner.RunAsync` call as a run.

**Test run:** `dotnet test SatisfactoryLedger.slnx` passed (Docker running); 13 tests in `RunComparisonTests`, where there were 6.

## .NET points

| Here | In Java / Spring (or TypeScript) |
|---|---|
| **An async callback as a seam:** `Func<IReadOnlyList<string>, Task<EvalRun>> rerun`; a test passes `_ => Task.FromResult(run)` and can record the calls in a list. Primer: *Testing → An async callback as a seam*. | `Function<List<String>, CompletableFuture<EvalRun>>` with `CompletableFuture.completedFuture(run)`; TypeScript `Promise.resolve(run)`. |
| **A switch on a tuple** picks the verdict's last line: `(Keep, Confirm) switch { (true, null) => …, (false, _) => … }`. Primer: *Patterns in exception filters and `switch`*. | Java 21 can't switch on a tuple; nested `if`s, or a record `(keep, confirm)` and record patterns. |
| **`with` on a record** adds the confirm run's rates: `comparison with { Confirm = … }`. | A Java record has no withers: the canonical constructor again. |

**Eval terms** (primer, *Testing*): pooled rate, confirm run.

## Choices to overrule

- **The committed run is the first run, as it is.** The confirm run is only judged and never written, not even to `trials/`. Keeping the better of the two would bias the baseline upward; merging both would make a run of 6 repeats on some cases and 3 on others.
- **"Fell too" means the same check.** The change drops only if a check that fell in the first run falls in the confirm run as well; a confirm run that falls on another check only keeps. Falling on any check would be the stricter reading.
- **The confirm run re-runs the pooled cases,** the changed cases the previous run has. A new changed case has nothing to compare with, so running it again would not change the verdict.
- **A trial (`--case`) gets a confirm run too,** of its one case, when it fell: the same rule, as a hint.

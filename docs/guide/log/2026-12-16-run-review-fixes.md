# 2026-12-16 · Review fixes for spec #319: World acts only on a pending run, and every fetch counts

The code review of spec #319 (tickets #320, #321, #322) found three behaviour gaps and some naming. The owner decided the behaviour; the rest are standards fixes.

## What was built

- **World acts only on a pending run** (`InternalArrangementEndpoints`). The problem fetch, the proposal PUT and the failure PUT all load the run through one query, `PendingAsync` (`Id == id && Status == Pending`). A run that has ended is answered `404`, as a deleted run is, so the analysis service treats it as done (`WorldClient.EnsureStoredOrGone`), and a problem fetch answered `404` makes the handler return silently. A late proposal no longer turns a failed run ready.
- **Every problem fetch counts as a compute.** `StoredArrangement.Requeued` (a `bool`) is replaced by **`Computes`** (an `int`), raised by each problem fetch that hands out a problem. A fetch of a run already computed twice fails it as *interrupted twice* and answers `404`, instead of solving it a third time, whichever side restarted: World (its startup re-queue publishes again) or the analysis service (RabbitMQ redelivers the unacknowledged message). The startup re-queue keeps to the same rule: a pending run computed twice fails there and then; any other pending run is asked for again. The rule lives once on the run: `StoredArrangement.ComputedTwice` and `FailAsInterruptedTwice(now)`; the reason now reads *"Interrupted twice: the run was computed twice and ended neither time."*
- **The migration** on the branch, unreleased, is changed rather than followed by a second one: `…_ArrangementRequeued` became `20261215234434_ArrangementComputes` (`computes integer not null default 0`), its designer file and the model snapshot edited to match.
- **Retrying after a stored result doesn't solve again** (finding C). When World stored the result or the failure but the answer didn't reach the analysis service, Wolverine retries the handler; the retry's problem fetch now finds the run ended, gets `404`, and returns without solving. When World answered an error to both the proposal and the failure, nothing was stored and the run is still pending, so the retry does solve again, but that counts as a compute, so it happens at most once more before the run fails as *interrupted twice*.
- **Names:**
  - `ArrangementTimes.Cap` → **`MakingAndStoringTime`** (setting `Arrangement:MakingAndStoringTime`); `BackstopAboveEveryRunsDeadline` → **`HandlerTimeout`**; the test knob `SetArrangementCap` → `SetMakingAndStoringTime`.
  - `ArrangementProposal.NothingPlaced` names `Status is NotFound or NoneExists`, used by both places in `ArrangementDocuments`.
  - `SolverTime.OutOfTimeWithAnAnswer(best, timeUp)` (Domain, new) names the loop guard shared by the placement loop in `ArrangementDocuments` and the routing attempts in `BeltRouter`.
- **`ArrangementRequestedHandler`:** the `ComputeAsync` callback that only passed `seconds` out is gone. The handler fetches the problem itself, sets the deadline from `problem.Seconds`, and calls `SolveAndStoreAsync`; the catch blocks read `problem` (null until fetched) in place of `seconds`.
- **Docs:** BR-O1 now says a run ends ready or failed with its reason in every way, that making and storing come on top within a fixed time, that a run a restart interrupts is computed again once and a third compute fails as *interrupted twice*, and that a late result is dropped. BR-O2's leftover "Each placement takes the run's solver time." now says the layouts share it. GLOSSARY *Arrangement Run* and ADR-0027's amendment of 2026-12-16 say the same.
- **Tests** (`ArrangementRequeueTests`, API level): every problem fetch counts and a third fails the run; a run computed again after a startup and pending at the next fails; a run already computed twice fails at startup; a run failed as interrupted twice stays failed when a late proposal arrives (`404`); a problem fetch of a run no longer pending is answered as gone.

## .NET points

- **Renaming an unreleased migration by hand.** An EF Core migration is three things: the `Up`/`Down` class, its `.Designer.cs` (the `[Migration("<id>")]` attribute and the model as it stood), and the shared `WorldDbContextModelSnapshot`. Renaming means all three agree on the id, the class name and the column. Flyway would only need the SQL file renamed; EF also compares the snapshot with the model at the next `migrations add`, so a snapshot left out of step shows up there as a phantom change.
- **A generic `T?` with no constraint** (`OutOfTimeWithAnAnswer<T>(T? best, CancellationToken)`) takes both a class (`BeltRouting?`) and a nullable struct (the tuple `(…)?` in `ArrangementDocuments`): for a struct `T` is already `Nullable<…>`, and `best is not null` works for both. Java's generics take only references, so the question doesn't arise there.

## Design

- **World owns the run's states**, so the rule "only a pending run takes a result" and the compute count sit in World, not in the analysis service. `StoredArrangement` gains two members; the internal endpoints' interface is unchanged (same routes and statuses, `404` for one more case).
- **Deletion test:** `SolverTime` removes a copy of the same condition in two modules (Domain and Simulation); `NothingPlaced` the same within one file. Deleting either brings the copy back.

## Technical choices to overrule

- **Ended run answered `404`** (as a deleted one), not `409` or `204`: the analysis service already treats `404` as done, so no client change was needed.
- **A compute is counted when the problem is handed out**, in the same save as the problem, not when the fetch is refused (`409` analysis not ready) or fails.
- **The startup re-queue doesn't count as a compute.** A pending run never fetched is asked for again at every start; only fetches count towards *interrupted twice*. A run computed twice still fails at startup rather than waiting for the analysis service to fetch it.
- **Replaced `Requeued` by a count and rewrote the unreleased migration** instead of adding a second one.
- **Names:** `MakingAndStoringTime`, `HandlerTimeout`, `NothingPlaced`, `SolverTime.OutOfTimeWithAnAnswer`, and the reason text *"Interrupted twice: the run was computed twice and ended neither time."*

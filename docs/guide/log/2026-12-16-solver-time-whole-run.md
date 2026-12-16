# 2026-12-16 · The solver time bounds the whole run

Ticket #321 of spec #319 (an arrangement run ends within its time). Before, each of the up to 3 placement tries got the whole solver time, and the belt routing after each had no limit: a problem with 24 factories and `Seconds: 2` on a cramped one-level floor took 23 s.

## What was built

- **`ArrangementDocuments.Solve(ArrangementProblemDocument document, CancellationToken cancellationToken = default)`** (`World.Simulation/ArrangementDocuments.cs`) takes one deadline from `document.Seconds`: a `CancellationTokenSource` linked to the caller's token, cancelled after the solver time. The tries share it, no try starts once it has passed, and the routing counts within it. When the caller's own token fires, it throws `OperationCanceledException`; when only the deadline passes, it returns the best found in time.
- **`ArrangementSolver.Solve(…, CancellationToken timeUp = default)`** stops CP-SAT through `CpSolver.StopSearch` when the token fires, and now tells **Infeasible** (`ArrangementStatus.NoneExists`) from **not found in time** (`ArrangementStatus.NotFound`, CP-SAT's `Unknown`).
- **`BeltRouter.Route` / `RouteLines(…, CancellationToken timeUp = default)`** (`World.Domain/Arrangement/BeltRouter.cs`): once the token fires, the jobs not yet laid are left unrouted and no new rip-up attempt starts; the best attempt so far is kept, as before.
- **`ArrangementProposalDocument.NotFoundReason`** (`World.Contracts`), an optional string in player words: *No layout was found within the solver time of N s…* or *No layout exists: the factories don't fit in the area with these gaps…*. `ArrangementQuality` is unchanged (still `NotFound` for both). #320 will turn a NotFound proposal into a failed run with this reason.
- The analysis service's handler passes its token on (`ArrangementRequestedHandler`, one word, forced by CA2016); the handler is otherwise #320's.
- **BR-O1** says a run ends within its solver time, ready or failed.
- Tests (`ArrangementDocumentsTests`): the whole solve of that 24-factory problem ends within 2 s + 1.5 s (2.6 s now, 23 s before) with every factory placed; a problem whose factories can't fit says no layout exists; a solve its caller stops throws at once. `ArrangementSolverTests`: no layout gives `NoneExists`.

## Design

- The Simulation module owns the run's time; the Domain's `BeltRouter` only learns "stop now", through a BCL type (the Domain still takes no libraries). The interfaces widen by an optional token each, and the proposal by one optional field.
- **The out-of-time reason has no test:** making CP-SAT reliably find nothing in time but prove nothing either needs a problem tuned to the machine. The Infeasible reason is tested.

## Technical choices to overrule

- **How the tries share the time:** each try's placement search gets **half of what's left**, so the routing after it has at least the other half; with no belt floor (nothing to route) the search gets all that's left. A try starts only while time is left. Consequence: the first search gets half the solver time instead of all of it, so a problem that needed nearly the whole time to find a first layout now says *none found in time*; the alternative was all of what's left for the search, which on a big problem leaves the routing no time at all.
- **Where routing checks the deadline:** between jobs (each belt or pipe; a single A\* search isn't interrupted) and between rip-up attempts. The first attempt is kept even when cut short, so a run out of time still shows the belts laid so far and lists the rest as unrouted.
- **The deadline is a `CancellationToken`**, linked to the caller's, rather than a `Stopwatch` or deadline passed around: one value carries both "time's up" and "the handler gave up", and CP-SAT's `StopSearch` hangs off it.
- **The reason is plain text on the proposal**, not an enum, so #320 can PUT it as the failure's reason as it stands.
- **The test's tolerance is 1.5 s** on a 2 s solver time: building the CP-SAT model and finishing the A\* search in progress come on top.

## .NET notes

- **A deadline as a linked `CancellationTokenSource` with `CancelAfter`**: Java has no cancellation token; the nearest is a deadline `Instant` checked by hand or Reactor's `timeout`. Loops poll `IsCancellationRequested` and return what they have rather than throwing.
- **`token.Register(solver.StopSearch)`** runs a callback when the token fires, like a listener on a `CompletableFuture` that interrupts a worker; the registration is disposed with `using`.
- **An optional `CancellationToken` parameter ripples through analyzers:** CA2016 makes the handler forward its token, xUnit1051 makes test methods pass `TestContext.Current.CancellationToken`. Warnings are errors in this repo, so every such caller changed.

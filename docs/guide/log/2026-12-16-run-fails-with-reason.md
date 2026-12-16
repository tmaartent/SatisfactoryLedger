# 2026-12-16 · A run that can't finish fails with its reason

Ticket #320 of spec #319 (an arrangement run ends within its time). Before, the analysis service's arrangement job reported a failure only when the solve threw. A timeout, a problem World couldn't make (an analysis not ready gives 409) and a NotFound proposal left the run pending, or made it ready with nothing placed.

## What was built

- **`ArrangementRequestedHandler.HandleAsync`** (`src/SatisfactoryLedger.AnalysisService/`) now ends every run in a known state:
  - **Deadline:** a `CancellationTokenSource` linked to Wolverine's token. It is set to the cap at the start, and once the problem is fetched to *solver time + cap*, counted from the start. When it fires, and Wolverine's own token hasn't, the run fails: *The run took longer than its solver time of N s plus M s for making the problem and storing the result.* (or *Making the problem took longer than M s.*).
  - **World answered with a status:** a fetch that answers with an error status fails the run. A 409 gives *The problem couldn't be made: the snapshot's analysis isn't ready.*; any other status gives *…World answered 500 InternalServerError.* A proposal PUT with an error status fails the run the same way.
  - **NotFound proposal:** the run fails with the proposal's `NotFoundReason` (#321), and no proposal is stored (spec story 5).
  - **The solve throws:** the run fails with the exception's message, as before.
  - **World can't be reached:** the exception goes on to Wolverine's retries, and the run stays pending (see below).
- **`ArrangementTimes`** (new, the same folder): an options class bound to the configuration section `Arrangement`, with `Cap` defaulting to 2 minutes. The handler reads it through `IOptionsMonitor<ArrangementTimes>`.
- **`AnalysisService.AddAnalysisService`:** the fixed `ArrangementTimeout` of 15 minutes is gone. Wolverine's `DefaultExecutionTimeout` is now `ArrangementTimes.BackstopAboveEveryRunsDeadline`: the longest solver time World allows (600 s), plus the cap, plus a minute. That way the handler's own deadline always fires first.
- **Tests** (`tests/SatisfactoryLedger.Api.IntegrationTests/World/WorldArrangementApiTests.cs`), through the API, with the analysis service in-process:
  - a run whose problem fetch answers 409 fails with the reason;
  - a run that overruns 1 s + a 3 s cap (its proposal PUT held for 30 s) fails with the reason;
  - a run deleted while its failure is on its way stays deleted;
  - the existing tests still cover "a run that ends with an arrangement is ready".
- **`LedgerApiFactory`** gained these knobs: `ProblemAnswer` (answer `/problem` with a status), `ProposalDelay` and `DelayedProposals` (hold the proposal PUT, and count how many were held), and `SetArrangementCap(TimeSpan)`. `SetArrangementCap` writes the analysis service's configuration and reloads it.

## Design

- The analysis service owns the job's time and how it ends. World's interface is unchanged: the failure PUT existed already, and 404 on it still means "deleted, done".
- The handler's interface widens by one injected `IOptionsMonitor<ArrangementTimes>`. `ArrangementTimes` passes the deletion test: without it, the cap would be a constant again, and the tests couldn't shorten it.
- **No API test for NotFound → failed:** no problem small enough for a test reliably finds nothing in time, and a run with no free plot is refused at the request (400). The branch is three lines in `ComputeAsync`.
- **Web:** a NotFound run now arrives as *Failed: {reason}*. The page's *No layout found* text (`run-settings.ts`, unit spec `run-settings.spec.ts`) is still reached by runs stored before this change. No e2e test relies on a NotFound run.

## Technical choices to overrule

- **The cap is 2 minutes**, in configuration (`Arrangement:Cap`, a `TimeSpan` such as `00:02:00`). The fetch gets the cap alone. Once the problem is fetched, the whole job gets *solver time + cap*, counted from the start, so the fetch and the store share the cap. The Wolverine backstop is computed from the cap at startup.
- **What counts as "World can't be reached":** an `HttpRequestException` without a status code (no connection) or a Polly `ExecutionRejectedException` (the circuit breaker open, or a 2-minute attempt timeout). These go to Wolverine's existing policy: retries with a cooldown, then every 5 minutes for an hour, then the dead-letter queue. After that the run stays pending until the next start re-queues it (#322). Any answer from World with a status code is not "can't be reached": the run fails.
- **How retries running out are reported:** the World client's standard resilience handler retries 5xx, 408 and 429 three times. When those retries run out, the last answer's status reaches the handler, and the run fails with *World answered {code}*. When Wolverine's hour of retries for an unreachable World runs out, nothing can be told to World. The run stays pending, and the startup re-queue picks it up. No dead-letter hook was added.
- **The failure PUT uses Wolverine's token, not the deadline's**, so a run that overran can still be told it failed. When that PUT itself can't reach World, it is retried like any other call.
- **A deadline that fires during the fetch** gives *Making the problem took longer than M s.*, because the solver time isn't known yet.

## .NET notes

- **Options with `IOptionsMonitor<T>`:** `services.Configure<ArrangementTimes>(configuration.GetSection("Arrangement"))` binds a section to a POCO, like Spring Boot's `@ConfigurationProperties`. `IOptions<T>` is read once. `IOptionsMonitor<T>.CurrentValue` follows reloads, like `@RefreshScope`. The test uses that: it writes the setting and calls `IConfigurationRoot.Reload()`.
- **`ConfigurationManager`'s indexer writes to every provider**, and `Reload()` reloads them all. The environment-variable and JSON providers then drop the written value, but an in-memory provider (`AddInMemoryCollection()`) keeps it. Writing `null` doesn't remove a key: it binds a `TimeSpan` as zero, which made every run time out at once until the test reset to the default value instead.
- **`TimeSpan` has no `Max`**, unlike `Math.Max` or Java's `Duration` comparison helpers. Compare by hand.

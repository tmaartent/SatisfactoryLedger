# 2026-12-16 · A restart re-queues a pending arrangement run, once

Ticket #322 of spec #319. A restart no longer strands an arrangement run: at startup World asks again for every run left pending, as it does for snapshot analyses (ADR-0017), and a run a second restart also finds pending fails as *interrupted twice*.

## What was built

- **`ArrangementRequeue`** (`src/Modules/World/SatisfactoryLedger.World/Arrangement/ArrangementRequeue.cs`), a `BackgroundService` next to `AnalysisRequeue`. Once the app has started it loads the pending runs. A run not yet re-queued is marked `Requeued` and gets a new `ArrangementRequested` through the outbox. A run already re-queued becomes **Failed** with the error *"Interrupted twice: the run was pending at two restarts in a row."* and `ComputedAt` set. The marks and the messages are committed together by `SaveChangesAndFlushMessagesAsync`.
- **`StoredArrangement.Requeued`**, a new `bool`, with the migration `…_ArrangementRequeued` (`requeued boolean not null default false`). Existing runs count as never re-queued, so the runs stuck as pending today are computed again once after this ships.
- Registered in `WorldModule.AddWorld` after `AnalysisRequeue`.
- **Tests:** `tests/SatisfactoryLedger.Api.IntegrationTests/World/ArrangementRequeueTests.cs`, at the level of the analysis re-queue test. They seed runs through the `WorldDbContext`, call the static decision `ArrangementRequeue.ToRequeueAsync`, save, and read each run back through `GET /api/v1/world/arrangements/{id}`:
  - a pending run is asked for again, and ready or failed runs are left alone;
  - a pending run already re-queued fails as *interrupted twice* and is not asked for;
  - a run pending at two startups in a row is asked for once, then fails.

## .NET points

- **The outbox outside a request.** `IDbContextOutbox<WorldDbContext>` is a scoped service, so the hosted service (a singleton) creates a scope and resolves it there. It then works on `outbox.DbContext`, as `ArrangementEndpoints.RequestAsync` does. In Spring terms: an `ApplicationReadyEvent` listener calling a `@Transactional` method that saves the entities and writes to Spring Modulith's event publication registry. See the primer, *The outbox outside a request*.
- **A new non-nullable `bool` column.** EF Core generates `AddColumn<bool>(…, defaultValue: false)`, which fills every existing row in the same `ALTER TABLE`. Flyway would need you to write the default yourself. See the primer.
- **Hosted services run in every test host.** `WebApplicationFactory.WithWebHostBuilder` starts a new host with all hosted services, against the same database. So the test drives the decision, not a restart: a restart would publish requests that the in-process analysis service then computes, racing the assertions.

## Design

- **Module:** World owns the run and its re-queue, in the `Arrangement` folder beside the endpoints that create and complete runs. No interface outside World changes: the API's run shape is the same, and the re-queue reuses `ArrangementRequested`.
- **Deletion test:** delete `ArrangementRequeue` and a restart strands pending runs again, which is the bug. It earns its place. `Requeued` holds the only state that tells a second restart from a first.
- **The second copy moved home:** waiting for `ApplicationStarted` was a private method of `AnalysisRequeue`; both re-queues now call the extension `lifetime.StartedAsync(stoppingToken)` in `src/Modules/World/SatisfactoryLedger.World/ApplicationLifetimeExtensions.cs`, in its own `refactor:` commit first.

## Technical choices to overrule

- **The re-queue is a separate hosted service**, not a second job in `AnalysisRequeue`, so a failure in one doesn't stop the other, and each lives with its concept.
- **The test seam is the static `ToRequeueAsync(db, now, ct)`**: it marks the tracked runs and returns the ids to ask for, and the caller saves them with the messages. The publishing itself is covered only by the existing restart test in `WorldAnalysisStorageTests`, which starts a host with this service and no pending runs.
- **`ComputedAt` is set** on a run failed as interrupted twice, as the failure endpoint does; `Duration` stays empty.
- **Order:** pending runs are asked for oldest first (`RequestedAt`).
- **A failure of the re-queue is logged, not thrown,** as in `AnalysisRequeue`: the runs stay pending and the next start tries again, without counting this start.

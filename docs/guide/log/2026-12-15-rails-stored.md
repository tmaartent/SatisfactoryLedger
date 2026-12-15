# 2026-12-15 · Rails: worked out in the analysis service and stored

#313 of spec #310. The rails result (#311) is now worked out **once per snapshot, in the analysis service**, and stored; the rails and rail-design-risks endpoints only read the stored row. On import and at startup the same `SnapshotImported` event that starts the flow analysis starts a **rails job** beside it. While the rails are pending the endpoints answer *202* with `{status: "pending"}`; when they failed, a problem with the reason (`World.RailsFailed`). The Trains and Rail design tabs say they're being worked out and ask again; the map shows the world at once and adds the rails when they're ready. Decision written down as **ADR-0037** (amends ADR-0018), BR-A26 and BR-A27 now say so. #314 adds the pipes to the same row, job and re-queue.

## What was built

- **World.Contracts:** `RailsDocument` and `RailsResult` got `ToJson`/`FromJson` (the document refuses a version it doesn't know, as the flow network does). `Analysis/WorkedOut<TResult>(Duration, Result)`: what a job puts back.
- **World, `StoredResults/`** (new, one folder for every kind):
  - `ResultKind` (`Rails`; #314 adds `Pipes`) and `ResultKinds` (`All`, and `CurrentVersion()` per kind: `RailsResult.CurrentVersion`).
  - `StoredResult`, table `snapshot_results`, key (snapshot, kind), cascade delete with the snapshot: status, version, when, how long, error, the result as `jsonb`. Migration `SnapshotResults`.
  - `StoreResultHandler`: stores a result or a failure, as `StoreAnalysisHandler` does.
  - `StoredResultQueries`: `StoredAsync` (the stored result, its failure, or pending; sends the event again when there's no row or one of an older version, as the analysis does), `IsCurrentAsync`, `WithoutCurrent(kind)`.
  - `InternalResultEndpoints`: `GET /internal/world/snapshots/{id}/rails-document` (204 when the rails are current), `PUT …/rails`, `PUT …/rails/failure`.
- **World, elsewhere:** `ImportSaveHandler` adds a pending row per kind in the outbox transaction; `AnalysisRequeue.ToAnalyseAsync` also picks snapshots with a kind missing, failed or outdated; `RailEndpoints` reads the stored row (202 / answer / problem, no snapshot document loaded, only an `Any` for the 404); the flow network's GET answers 204 when the analysis is current.
- **AnalysisService:** `SnapshotImportedHandler` runs the flow job and the rails job with `Task.WhenAll`, each through one `WorkOutAsync` (fetch, compute on the thread pool with a stopwatch, put back the result or the failure); `WorldClient` got the rails calls and one GET that treats 204 and 404 as "nothing to do".
- **Web:** the map's `rails` and `railDesignRisks` resources go through `whenAnalysed` (poll every 2 s while 202). The Trains tab says "The analysis service is working out the trains' routes and risks.", the Rail design tab "…the rail design risks."; a failure says "couldn't be worked out: <reason>". The failed page test found that the map threw on a failed rail-design-risks answer: the picked risk's `linkedSignal` read `railDesignRisks.value`, which throws in an error state; it reads `loaded(…)` now, like the rest of the page.
- **API contract:** `/rails` and `/rail-design-risks` gained 202 (`AnalysisPendingResponse`) and 500 (problem) in `api/openapi.json`, and their descriptions say stored, not "worked out on request".
- **Tests:** `WorldRailsApiTests` (API end to end, RabbitMQ and the service running): 202 then the answer after an import, equal to the answer worked out on request; stored apart with its version; 202 while pending; a failed row answers its reason while the analysis answers 200; a failure put back by the job is answered; the rails document is not served once current; unknown snapshot; the startup re-queue picks outdated and failed rails, and a restart works them out. `WorldInternalApiTests`: the flow network isn't served once the analysis is current. Page tests in `rails.spec.ts`: pending (world at once, both tabs say so, rails appear once ready; shot `rails-being-worked-out`) and failed (both tabs say why; shot `rails-failed`).
- **Docs:** ADR-0037, an amendment on ADR-0018, BR-A26, BR-A27, the glossary's *Analysis Status*, `docs/architecture/overview.md`, `src/Modules/World/README.md`; three primer rows.

## Design

The concept "a snapshot's result of one kind, worked out in the background" now lives in one module, World's `StoredResults/`, with a kind column so a second kind adds an enum member, a version line and its endpoints, and no new table, job shape or re-queue. Its interface to the endpoints is `StoredAsync(id, kind)` returning the content or the error; deleting it would put the pending/failed/republish logic back into each endpoint (two now, three with #314). The service's `WorkOutAsync` is the one job shape for all three kinds (flow included), so the handler is a list of three calls.

## .NET notes

- **A composite key in EF Core**, **`Task.WhenAll` with `Task.Run`** and **a generic record as a request body**: new primer rows (Backend).
- **The same type name in two namespaces bites again:** World has its own internal `Snapshots.RailsDocument` (the snapshot's part) next to `Contracts.Rails.RailsDocument`; files that need both use the `Wire` alias (CS0104 otherwise).

## Technical choices to overrule

- **Three jobs in one handler, run with `Task.WhenAll`,** rather than a queue per kind or Wolverine's separated handlers: the listener stays `ProcessInline` (ack after done, one snapshot at a time, ADR-0018 step 153), and the jobs of that snapshot run side by side on the thread pool. Each catches its own failure. A failed call to World retries the whole message (ADR-0018 step 99); the kinds already stored then do nothing.
- **A job learns its kind is current from World:** the document's GET answers *204 No Content* when that kind is ready and of the current version; checked when the job starts, so it's never out of date. **The flow network's GET does the same** for the analysis: without it, a snapshot sent again only for its rails (every snapshot at the first start after this change) would be simulated again.
- **The 202 reuses `AnalysisPendingResponse`** (and `AnalysisStatus` for the row's status): one schema in `openapi.json` for every pending answer, so the web's `whenAnalysed` and `recording.spec.ts` need nothing new. The recorded answers (`web/e2e/fixtures/api.json`) are 200s, which this change leaves byte for byte the same (the integration test compares the stored answer with the one worked out on request), so they weren't recorded again; the pending and failed states are page-test routes, not recordings.
- **Internal routes:** `rails-document` for the GET, `rails` and `rails/failure` for the PUTs, like `flow-network`/`analysis`/`analysis/failure`; #314 adds `pipe-layout-document`, `pipes`, `pipes/failure`.
- **The stored rails are the `RailsResult` JSON** (`SimulationJson`), not the HTTP answer; the endpoint maps it per request (cheap next to the old work).
- **The startup re-queue is one `UNION` query** of "analysis not current" and "kind not current" per kind, still one `SnapshotImported` per snapshot.
- **No status on the snapshot answer for the rails:** the integration tests and the pages poll the rails endpoints themselves.
- **The map shows nothing about pending or failed rails** apart from drawing them when they come; the tabs say it.

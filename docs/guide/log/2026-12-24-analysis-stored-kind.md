# The flow analysis is a stored result like the others

Ticket #454 of spec #449, card 4 of the architecture review of 2026-12-24 (card 2 of 2026-12-22). ADR-0037's amendment of 2026-12-24 decided it with the owner: the flow analysis's row moves into `snapshot_results` too.

## What was built

- **The flow analysis is a kind**, `ResultKind.Analysis`, whose version is `AnalysisDocument.CurrentVersion` (`StoredResults/ResultKind.cs`, `ResultKinds.cs`). The import, the startup requeue and the stored-result module's rules now cover it without a line of their own.
- **`world.snapshot_analyses` is gone.** The migration `20261224141032_AnalysisIsAStoredResult` copies its rows into `snapshot_results` as kind `Analysis` before it drops the table, so a ready analysis stays ready and a failed one stays failed. `Down` makes the table again and copies them back.
- **Gone with it:** `StoredAnalysis`, its configuration, `StoreAnalysisHandler`, `InternalAnalysisEndpoints`, `AnalysisEndpoints.StoredAsync`, `AnalysisRequeue`'s own query, and the contract `AnalysisResult`.
- **The internal routes keep their paths** (`flow-network`, `analysis`, `analysis/failure`) and live in `InternalResultEndpoints` beside the other kinds'. The PUT now takes `WorkedOut<AnalysisDocument>`, as every kind does, so the analysis service's `WorldClient.PutAnalysisAsync` goes through the same `PutWorkedOutAsync`. The body's property is `result` where it was `analysis`.
- **Reading an outdated analysis** marks it pending and sends `SnapshotImported` once through the outbox, as for any kind. It used to publish on the bus at every poll.
- **Every reader asks the stored-result module:** the analysis, the factory's analysis and the traces through `AnswerAsync` with `AnalysisEndpoints.OfTheFlow`; the vehicles through `StoredOfSnapshotAsync(Analysis)`; the factory preview through `CurrentContentAsync`; the arrangement through `ReadyContentAsync`; a snapshot's analysis status through `AtCurrentVersion(Analysis)`.

Nothing visible changes. The analysis endpoints answer as before: 200, 202 with `/analysis` as the location, 404, and the problem *The analysis of this snapshot failed* with `World.AnalysisFailed`.

## What adding a stored kind touches now

The review counted about ten files. Now, besides the kind's own document, result and its `Compute` (contracts and `World.Results`):

| File | What it gets |
|---|---|
| `StoredResults/ResultKind.cs` | the member |
| `StoredResults/ResultKinds.cs` | its version |
| `StoredResults/InternalResultEndpoints.cs` | its three internal routes: the document, the result, the failure |
| `AnalysisService/WorldClient.cs` | a GET and a PUT, each one line |
| `AnalysisService/SnapshotImportedHandler.cs` | one `WorkOutAsync` |
| its public endpoints, and `WorldModule.cs` to map them | a `StoredAnswer` per answer |

Six files of plumbing, and no migration: the kind is a string in the key. The import, the requeue, the storing, the pending mark and the 202 or problem need nothing.

## .NET points worth noticing

- **A migration that keeps rows** is hand-written SQL in a generated migration: `dotnet ef` only sees that an entity went and writes a bare `DropTable`. `migrationBuilder.Sql("INSERT … SELECT …")` before it is Flyway's way, inside EF's migration. The enum is stored by its member's name (`HasConversion<string>()`), so the SQL spells `'Analysis'`.
- **`where T : class` on `StoredAnswer<T>`** makes `Func<string, T?>` mean *an answer or null*. Without it, `T?` on an open generic is *T or its default*, which for a struct is a zeroed value. Java has no such split: every generic is a reference.
- **An `IQueryable` captured into another query's projection** (`analyses` in `SnapshotEndpoints`) is inlined by EF as a subquery, as a Criteria `Subquery` would be in JPA. The version rule stays in the stored-result module and the list is still one SQL statement.
- **`ExecuteSqlAsync($"…{content}::jsonb…")`** in the migration test turns each hole into a parameter, and the `::jsonb` cast is Postgres's, since a parameter arrives as text.

## Design

The stored-result module (`World/StoredResults/`) owns storing, reading and asking again for every kind. Its interface widened, for the owner:

- **`StoredAnswer<T>.From` may find nothing** (`T?`), which answers 404. A factory that can't be traced in this snapshot answers 404 only once its analysis is ready, as before; the factory's analysis is the only caller that returns null.
- **`CurrentContentAsync`** reads a current result without asking for it again (the factory preview, which never asked).
- **`ReadyContentAsync`** reads a ready result of any version (the arrangement, which never checked the version).
- **`AtCurrentVersion`** gives the results of a kind at its version, for a snapshot's status inside the list's query.

**The deletion test:** deleting the stored-result module now brings back the storing, reading and requeue for four kinds, not three; deleting `OfTheFlow` brings back the title, code and path of the analysis's problem in three endpoints.

## Shortcuts

- **The arrangement reads a ready analysis of any version**, as before (`ReadyContentAsync`, in `ArrangementEndpoints` and `InternalArrangementEndpoints`). The deep version reads only a current one, and asks for it again when it's outdated, by the same rules as every reader. It changes behaviour (an outdated analysis would answer 409 until it's worked out again), so it's not part of this refactor: the owner decides.
- **A snapshot's analysis status shows *pending* for a failed row of version 0**, as before (`SnapshotEndpoints`). The answers treat that row as failed.

## Tests

- `WorldAnalysisStorageTests`: the copies with an analysis are made with `CopyWithResultsAsync` and a `StoredResult` of kind `Analysis`; the private `CopyWithAnalysisAsync` builds that row. New: *Two reads of an outdated analysis ask for it once*, which counts the analysis service's GETs of the flow network (`LedgerApiFactory.TimesAsked`).
- New `WorldMigrationTests`: *The analyses stored in their own table become stored results, ready or failed as they were*, on a database taken back to `ArrangementComputes`.
- `WorldInternalApiTests`, `WorldVehiclesApiTests`, `StoredCopies`: the analysis row is a `StoredResult`; the PUT sends `WorkedOut<AnalysisDocument>`.
- No test moved to another file.

## Technical choices to overrule

- **The kind is named `Analysis`**, as its routes and answers are; it's the string in `snapshot_results.kind`.
- **The internal routes keep their paths** rather than becoming `analysis-document` and so on. The PUT's body follows the kinds' (`result` for `analysis`), and `AnalysisResult` is gone.
- **The factory's analysis loads the world's factories before it knows the analysis is ready**, and the traces load the transport tiers before; both used to wait for a ready analysis. One query more on a 202.
- **The vehicles read the flow and their own result as two stored reads**, so an outdated flow and outdated vehicles can each send the event, once each.
- **`ArrangementEndpoints` loads the analysis's content to see that it's ready**, a jsonb read where an `Any` was. It runs once per arrangement asked for.

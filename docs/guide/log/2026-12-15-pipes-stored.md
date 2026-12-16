# 2026-12-15 · Pipes: worked out in the analysis service and stored

#314 of spec #310, the last ticket. The pipe result (#312: the pipe design risks of BR-A24 and BR-A25, and the head lift per pipe of BR-A22) is now worked out **once per snapshot, in the analysis service**, and stored, as #313 did for the rails. A **pipes job** runs beside the flow and rails jobs on the same `SnapshotImported` event. The design-risks endpoint reads only the stored row: *202* `{status: "pending"}` while pending, today's answer when ready, a problem with the reason (`World.PipesFailed`) when failed. The map takes the head lifts from the stored pipe result and answers without them until it's ready; the rest of the map is still worked out on request.

## What was built

- **World.Contracts:** `PipeLayoutDocument` and `PipeResult` got `ToJson`/`FromJson` (the document refuses a version it doesn't know).
- **World, `StoredResults/`:** `ResultKind.Pipes`, with `PipeResult.CurrentVersion` as its version. No migration: the kind is stored as a string. The import's pending rows and the startup re-queue already go over every kind, so they needed nothing. `InternalResultEndpoints` serves `GET …/pipe-layout-document` (204 when the pipes are current) and takes `PUT …/pipes` and `PUT …/pipes/failure`; one GET, one PUT and one failure handler now serve both kinds. `StoredResultQueries.StoredOfSnapshotAsync` (moved out of `RailEndpoints`) adds the "no such snapshot" answer, which the rails, design-risks and map endpoints share.
- **World, endpoints:** `DesignRiskEndpoints` reads the stored row (202 / answer / problem) and no longer loads the snapshot document. `WorldMapEndpoints` reads the stored pipe row, then the snapshot; `WorldMap.For(snapshot, pipes)` takes the head lifts from the pipe result, none when it's null.
- **AnalysisService:** a third `WorkOutAsync` in `SnapshotImportedHandler`; `WorldClient` got the pipe calls, and its PUTs share two private helpers.
- **Web:**
  - `world/design-risks/stored-design-risks.ts`: the design-risks resource, polling through `whenAnalysed`. When it saw a 202 and then gets the answer, it `reload()`s the map, which then comes with its head lifts. Used by the map page and the area page, which the factory page embeds.
  - Both Pipe design tabs say "The analysis service is working out the pipe design risks." while pending, and "The design risks couldn't be worked out: <reason>" on a failure.
  - A factory's design risks tile (`FindingsSummary`, input now `number | 'pending' | 'failed'`) shows "… design risks being worked out" or "? design risks couldn't be worked out", and isn't clickable.
- **API contract:** `/design-risks` gained 202 (`AnalysisPendingResponse`) and 500 (problem). The descriptions of `/design-risks` and `/map` say the results are stored. The recorded answers are 200s that don't change, so they weren't recorded again.
- **Tests:**
  - `WorldPipesApiTests` (API end to end, with RabbitMQ and the service running):
    - after an import, 202 and then the answer, equal to the one worked out on request;
    - the result is stored apart, with its version;
    - 202 while pending;
    - the map has no head lifts while the pipes are pending, and has them once they're stored;
    - a failed row answers its reason, while the rails and the analysis answer 200;
    - a failure the job puts back is answered;
    - the pipe layout document isn't served once the pipes are current;
    - an unknown snapshot has no pipe layout document;
    - the startup re-queue picks outdated and failed pipes, and a restart works them out.
  - The tests that read design risks or head lifts right after an import now wait for the 200 (`GetWorkedOutAsync`): `WorldDesignRiskApiTests`, `OwnerWorldCounts`, `CatalogMigrationTests`. The re-queue tests of the analysis and the rails wait for every kind (`WaitUntilEverythingIsWorkedOutAsync`), since a snapshot with pending pipes is now re-queued too.
  - `StoredCopies.CopyWithResultsAsync` replaces the rails tests' own copy helper, and also copies the original's other kinds.
  - The World tests that read head lifts off the map (`WorldMapTests`, `SnapshotDocumentTests`) pass the pipe result in.
  - Page tests:
    - `pipe-design.spec.ts`, pending: the map shows at once with no head lift and no orange, the tab says the risks are being worked out, and once the pipes are ready the tab lists them and the short pipe turns orange. Shot `pipe-design-being-worked-out`.
    - `pipe-design.spec.ts`, failed: the tab gives the reason, and the map still shows. Shot `pipe-design-failed`.
    - `pipe-design-3d.spec.ts`: the factory's tile and tab while pending, then the existing count journey. Shot `design-risks-being-worked-out`.
    - `pipe-design-3d.spec.ts`: the tile and tab on a failure. Shot `design-risks-failed`.
- **Docs:** BR-A24 and BR-A25 say the results are worked out once and stored. Also updated: ADR-0037's consequences (pipes, the map, the tile), the glossary's *Analysis Status*, `docs/architecture/overview.md`, `src/Modules/World/README.md`, and two primer rows (Frontend).

## Design

No new concept: pipes are a second kind of #313's `StoredResults` module. Its interface widened by one query, `StoredOfSnapshotAsync`. Three endpoints need "the snapshot is gone, or here is its stored result", and deleting the query would put the `Any` check back into each of them. On the web, `storedDesignRisks` is one function for both pages that show head lifts. The deletion test: without it, each page would carry its own "seen pending, then reload the map" logic.

## .NET notes

- **A switch on a named tuple:** `await db.StoredOfSnapshotAsync(…) switch { { Found: false } => …, { Content: { } content } => …, { Error: { } error } => …, _ => … }` matches the tuple's named elements as properties. Java 21 can switch on a record's components (`case Stored(var found, var content, var error) when !found`), but not on an unnamed tuple, which Java doesn't have.
- **Two primer rows (Frontend):** `reload()` keeps the value while new `params` drop it; and a function that makes a resource and an effect, called from a field initializer, runs in the component's injection context.

## Technical choices to overrule

- **The map asks for itself again when the pipes become ready.** The map's answer carries no status (the spec allowed contract changes only on the three result endpoints). So the page reloads the map once the design-risks answer turns from 202 to 200. That costs one more map request on a snapshot whose pipes were pending, and none otherwise. If the map is answered while the pipes are pending and the design risks are answered just after they're stored, no 202 is seen and the head lifts stay away until the page is opened again. Both requests start together and the map endpoint reads the pipe row first, so the window is milliseconds.
- **The map reads the stored pipe row before loading the snapshot**, and with `StoredOfSnapshotAsync`, so an unknown snapshot sends no event. Like the design risks, a missing or outdated row sends the event again.
- **The tile's pending and failed looks:** "…" and "?" in place of the figure, with the words in the label, not clickable. The tile shows only once the world and the factories have loaded, as before, so an ordinary first load briefly says "being worked out" until the design risks arrive.
- **The area page reloads its world too.** Its 3D view draws head lifts, so it uses the same `storedDesignRisks`. The ticket names only the map.
- **The test helper `CopyWithResultsAsync` copies the original's rows of the other kinds**, so a copy made to test one kind isn't pending in the others.
- **No new recorded answers:** the pending and failed states are page-test routes, as in #313.

## Review fixes

The code review of spec #310 found three bugs and some duplication.

- **The head lifts could stay off the map.** Angular's `reload()` does nothing while the resource is still loading. If the pipes were stored while the map was loading (seconds on a big world) and the design risks got their 200 first, the map came without head lifts and never got them. `storedDesignRisks` now waits until the map has loaded, then reloads it once. This also covers the area page. The window is wider than the milliseconds the choice above assumed. Page test: "adds the head lifts to a map that was still loading when the pipes became ready".
- **A document World couldn't give left its kind pending forever.** Only the compute was inside the job's `try`. Now a fetch that fails for a reason that won't pass (World answers 500, or the service can't read the document) is stored as that kind's failure: "Its document couldn't be fetched from World: …". A connection failure, a timeout, 408, 429, 502, 503 and 504 still throw, so the message is retried. This covers the flow job too, since all three jobs share `WorkOutAsync`. API test: a snapshot whose document World can't read answers `World.PipesFailed` with that reason, and its rails still answer 200. A rejection by `FromJson` isn't provoked there, because World only serves the current version. It takes the same path.
- **An answer with no row sent `SnapshotImported` on every poll.** That was three resources, every 2 s. `StoredOfSnapshotAsync` now marks the row pending (adding it, or setting an outdated one to pending) in the same outbox transaction as the message, so the next poll finds it pending. Two requests that add the row at the same moment: the second one's insert fails on the key and rolls back with its message, and the request answers pending. The endpoints take `IDbContextOutbox<WorldDbContext>` for this. API test: asking for the design risks of a snapshot without a pipe row adds the row.
- **Refactors, under the existing tests:**
  - `StoredOfSnapshot` replaces the `(Found, Content, Error)` tuple.
  - `StoredResult.CurrentOf(kind)` is the one query expression that `IsCurrentAsync` and `WithoutCurrent` share.
  - `PipeResults` maps its enums with `SameKind.As`. That method now accepts a combination of flags (`KnownPipeFacts`), which `Enum.IsDefined` would have refused.
  - `CentimetresPerMetre` is defined once, on `PointInMetres`.
  - `DocumentToLayout.Direction` is renamed `UnitVector`.
  - `PipeResults.NumberOf` is now internal.
  - `WorldClient.PutFailureAsync(id, kind, error)` replaces the three methods that only built a path.

### Choices to overrule

- **The analysis keeps sending its event on every poll.** The stored results now send it once, but `AnalysisEndpoints.StoredAsync` doesn't, as before. The fix belongs to the flow analysis's own rows and is out of this spec.
- **`StoredResult.IsCurrent` stays as an in-memory property** next to the `CurrentOf` expression. Compiling the expression on each read would cost more than the one repeated line.
- **`SameKind` stays public**, because World's rail answers call `As` from another assembly.
- **The two rail `NotChecked`, the two `RiskOf` and the per-family kind rows stay.** Each pair maps different domain and contract types. A shared generic would need three type parameters and a delegate, and it would read worse than two one-liners.
- **The kind's name is its route segment** (`analysis`, `rails`, `pipes`), so `PutFailureAsync` builds the path from the kind the job already logs.

## The owner's world

On a copy of "Desert Start Cleaned" (`Desert Start Cleaned_autosave_0.sav`, 2026-12-15), imported into the test database: the counts per kind (`owner-counts.sh`) on `origin/main` and on the integration branch after #314 are the same, line for line (`diff` finds no difference).

| Kind | Before (`main`) | After (this branch) |
|---|---|---|
| `pumpWithoutPower` | 4 (unconnected 0) | 4 (unconnected 0) |
| `pumpBuiltBackwards` | 0 (unconnected 0) | 0 (unconnected 0) |
| `valveBuiltBackwards` | 0 (unconnected 0) | 0 (unconnected 0) |
| `buffersInARow` | 24 (unconnected 22) | 24 (unconnected 22) |
| `splitWithAnUnlimitedBranch` | 8 (unconnected 8) | 8 (unconnected 8) |
| `nearTheLimit` | 3 (unconnected 0) | 3 (unconnected 0) |
| `shortOfHeadLift` | 1 (unconnected 0) | 1 (unconnected 0) |
| `bufferTooHighToFill` | 0 (unconnected 0) | 0 (unconnected 0) |
| `fullLineWithNoLoopBack` | 18 (unconnected 0) | 18 (unconnected 0) |
| `feedPipeBelowTheInput` | 12 (unconnected 12) | 12 (unconnected 12) |
| `bufferOnAGasLine` | 7 (unconnected 4) | 7 (unconnected 4) |
| `secondaryOutputNotAtTheBottom` | 0 (unconnected 0) | 0 (unconnected 0) |
| `secondaryOutputFedBack` | 0 (unconnected 0) | 0 (unconnected 0) |
| `machinesPastAHeapServedLast` | 37 (unconnected 0) | 37 (unconnected 0) |
| `pumpThatLiftsNothing` | 99 (unconnected 0) | 99 (unconnected 0) |
| `pumpOnAGasLine` | 3 (unconnected 0) | 3 (unconnected 0) |

## Evidence on the test worlds

- **The Rail Test World is a third recorded world** (`RailTestWorld.sav`, session "Train Test World"): `e2e/record.mjs` takes its snapshot id as a third argument and visits its map, which asks for its snapshot, map, analysis, design risks, rails and rail design risks; `e2e/api.ts` exports `rails` and `pages.rails` opens its map. It has 347 tracks, 33 trains and 66 rail design risks, so the rail journeys show real rails and real risks rather than Development's four tracks.
- **Recorded anew from this branch's API** in the worktree's own database: the catalog (`en-US.json`, game version 1.1), the node table and the three saves imported, each snapshot's analysis, rails, rail design risks and design risks answering 200 before recording. The Rail Test World was imported first, so it's the oldest and the start page still opens Pipe Test World. Development's and the pipe test world's answers are the same as before but for their ids and dates; the snapshot list gains the third world, and the snapshot picker test names it.
- **The rail journeys while the rails are pending or failed** run on the Rail Test World: pending shows the world at once without rails and says so in the Trains and Rail design tabs, then lists its risks per kind and draws its tracks; the ready view's shot (`rails-worked-out`) picks its ring of blocks, so the map is on the rails rather than on the whole world, where the rails sit in a corner (a world with rails but no machines isn't fitted to its rails: worth a ticket). The other rail tests stay on Development and the pipe test world.
- **The pipe journeys go on to ready**: `pipe-design-worked-out` shows the head lift in the tooltip and the tab listing its risks. `pipe-design-failed` answers the map without head lifts, as the map endpoint does while the pipes aren't ready, opens the map unfocused and waits for the map to stop moving (`mapStoppedMoving`) so the shot isn't Leaflet's blurred mid-zoom picture.
- **Failure reasons are a job's exception message**, `Response status code does not indicate success: 500 (Internal Server Error).`, the kind the service stores, not a made-up finding.

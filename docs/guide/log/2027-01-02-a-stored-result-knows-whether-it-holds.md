# A stored result knows whether it still holds

**Kind:** fix

Card 3 of the architecture review of 2026-12-31.

## What was built

"Is this stored result still good?" was written out in six places, and one of them gave another answer: an arrangement took a ready analysis of an older version, until the new one was ready or somebody opened a page that asked for it. Now there is one question, and every reader asks it.

What the player notices, all three decided by the owner:

- **An arrangement waits for the new analysis.** Asking for one while the analysis is missing or outdated is still refused with "try again once it's ready", but now also asks for that analysis.
- **When the analysis failed,** the request says why, instead of "try again".
- **A run still pending after an update,** whose analysis is now outdated, fails with "the snapshot's analysis isn't ready", unless the new analysis happens to be ready first.

Files, in `src/Modules/World/SatisfactoryLedger.World/`:

- `StoredResults/StoredResultQueries.cs`: `ThatHold` is the question; `ReadyContentAsync` and `AtCurrentVersion` are gone.
- `StoredResults/StoredResult.cs`: `IsCurrent` and `CurrentOf` are gone.
- `Arrangement/ArrangementEndpoints.cs`, `InternalArrangementEndpoints.cs`: use the same question as the others.
- `docs/domain/business-rules.md`, BR-O1: when a request is refused for its analysis.
- `Snapshots/SnapshotEndpoints.cs`: the status in the list of snapshots, same question, same answer as before.

Tests: three new ones, seen failing first (`WorldArrangementApiTests`, `ArrangementRequeueTests`). Three copies of the same waiting loop in the tests are now one, in `StoredCopies.cs`.

## Points worth noticing

In the primer: **a query inside a query.** An `IQueryable` is a query that hasn't run yet, so one rule can be part of every other query, where JPA would combine `Specification`s. The rule and the row come back from one SQL statement; with two, a job that finished in between would be asked for again.

## Design

The stored results own *whether a result holds*. Callers see what is ready, failed or pending, and no longer versions. By the deletion test the rule would return to the six places. The interface lost `ReadyContentAsync`, `IsCurrent` and `CurrentOf`; `ThatHold` takes the place of `AtCurrentVersion`.

## Shortcuts

- **Power's own reason to be outdated isn't there yet.** The deep version: `ThatHold` also compares the factories a result was worked out from, and a kind says whether startup asks for it. Not now, because nothing uses it before #580.
- **The list of snapshots still reads a status out of `ThatHold` itself,** in two projections. The deep version is one query that gives the status per snapshot. Not now: it is one expression, used in one file.

## Technical choices to overrule

- **A refused request stays *409*,** also when the analysis failed, with the code `World.AnalysisFailed`. The other answers give *500* there, but here the request can't be met, and nothing in this call went wrong.
- **A failure stored without a version** is worked out again instead of shown. Only failures from before versions were kept have none, and every start already asked for those again.
- **The preview of a factory** still doesn't ask for a missing analysis: it also works without one.

# The game's train errors on the Trains tab

The first train risks (BR-A27, ticket #288 of spec #273), and the path the later kinds (#289 to #292) follow: one function of the **rail layout**, a kinds table with four orders, the risks and a risk count on each train of the rails endpoint, and the risk list on the Trains tab.

## What was built

- **`TrainRisks.Find(RailLayout)`** (World.Domain, `Rails/`) returns a `TrainRiskReport`: the risks in order, and per kind why it wasn't checked (none, for a layout). It predicts each route once (`RoutedTrain`: a train with `layout.RouteOf(train)`), for every train with two stops or more, and hands that list to each finder. A later kind is a finder concatenated in `Find`, a value in `TrainRiskKind` and a row in `TrainRiskKinds.Of`.
- **`TrainRiskReport.WithoutTrains`** gives every kind not checked: "The snapshot was read before trains were read: import the save again to check this." `WithoutRails` reuses the rail design risks' "doesn't hold the rails" reason. `report.Of(train)` gives the risks naming that train, so a risk of several trains shows on each.
- **Each `TrainRisk`** has its kind, its trains (ids), the leg (`From`, `To` stations, none for a risk of the whole train), where it sits (`TrainRiskSite`: the train or a train station, and the id), the tracks, its numbers (`DesignRiskNumber`, shared) and its place in metres.
- **The kinds table** `TrainRiskKinds.Of(kind)`: title, summary (quoting the game's wording first), source and **order** (`TrainRiskOrder`: train errors, can lock, works badly, minor). `InOrder` sorts by order, then enum order.
- **Three kinds**, all train errors (`TrainErrors`):
  - *No path* / *station unreachable*: a leg the route prediction found no way for (`LegProblem.NoWay`). That covers a stop on another rail network and a one-headed train sent to a dead-end station, since the prediction never turns a one-headed train round: the leg out of the dead end has no way.
  - *Station unreachable with signals*: a leg with a way when signals are ignored (a predicted leg, or one with two equal routes) but none when no signal is passed from behind. It reuses the flood of `StationRisks` (`EndsReachedFrom`, now `internal`) with `Signalling.PassedFromBehind`; a two-headed train may also leave from behind, as the route prediction lets it.
  - *Invalid locomotive placement*: neither end of the train is a locomotive facing away from the rest of it (the first vehicle facing forwards, or the last facing backwards). Such a train gets only this risk: its legs aren't checked.
- **A train with no timetable or one stop** gets no risk, even with no locomotive, and still says it has no route.
- **`GET …/rails`** (`SnapshotRails.For`): each `TrainResponse` gains `risks` and `riskCount`, and `RailsResponse` gains `trainRiskKinds` (kind, title, summary, source, link, order, checked, why not). Rails stored without trains (`Trains` null) answer every kind not checked; no rails, every kind not checked for the rails' reason. Computed on request, never stored.
- **The Trains tab** (`trains-tab.*`): a risk count beside each train in the list (red when above 0; left out when the kinds weren't checked); the chosen train's risks under **Risks**, in kind order, each with its title, leg and "Train station at x, y", the summary as its tooltip; "No train risks found." or "Train risks not checked: …". The window of blocks opens on the **first risk along the route** (the first route track any risk lists), "centred on block 6, the first risk: Station unreachable with signals"; a click on the map still moves it, and at the start when there is none.
- **Recorded answers**: the two rails answers in `web/e2e/fixtures/api.json` were written anew from the same documents, not by importing the saves again (below).

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/TrainRisk*.cs`, `TrainErrors.cs`, `RoutedTrain.cs`, `StationRisks.cs`; `src/Modules/World/SatisfactoryLedger.World/Rails/SnapshotRails.cs`, `TrainResponse.cs`, `RailsResponse.cs`, `TrainRiskResponse.cs`, `TrainRiskKindResponse.cs`, `RailEndpoints.cs`; `api/openapi.json`; `web/src/app/world/rails/trains-tab.*`, `map/map-page.html`; `web/e2e/rails.spec.ts`, `web/e2e/fixtures/api.json`. Tests: `World.Domain.Tests/Rails/TrainErrorTests.cs`, `TrainRisksTests.cs`, `TrainRiskKindsTests.cs`, `World.Tests/RailsTests.cs`, `trains-tab.spec.ts`. `BR-A27 #273` left `untested-rules.txt`, now empty.

## .NET points worth noticing

- **A list pattern at either end** (`TrainErrors.CanDriveItself`): `Vehicles is [{ Kind: Locomotive, FacesBackwards: false }, ..] or [.., { Kind: Locomotive, FacesBackwards: true }]` reads the first and last vehicle in one expression (primer, .NET basics). Java 21's record patterns can't index a list.
- **Deconstructing a record in `foreach`**: `foreach ((Train train, Route route) in trains)` takes a positional record apart, as a tuple is; the compiler writes the `Deconstruct` method for a positional record. Java 21 can do the same only in a `switch` or `instanceof` record pattern.
- **`OrderBy` is stable**: risks come out of the finders train by train and leg by leg; sorting by kind keeps that order within a kind, as Java's `Stream.sorted` does for an ordered stream.

## Design

- **Owner:** World.Domain's rail layout. `TrainRisks` sits beside `RailDesignRisks` and mirrors it: `Find(RailLayout) → TrainRiskReport` and the kinds table. Its interface is what the spec agreed; the later kinds add finders and rows behind it.
- **`RoutedTrain`** (internal) exists so the routes are predicted once per request and shared by every finder; the deletion test: without it, each of the five later finders would call `RouteOf` again.
- **`StationRisks.EndsReachedFrom` became `internal`** rather than a second flood written for trains: "reachable without passing a signal from behind" is one concept.
- **A separate `TrainRiskSite`** instead of widening `RailRiskSite`: adding `Train` there would change the rail design risks' contract for a site they never use.

## Recorded answers

As on the Rail design tab (step log `2026-12-10-rail-design-tab`): a throwaway xUnit test (deleted, not committed) serialised `SnapshotRails.For` on `TestWorldSnapshot.Document` and `PipeTestWorld.Document` with the API's JSON options, and the two rails answers were replaced under the recorded snapshot ids and formatted by Prettier. The diff adds only `trainRiskKinds` (both worlds have no trains, so no train gained risks). The AppHost was started to look, and the dev database holds neither test world: recording anew would have imported both saves into it under new ids.

## Technical choices to overrule

- **"Facing forward at either end"** read with the wiki (Electric Locomotive: Automation): the end vehicle is a locomotive whose front faces away from the train, so `F <L` drives and `F L>` doesn't. **Flagged for the owner:** #270's T6 describes its wrong build as "the only locomotive faces backwards at the rear"; if that is `F <L` in the save, the rule should be the other reading. #293 checks it on the fixture.
- **A train with an invalid locomotive placement gets only that risk**: it can't drive, so no path or signals are reported for it.
- **No path is the leg the prediction found no way for**, signals ignored; a stop whose train station is gone stays an unpredictable leg, not a risk.
- **Station unreachable with signals** is also checked on a leg with two equal routes (reachability doesn't need the route), but not on a leg with no way (that is *no path*).
- **Where a risk sits**: at the stop it can't reach (the station, its entry in metres, its tracks with the platforms); the whole train, with no place, for the placement error.
- **Kind titles and sources**: "No path" (summary quoting "No path" / "Station unreachable"), "Station unreachable with signals", "Invalid locomotive placement"; source "The game's train error (Satisfactory Wiki, Electric Locomotive: Automation)". The wiki doesn't list the game's train error texts; the titles come from BR-A27.
- **The first risk along the route** is the first route track any of the train's risks lists; a risk on no route track (the placement error, a stop it never gets to) doesn't move the window. The window's line names it: "the first risk: <title>".
- **The risk count** shows 0 in grey, more in red, and is left out when the kinds weren't checked.
- **`trainRiskKinds` on the rails answer**, not a new endpoint: the ticket keeps the risks on the trains endpoint, and the tab needs the titles and the not-checked reason beside them.
- **The recording edited by hand** (above), not recorded anew.

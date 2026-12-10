# Station risks

Two train station risks worked out from the rail layout (BR-A26, ticket #284 of spec #272): *station reached only backwards* (stops trains) and *dead-end station* (can lock or collide), the second naming the one-headed trains that stop there. On the way, the model's docking direction was turned round: in both test saves every station's x axis points along its platform row, so a train docks travelling against it.

## What was built

- **Two kinds** (`RailDesignRiskKind`, rows in `RailDesignRiskKinds`), at a new site `RailRiskSite.Station`, placed at the station track's end a docking train enters, highlighting the station's track and its platforms' tracks:
  - *Station reached only backwards*: walking back from that end, no track of the rest of its rail network leads into it without passing a one-way signal from behind. Source: Satisfactory Wiki, Train Station: Docking.
  - *Dead-end station*: walking on from the station after docking, the train enters no other train station of its network in that station's docking direction. It carries `Trains`: the names of the trains whose timetable stops there and that are one-headed (a locomotive facing forward and none facing back); with no trains read, none. Source: Satisfactory Wiki, Trains: Turning around.
- **The risk and the answer gain `Trains`**: on `RailDesignRisk` an `init` property defaulting to `[]`, outside the positional parameters, so every other risk is built as before and only the dead-end station sets it (`AtStation(...) with { Trains = ... }`); on `RailDesignRiskResponse` a last positional field `Trains` (`string[]`, empty for every other kind), so `api/openapi.json` gains one required array and one enum value per new kind and site.
- **Docking direction turned round** (`RailLayout.EntryOf`): a train now enters the station's track at the end its facing points to, travelling against the station's x axis. `EntryOf` became `internal` for `StationRisks`. Glossary: new term **Docking direction**.
- **Web**: a colour per kind, `Train station` as the site's title, and a `trains: Coal Express, Iron Run` line under a risk that names trains (`rail-design-tab.html`, `.trains`).

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/StationRisks.cs` (new), `RailDesignRisk.cs`, `RailDesignRiskKind.cs`, `RailDesignRiskKinds.cs`, `RailRiskSite.cs`, `RailDesignRisks.cs` (one `.Concat`), `RailLayout.cs` (`EntryOf`); `src/Modules/World/SatisfactoryLedger.World/Rails/RailDesignRiskResponse.cs`, `SnapshotRailDesignRisks.cs`; `api/openapi.json`; `web/src/app/world/rails/rail-design-tab.{ts,html,scss}`; `GLOSSARY.md`. Tests: `World.Domain.Tests/Rails/StationRiskTests.cs` (A12 and A13 of #270 wrong and right; a signal facing out and its two-way twin; the trains named; a lone station), `RailDesignRiskKindsTests.cs`, `RailLayoutBuilder.cs` (stations' x axes point west, so trains still dock travelling east); `World.Tests/RailDesignRisksTests.cs` (the trains through the answer; no station of either test world reached only backwards), `RailsTests.cs` (the same turn of its built stations); `web/.../rail-design-tab.spec.ts`, `map-page.spec.ts`; `web/e2e/rail-design.spec.ts`, `web/e2e/fixtures/api.json`.

## How

- **One walk, two ways** (`StationRisks.Walk`): a breadth-first search over "entered a track through this end" states. Forward, from an entered end the train runs to the other end and on into each end joined to it; backward, the ends a train could have left through to enter here. Both skip a step that passes a one-way signal from behind: leaving through an end the signal observes and entering one it guards. A signal with the save's two-way flag (`mIsBiDirectional`) is passed either way. The pairs are worked out once per layout as a `HashSet<(TrackEnd, TrackEnd)>`.
- *Reached only backwards* asks whether the backward walk from the station's entry reaches a state on another track; *dead-end* whether the forward walk from the same state enters another station's entry. Platforms are tracks like any other, so a station reached through its platforms counts as reached.
- The entry end is `RailLayout.EntryOf`, the one route prediction (#278) uses, so the two agree on which way a station is docked.

## Docking direction

With `EntryOf` as #278 left it (a train docks travelling along the station's x axis), all four stations in the test saves (Skövde in the test world; Skövde, Tilburg and Timmersdala in the pipe world) came out *reached only backwards*: each one's x axis points into its platform row, so the model's train entered from the open end. The new test `The_test_worlds_train_stations_are_reached_through_their_platforms` pinned it, and `EntryOf` now takes the end the facing points to. Route tests are unchanged in meaning: the test builders' stations face west, so their trains still dock travelling east. Neither save holds a train, so no recorded route changed.

## .NET points worth noticing

- **A `yield return` walk stops where `Any` does** (primer, .NET basics): `Walk(...).Any(...)` stops the search at the first hit. Java has no `yield`; a `Spliterator` or a stateful `Stream.iterate` does it.
- **`HashSet.Add` as a filter** (primer): `steps.Where(seen.Add)`, the same as Java's `filter(seen::add)`.
- **A positional record with an extra `init` property** (`RailDesignRisk.Trains { get; init; } = [];`): it isn't in the constructor, so the eight-argument `new(...)` calls didn't change, and `with { Trains = … }` sets it on a copy. Java's records can't add a component without changing every constructor call.
- **A method group as a selector**: `network.Stations.Select(layout.EntryOf)` passes an instance method as the `Func<TrainStation, TrackEnd>`, Java's `layout::entryOf`.

## Design

- **Owner:** World.Domain's rail layout. `RailDesignRisks.Find(RailLayout)` keeps its interface; `StationRisks` is internal behind it, as `SignalErrors` and `SignalPatterns` are.
- **Interfaces that change:** `RailDesignRisk` gains `Trains`, `RailRiskSite` gains `Station`, the HTTP answer gains `trains`. `RailLayout.EntryOf` goes from private to internal: the station risks ask the layout for a station's entry instead of a second copy of the facing arithmetic.
- **Deletion test:** `StationRisks` earns its place: deleting it puts two station rules and their walk into `RailDesignRisks`. Its walk is not `RoutePrediction`'s: that one finds the shortest way between two given stations and ignores signals; this one asks what is reachable at all and respects one-way signals. `SignalErrors.LoopsIntoItself` walks within a block only. `Trains` on the risk is the least that carries names to the page: a general "names" list would invite other kinds to put signals or tracks there.

## Recorded answers

As #281 to #283 did: a throwaway xUnit test (deleted) serialised `SnapshotRailDesignRisks.For` on `TestWorldSnapshot.Document` and `PipeTestWorld.Document`; the two rail design risks answers in `web/e2e/fixtures/api.json` were replaced and Prettier-formatted. Their risks are unchanged (after the docking fix) but each now carries `trains: []`, and the kinds gained the two (count 0).

The journey `e2e/rail-design.spec.ts` (now `withAPathSignalBeforeADeadEndStation`) adds a dead-end station at Skövde with two trains to the routed answer, asserts the twelve chips in order, folds *Dead-end station* open, and asserts its place (`Train station at 2,567, -1,908`), its trains (`trains: Coal Express, Iron Run`) and that picking it highlights it on the map. No new screenshot: `rail-design-tab` keeps its name and shows the two new chips; the folded list is an assertion.

## Checks

`check.sh dotnet` (integration tests included), `check.sh web` and `check.sh e2e` (344 passed, 48 skipped by device) all green, no flaky test this time. The merge of `origin/feat/rail-design-risks` afterwards brought nothing.

## Technical choices to overrule

- **Docking direction turned round** (a domain fact more than a technical choice, so the owner should confirm it in a 1.2 save, as A12 of #270 does): a train docks travelling against the station's x axis, through its platforms. Evidence: all four stations of the two test saves point their x axis into their platform row. It changes which end route prediction (#278) starts and stops at.
- **A lone station is not a dead-end station**: with no other train station on its network there is none to reach, and no timetable can run there. The rule's words ("reaches no other train station") would report it; the tests of #281 to #283 each have a lone station.
- **Reaching another station counts only in its docking direction**: a train arriving at its far end can't dock there.
- **The dead-end walk respects one-way signals too**, as the reached-backwards walk does: a station beyond a signal facing the other way is not reached.
- **A signal with the save's two-way flag is passed from behind freely**: a two-way pair lets trains through either way.
- **"A rest of its network" needs a second track**: a network that is only the station's track is not reached only backwards.
- **One-headed**: a locomotive facing forward and none facing back (a train whose locomotives all face back is left out).
- **A risk's place is the station track's entry end**, its tracks the station's and its platforms'.
- **Trains on the risk as an `init` property** rather than a new positional parameter; on the answer, a positional field (every risk answers `trains`, empty when the kind names none).
- **Colours**: lime `#c0ca33` for *reached only backwards*, indigo `#3949ab` for *dead-end station*.
- **Summaries and sources** as written in `RailDesignRiskKinds`; the wiki sections *Train Station: Docking* and *Trains: Turning around* are named from memory and not checked against the wiki.

# Platforms and through lines on the Trains tab

The two station risks of a train (BR-A27, ticket #292 of spec #273): *longer than its platforms* (works badly) and *train station on a through line* (minor, listed last). Same path as #288: two values in `TrainRiskKind`, two rows in `TrainRiskKinds.Of`, one finder joined in `TrainRisks.Find`.

## What was built

- **`StopRisks.Of(layout, routed)`** (World.Domain, `Rails/`) looks at each stop a train's predicted legs arrive at, once per train and station:
  - *Longer than its platforms*: the train's length (16 m a vehicle) is more than the lengths of the station's track and its platforms' tracks added up. The numbers are `train length` and `station length`, in metres.
  - *Train station on a through line*: other trains have a predicted leg that runs over the station's track or one of its platforms without starting or ending at that station. Those are the trains **held up**.
- Both sit at the station (`TrainRiskSite.Station`), with the leg arriving there, the station's tracks, and its docking end as place, like the train errors at a stop.
- **`TrainRisk.HeldUp`** (new, an `init` property defaulting to none, so the other finders don't change) lists the trains held up. A through-line risk's `Trains` are the train docking there and the held-up trains, so it shows on each.
- **`GET …/rails`**: each `TrainRiskResponse` gains `heldUp` (train ids).
- **The Trains tab**: "Longer than its platforms · Timmersdala → Tilburg · Train station at x, y · train length: 80 m · station length: 48 m"; "Train station on a through line · … · held up: Long Haul" (instead of "trains: …"). The minor kind comes last because the kinds come in the table's order.
- **Recorded answers**: the two new kind rows written into both rails answers as in step log `2026-12-11-wait-cycles`. The page test gives Fluid Express both new risks, the through line shared with Long Haul, and checks it is last on both trains.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/StopRisks.cs`, `TrainRisk.cs`, `TrainRiskKind.cs`, `TrainRiskKinds.cs`, `TrainRisks.cs`; `src/Modules/World/SatisfactoryLedger.World/Rails/TrainRiskResponse.cs`, `SnapshotRails.cs`; `api/openapi.json`; `web/src/app/world/rails/trains-tab.*`; `web/e2e/rails.spec.ts`, `web/e2e/fixtures/api.json`. Tests: `World.Domain.Tests/Rails/StationLengthTests.cs`, `World.Tests/RailsTests.cs`, `trains-tab.spec.ts`.

## .NET points worth noticing

- **A positional record with an extra `init` property** (`TrainRisk.HeldUp { get; init; } = []`): the constructor stays as it was, so the four other finders compile untouched, and one finder sets it with `with { HeldUp = heldUp }`. In Java a record's components are all in its constructor; you'd add an overloaded constructor or a builder.
- **`with` on a value just built**: `AtStop(...) with { Numbers = [...] }` copies the record changing one member, so one factory serves both kinds. Java has no `with` for records yet (JEP 468 is a preview).

## Design

- **Owner:** World.Domain's rail layout, beside the other train finders. `TrainRisks.Find` keeps its shape; `TrainRisk` gains `HeldUp`.
- **One finder for both kinds**, since both walk the same stops and the same station tracks; the deletion test: two finders would each work out the stops and the station's tracks again.
- **`HeldUp` rather than reading the held-up trains out of `Trains`**: the first of `Trains` being the one docking would be an order nobody can see.

## Technical choices to overrule

- **Station length** is the lengths of the station's track and its platforms' tracks added up, as the save holds them; a track the layout doesn't hold counts 0.
- **Only stops a predicted leg arrives at** are checked: a stop on an unpredictable leg isn't.
- **Passing through** is a leg running over the station's or a platform's track that neither starts nor ends at that station; a train that stops there itself on that leg isn't held up.
- **The risk shows on the docking train and on each train held up**, as a risk of several trains does.
- **One risk per train docking there**: two trains docking at a station on a through line give two risks.
- **Sources**: both kinds cite "Satisfactory Wiki, Train Station" with the link `Train_Station#Usage`; the section name is not checked against the wiki.
- **"held up: …" replaces "trains: …"** on the tab when a risk holds trains up.
- **No endpoint test for `heldUp`**: it is a straight copy of the ids, and the page test reads it; the endpoint's risk test now picks the *no path* risk by kind, since the same train is also longer than its platforms there.

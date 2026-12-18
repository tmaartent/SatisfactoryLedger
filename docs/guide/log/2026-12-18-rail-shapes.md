# Rail shapes: the stored result without the map's shapes

Card 6 of the [2026-12-18 architecture review](../../architecture/reviews/2026-12-18.md). The card thought `/map` and `/rails` shared rail shapes. The code showed otherwise:

- `/map` works its shapes out from the snapshot on every request (`WorldMap.cs`, `RailShapes.Of`).
- `/map` never reads the stored rails result.
- So the stored result's curves, signals, stations and buffer stops were written by the analysis and read by no one.

With that in front of you, you decided four things (see the card's status):

- **`/map` stays swift:** it never waits for the analysis.
- **The stored result keeps only what's read.**
- **One copy stays,** as `/map`'s HTTP adapter.
- **Metres throughout** `/map`'s rails.

## What was built, and how

- **The stored result** (`World.Contracts/Rails`):
  - `RailsResult` loses `Signals`, `Stations` and `BufferStops`.
  - `TrackResult` keeps `Id`, `Block`, `BlockColour` and `PathBlock`. Its `RailNetwork`, `LengthMetres` and `Curve` are gone.
  - `RailResults.Compute` builds the tracks from the layout and no longer calls `RailShapes`.
  - The rails version goes up to 4, so every snapshot's rails are worked out once more at the next start.
- **The shape records** move from `World.Contracts` to `World.Results`, beside `TrackShape`, since they're no longer stored: `SignalShape`, `StationShape`, `PlatformShape`, `BufferStopShape`, `RailBuildingShape` and `CurvePointShape`. `RailShapesToMap` stays as the one copy into `/map`'s answer, as ADR-0037 keeps our records apart from HTTP answers.
- **Metres:** `RailBuildingResponse.Position` is a `TrackPosition` in metres, no longer a `PositionDocument` in centimetres. The 3D view converts it with `inCentimetres` before `buildingBoxes` (`area/rails-in-the-scene.ts`), as it does every track, signal and risk.
- **The e2e answers** were recorded again from a worktree's own AppHost. All three worlds' `/map` changed, since each has train stations.
- **The primer entry** from card 4 had the wrong reason for the version raise. It now says that a stored record's shape change raises the version, and names a record that's still stored.

## Tests

- **New:** `RailsTests.The_stored_rails_result_holds_no_shapes_the_map_works_out_from_the_snapshot` checks the stored document's property names, and a track's.
- **Changed:** the two `WorldMapTests` on a station's and a platform's building now expect metres. `RailKindsTests` pins the kind texts to version 4, with the texts unchanged. `rails-in-the-scene.spec.ts` gives its buildings in metres, and *draws a train station as the box of its class* went red until the 3D view converted them.
- **e2e:** 420 passed, and no screenshot changed. The stations in 3D stand exactly where they did.
- `check.sh dotnet` and `web`: green.

## Review

`/code-review` (spec on the main model, standards on Sonnet) found:

- **Fixed:** the primer entry's example named a record that no longer exists and the old version. The card's status was still *open*.
- **Left, a breach of *Commits*:** `be407c4` is typed `refactor` but also changes `/map`'s contract: the rail buildings come in metres. The standard wants that as its own `feat` commit first. The commit was already pushed, and splitting it means a forced push, which the git guardrail blocks. Nothing you see changes; the 3D view converts.
- **Left, judgement calls:**
  - The shapes still use `PointResult` from `World.Contracts`, which the stored result shares.
  - `RailShapesToMap` repeats `RailsResultToResponse.PositionOf`.
  - `RailResults` uses `RailShapes.Answered` for the switches' places.

## Points worth noticing

- **.NET:** moving a record between projects means changing its namespace. `using SatisfactoryLedger.World.Contracts.Rails;` stays in the moved files, because `PointResult` and the kinds remain there. Java has the same split between a package and its module. In .NET the project reference decides who may see a type: `World.Results` is referenced by both the World module and the analysis service, which is why the map's shapes are made there.
- **IDE0062 is an error in this build:** a local function that captures nothing must be `static`. The analyzers' warnings are errors here, as Error Prone's are when a Maven build turns them on.

## Design

- **Owner of the concept:** *the rail shapes* (`RailShapes`, `World.Results`) own how the rails are drawn. `/map`'s answer is their one adapter (`RailShapesToMap`). *The rails result* owns what the analysis found: blocks, trains, risks.
- **Deletion test:** the shapes that left the stored result fail it as a copy no one read. `RailShapes` passes it: delete it and the map has no rails.
- **Interface:** `RailsResult` narrowed. `RailShapes.Of` is unchanged.

## Shortcuts

- **`PointResult` is shared** by the stored result and the shapes. The deep version gives the shapes a point of their own, or answers them in metres straight from the layout's points. Left out because it would touch every rail result and answer once more, and the card's question was where shapes live, not their point type.

## Technical choices to overrule

- **The records are renamed `*Shape`**, from `*Result`, now that they aren't stored.
- **The stored document's test checks its property names**, as the plainest way to say what it holds.
- **The recording worktree** (`satisfactory-ledger-record`) was made and removed for the recording, as card 4's was. Your AppHost was stopped for the build; it's started again at the end.

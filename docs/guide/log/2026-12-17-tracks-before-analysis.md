# Tracks on the map before the analysis

Ticket #359 of spec #357. The map draws the rail layout as soon as a snapshot is loaded, and colours the tracks by block once the analysis has worked them out.

## What was built, and how

- **Rail shapes** (new, `World.Results/RailShapes.cs`, `TrackShape.cs`): `RailShapes.Of(RailLayoutDocument?)` gives every track (id, rail network, unused, length, curve in metres), every signal (kind, place, facing), every train station with its ends and platforms, and every buffer stop. It builds the `RailLayout`, so spare pieces are left out, and it does the rounding. A snapshot without rails gives none.
  - `RailResults.Compute` now takes its tracks' curves, networks and lengths, and its signals, stations and buffer stops, from `RailShapes.Of(layout)`, and adds only the blocks. The stored rails result keeps its shape (no version bump).
- **Unused** moved into the domain: `RailLayout.IsUnused(RailNetwork)` (no train stops on it), asked by the shapes and by `RailDesignRisks`, which decided it inline before. Its own `refactor:` commit.
- **`/map`** (`WorldMap.For`) carries `rails`: `MapRails(Tracks, Signals, BufferStops, Stations)`, copied from the shapes by `RailShapesToMap` (`MapTrack` is new; signals, buffer stops and stations reuse the rails' response records). The rail positions are in metres, the rest of `/map` in centimetres, as the endpoint's description now says.
- **`/rails`** answers each track's `id`, `block`, `blockColour` and `pathBlock` only, and no longer the signals, stations or buffer stops: they're in `/map`.
- **Track looks** (new, `web/src/app/world/rails/track-looks.ts`): `trackLooks(mapTracks, blocks)` with `blocks` pending, ready or failed, gives `of(trackId) → { colour, block, pathBlock }` and the `legend` line. It holds the block palette (moved out of `rail-layer.ts`), the neutral `#9e9e9e` and the unused `#555b60`.
- **The map's rail layer** draws tracks, signals, buffer stops and stations from `/map`, colours from Track looks, and the trains, routes, switches and risks from `/rails` as before. `railsOnTheMap` takes the map's rails as a new argument, turns the `/rails` resource's state into Track looks' `blocks`, and says `blocksLegend`. `holdsRails` is true as soon as `/map` has tracks. The map's legend shows *Blocks: being worked out* (or why they weren't) under the Rails key, and a key line for an unused network.
- Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/{RailLayout,RailDesignRisks}.cs`; `World.Results/{RailShapes,TrackShape,RailResults}.cs`; `World/Map/{WorldMap,WorldMapResponse,WorldMapEndpoints,MapRails,MapTrack,RailShapesToMap}.cs`; `World/Rails/{RailsResponse,TrackResponse,RailsResultToResponse,RailEndpoints}.cs`; `api/openapi.json`; `web/src/app/world/rails/{track-looks,rail-layer,rails-on-the-map}.ts`; `web/src/app/world/map/map-page.{ts,html}`.

## Tests

- **Moved from `RailsTests` to `WorldMapTests`** (the shapes' seam is `/map` now): the curve in metres, the length, the two rail-network tests, the signal's kind and facing, no signals before rails were read (now *no rails on the map*), the three station tests, no stations before stations were read, and the buffer stop. The hand-built snapshots they share (`WithSignal`, `WithSwitchAndBufferStop`, `WithTrain`, `Straight`, `Branching`) moved into `TestRails`.
- **New:** an unused and a used rail network, a spare piece not on the map (`WorldMapTests`); the map has the tracks while the rails are pending (`WorldMapApiTests`); `track-looks.spec.ts`; three `rails-on-the-map.spec.ts` tests (neutral while pending, coloured once in, neutral with the reason on failure).
- **Page tests** (`web/e2e/rails.spec.ts`): the pending journey now asserts the tracks drawn neutral at once with *Blocks: being worked out*, and coloured after (screenshot `tracks-before-blocks`); the failed journey asserts the tracks and the reason in the legend. The *doesn't hold the rails* journey now answers the old snapshot's `/map` without rails too, as the real API would. A helper `toTheTracks` pans and zooms the map onto the tracks for the shot, since the Train Test World has no buildings to frame.

## .NET points worth noticing

- **A record with a static factory**: `RailShapes` is a `sealed record` whose `public static Of(...)` builds it, with an `internal` overload from a `RailLayout` that `RailResults` calls so the layout is built once. Java: a record with a static factory method, the second one package-private.
- **`internal` across projects**: `RailShapes.Answered` (the rounding) is `internal`, and `RailResults` in the same project calls it; the World project can't. Java's package-private stops at the package, C#'s `internal` at the assembly (the `.csproj`).

## Design

- **Rail shapes** owns where the rail layout's pieces are; its interface is one call from a rails document. Deletion test: without it, `/map` and `RailResults` would each build the layout and round positions, which is the second copy the spec ruled out.
- **Track looks** owns how a track looks from its shape and the state of `/rails`. Deletion test: without it, the map's layer and #360's scene would each know the palette and the neutral, muted and failed rules.
- `RailLayout`'s interface widened by `IsUnused`.

## Shortcuts

- **`/map`'s rail shapes are re-copied by `RailShapesToMap` from the Contracts records** (`SignalResult` → `SignalResponse` and so on), one field at a time. The deep version is one set of response records for the rail shapes, shared by the stored result and `/map`; now, because `/map`'s records are `internal` to World and the shapes live in `World.Results`.
- **The stored rails result still holds curves, signals, stations and buffer stops**, which `/rails` no longer answers. Dropping them needs a result version bump, which the spec ruled out for now.
- **`RailLayer` still dashes the casing of a track off the largest network** beside the new unused colour: two network looks, one in the layer, one in Track looks. Moving the largest-network rule into Track looks would make Track looks the only owner of a track's look.

## Technical choices to overrule

- **`/rails` drops its signals, stations and buffer stops** too, not only the curves: they're in `/map`, and the map draws them from there. The ticket named only the curves.
- **`/rails` tracks drop `railNetwork` and `lengthMetres`** for the same reason: both are shapes.
- **`/map`'s rails are one `rails` object** (`tracks`, `signals`, `bufferStops`, `stations`), always present, empty without rails.
- **An unused network's track keeps its path-block hatching**, muted in colour; the map's tooltip says *unused: no train stops on it*.
- **The legend line** is *Blocks: being worked out*, or *Blocks: not worked out, &lt;reason&gt;* on failure, shown under the Rails key (outside the folded details so it's seen).
- **The e2e recording was edited, not recorded anew.** Port 4200 was held by another worktree's dev server and AppHost (`324-rail-tests`), so this worktree's AppHost couldn't start. The `/map` rails came from `RailShapes.Of` over the three test worlds' documents (a throwaway test, not committed), checked equal to the recorded `/rails` curves, signals, stations and buffer stops before they were moved. *Should be recorded anew with `record-e2e.sh` once a port is free.*

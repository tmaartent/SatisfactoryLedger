# 2026-12-09 · Rails: tracks on the map

The first ticket of the spec *Rails and trains on the map* (#271), ticket #274. Branch `feat/274-rail-tracks`, on the integration branch `feat/rail-map`.

## What was built

Every track of a snapshot is read from its save and drawn on the world map, on a **rail layer** that is on by default and has a toggle (the train button under the area button). Each **rail network** has its own colour; a track's tooltip gives its length and its rail network. A snapshot imported before rails were read has no rail part: the map draws no rail layer, shows no toggle, and the legend says *This snapshot doesn't hold the rails*.

- **Save reader:** `SavedWorld.Rails` (`SavedRails`): each track (`Build_RailroadTrack_C`, and `Build_RailroadTrackIntegrated_C` inside train stations and platforms) with its curve, and the **joins** between **track ends** (`TrackConnection0/1`'s `mConnectedComponents`), each once. A track end joined to two tracks is a switch already; nothing reads switches yet (#276). The game's class names are in `RailClasses`, inside the reader.
- **Snapshot document:** version 17, with a `rails` part (`RailsDocument`: tracks with their curves in centimetres as in the save, joins). A snapshot of version 16 or older reads with `Rails == null`: it doesn't hold the rails. Nothing about rails enters the world graph, the flow network document or the analysis service.
- **Domain:** `World.Domain/Rails`: `RailLayout` (made from tracks and joins; it answers its tracks and its **rail networks**, largest first; the joins stay inside until a caller needs them), `Track` (its curve in metres and its `LengthMetres` along the curve), `TrackEnd`, `TrackJoin`, `RailNetwork`, `CurvePoint`, `PointInMetres`.
- **Endpoint:** `GET /api/v1/world/snapshots/{id}/rails` (`GetRails`): `holdsRails`, and each track with its curve in metres, its length and its rail network's number. Worked out on request from the stored snapshot.
- **Web:** `world/rails/rail-layer.ts` (`RailLayer`) draws the tracks in a Leaflet pane of their own; `map-page` loads the rails, holds the toggle and the legend lines.

## How

- **Tests:** the rail layout builder, `tests/…World.Domain.Tests/Rails/RailLayoutBuilder.cs` (straight tracks laid one after the other, or any curve; `Join`, `Line`), is the one new seam; `RailNetworkTests` and `TrackLengthTests` use it (a quarter circle's Hermite curve is as long as the arc, within 0.1 m). `SavedRailsTests` reads the fixture saves: Development.sav has the four tracks of its train station and platforms with three joins; PipeTestWorld.sav six tracks in three separate stations. `RailsTests` (World.Tests) answers the endpoint on both, and on an old snapshot. `SnapshotDocumentTests` moved to version 17 and checks the rail part and an old snapshot.
- **Page test:** `e2e/rails.spec.ts`, one journey on the pipe test world (six tracks, three colours, toggle off and none left), one on an old snapshot (the answer edited with `page.route`). Screenshot `rail-layer`. `map-page.spec.ts` checks the toggle and the legend lines.
- **Recorded answers:** the two `GET …/rails` answers were **added to `web/e2e/fixtures/api.json` by hand**, as the endpoint answered them on the AppHost run from this worktree after importing Development.sav and PipeTestWorld.sav, under the recording's own snapshot ids. Not recorded anew with `npm run e2e:record`: a worktree's AppHost has a database of its own, empty, without the Catalog or the resource node table, so a full recording would have changed every other answer. `recording.spec.ts` checks them against the contract.
- **Rule coverage:** `BR-A26 #272` and `BR-A27 #273` listed in `untested-rules.txt`.

## Design

- **The module that owns the concept:** the World module; the rail layout in its domain (`World.Domain/Rails`), beside the pipe layout and apart from the world graph. `SnapshotRails` (`World/Rails`) turns a stored snapshot into the layout and the layout into the response, as `SnapshotDesignRisks` does for pipes.
- **Interfaces:** new. `SavedWorld.Rails`, `SnapshotDocument.Rails`, `RailLayout` and `RailsResponse` are each a record or class the next tickets add to (signals, stations, platforms, buffer stops, trains) without reshaping: new lists beside `Tracks` and `Joins`, new fields on `TrackResponse` (its block, #275). `RailLayer.draw(rails, shown)` is the web's one entry point; the markers, the outline and the train view go in it, not in `map-page.ts`.
- **Deletion test:** delete `RailLayout` and the endpoint would join tracks into networks itself, and so would each risk spec; it earns its place. `Track.LengthMetres` is what routes and the room at a signal will add up. `TrackEnd.Index` stays a number (0 or 1), since it isn't confirmed which one starts the curve.
- **Seen, not changed:** on the pipe test world, a fluid freight platform's footprint is drawn across its track (`rail-layer` shot): the tracks lie along x 16 m apart as the save places them, so the footprint's orientation looks off. Flagged for the owner, not touched here.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A record's property set from its own parameter:** `public double LengthMetres { get; } = LengthOf(Curve);` works the length out once, when the `Track` is made (primer). | A Java record can't hold a field of its own; a method would compute it on each call. |
| **An optional positional parameter on a stored record:** `SnapshotDocument(…, RailsDocument? Rails = null)` keeps every old caller compiling, and System.Text.Json leaves it `null` when an old document has no `rails`. `FromJson` lifts version 16 to 17 with `with { Version = CurrentVersion }`. | Jackson with a constructor and `@JsonCreator`, the missing property `null`; the version bump by hand, as a Flyway-like upcaster. |
| **`int.TryParse(portName[TrackConnectionPort.Length..], out int index)`:** a range slices a string, and `out` declares the parsed value inline. | `Integer.parseInt(s.substring(n))` in a `try`/`catch`. |
| **A misleading `Order` error** (primer). | |

## Web points

| Angular / Leaflet | Java / Spring, TypeScript |
|---|---|
| **A Leaflet pane with its own SVG renderer** for the rails, above the buildings, with `pointer-events: none` on the pane so the canvas below keeps its clicks (primer). | Swing's `JLayeredPane`. |
| **`resource()` per endpoint:** the rails load beside the map, so the map draws first and the rails arrive on their own. | Two `@Async` calls joined only where both are needed. |

## Technical choices to overrule

- **Rails drawn above the buildings and belts**, in a pane of their own (z-index 450), not under them: the tracks of a station run inside its footprint, and under it they would not show. The toggle hides them where they cover a factory.
- **SVG for the tracks**, while the rest of the map is canvas: each track is a `<path>` a page test can count, and a pane above the canvas would otherwise swallow its clicks. If a big world proves slow, canvas with a bring-to-back is the way back.
- **Network colours** from the prototype's block palette, cycled; the first network (the largest) is blue. #275 colours by block instead.
- **Rail networks ordered largest first**, ties by their first track's id, so a world's main line keeps the first colour.
- **Curves in metres from the endpoint**, with tangents, sampled on the page by the map's `sampleCurve`, which now takes the projection as a parameter; the server could sample them instead.
- **Length** summed over 32 chords per curve point pair.
- **No integration test through the API** for the endpoint: `RailsTests` covers what it answers; `LoadSnapshotAsync` is the map's.
- **Recorded answers added by hand**, as *How* says.
- **No fixture save without rails:** all three fixture saves hold a train station's tracks, so "a save without rails reads with an empty rail part" is covered by `SavedRails.None`, the default, not by a save.

## Checks

`check.sh dotnet` ok, `check.sh web` ok, `check.sh e2e` ok (screenshot `rail-layer`).

# The Rail design tab, with dead ends

The first rail design risks (BR-A26, ticket #281 of spec #272), and the path the later kinds (#282 to #286) follow: a function of the **rail layout**, a kinds table with an order, an endpoint, and a Rail design tab on the map.

## What was built

- **`RailDesignRisks.Find(RailLayout)`** (World.Domain, `Rails/`) returns a `RailDesignRiskReport`: the risks in order, and per kind why it wasn't checked (none, for a layout). `RailDesignRiskReport.WithoutRails` gives every kind not checked, "The snapshot doesn't hold the rails: import the save again to check this."
- **Each `RailDesignRisk`** has its kind, where it sits (`RailRiskSite`: a track end, a signal, a block or a stretch) and the id it sits at, the tracks to highlight, its numbers (`DesignRiskNumber`, shared with the pipe risks), its place in metres, and `Unused` (always false until #286).
- **The kinds table** `RailDesignRiskKinds.Of(kind)` gives title, summary, source and **order** (`RailDesignRiskOrder`: stops trains, can lock or collide, minor). `RailDesignRiskKinds.InOrder` sorts the kinds by order, then enum order; the risks and the endpoint's kinds follow it.
- **Two kinds**, both stopping trains: *dead end* (a track end joined to nothing and closed by no buffer stop; a platform's track is a track, so a platform row's open end is one) and *track ends not joined* (two such ends within 1 m, of different tracks, paired nearest first: one risk with the gap, at the midpoint, instead of two dead ends).
- **`GET /api/v1/world/snapshots/{id}/rail-design-risks`** (`GetRailDesignRisks`, in `RailEndpoints`), computed on request by `SnapshotRailDesignRisks.For`, never stored. Factory pages still count only `getDesignRisks` (pipes), so their counts don't change.
- **The Rail design tab** (`web/src/app/world/rails/rail-design-tab.*`): a chip with its count per kind, then the kinds under their order's heading, each folding open to its summary, source and risks. Picking a risk draws its tracks in a wide yellow outline and a ring at its place, on the rail layer's pane (`RailLayer.highlight`), and fits the map to them; it goes when another tab opens.
- **Recorded answers**: only the new endpoint's two answers were added to `web/e2e/fixtures/api.json`, not recorded anew (below).

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/RailDesignRisk*.cs`, `RailRiskSite.cs`, `RailLayout.cs` (`IsJoined`); `src/Modules/World/SatisfactoryLedger.World/Rails/SnapshotRailDesignRisks.cs`, `RailDesignRisk*Response.cs`, `RailEndpoints.cs`; `api/openapi.json`; `web/src/app/world/rails/rail-design-tab.*`, `rail-layer.ts`, `map/map-page.*`; `web/e2e/rail-design.spec.ts`. Tests: `World.Domain.Tests/Rails/RailDesignRisksTests.cs`, `RailDesignRiskKindsTests.cs`, `World.Tests/RailDesignRisksTests.cs`. `BR-A26 #272` left `untested-rules.txt`.

## .NET points worth noticing

- **A lazy `Where` over a set the loop fills** (`RailDesignRisks.TrackEndRisks`): the pairs are filtered by `!paired.Contains(...)` while the loop adds to `paired`, so a pair whose end a closer pair already took is skipped. LINQ is lazy like a Java stream, but reading state the loop changes is ordinary in C# (primer, .NET basics).
- **A static property initialised from a method** (`RailDesignRiskKinds.InOrder { get; } = [.. ...OrderBy(kind => Of(kind).Order)]`): runs once, when the class is first used, like a Java `static final` field set in a static initialiser.
- **`GetValueOrDefault` on a dictionary of strings** returns `null` for a kind that was checked: the endpoint reads "checked" as "no reason" (`SnapshotRailDesignRisks.For`). Java's `Map.get` does the same; in C# the nullable annotation `string?` says so in the type.

## Design

- **Owner:** World.Domain's rail layout. `RailDesignRisks` is a function of it, as `DesignRisks.Find` is of the pipe layout. Its interface: `Find(RailLayout) → RailDesignRiskReport` and the kinds table; the later kinds add rows and finders behind it, without changing it.
- **`RailLayout` widens by `IsJoined(TrackEnd)`**: the joins were private, and a dead end needs to know one end. Deletion test: without it, the finder would rebuild the joins from the snapshot, a second copy of the layout's join graph.
- **`SnapshotRails.LayoutOf` and `SnapshotDesignRisks.NumberOf` became `internal`** so the rail adapter builds its layout and words its numbers the same way, instead of a second copy of each.
- **`RailRiskSite.Signal`, `Block`, `Stretch`** have no caller yet: they are the shape #282 to #285 fill in, as the ticket asked.

## Recorded answers

Recording anew would import the saves again, under new snapshot ids, and change every key of `api.json`. Instead, a throwaway xUnit test (deleted, not committed) serialised `SnapshotRailDesignRisks.For` on `TestWorldSnapshot.Document` and `PipeTestWorld.Document` (the same two saves the recording imports) with the API's JSON options (web defaults, camelCase enums); it also serialised `SnapshotRails.For` and checked it equals the recorded rails answer, so the documents match what the recording saw. The two answers went in under the recorded snapshot ids, sorted as `record.mjs` sorts, and formatted by Prettier. The AppHost wasn't started.

## Technical choices to overrule

- **Only open ends pair up** as *track ends not joined*: an end joined to a track, lying within 1 m of another track's end, is not reported (a switch's branches lie together and aren't joined to each other). The glossary's "two such ends" says the same; named here because the business rule's wording is looser.
- **Pairing nearest first**, each end in at most one pair; ends of the same track never pair; the gap is the straight distance in 3D; the risk's place is the midpoint.
- **A risk's id is the track** for a track end (`SitsAt`), the first track by id for a not-joined pair. Which end it is shows in its place, not as a separate field.
- **`DesignRiskNumber` shared** with the pipe risks (domain and response), rather than a rail copy.
- **Sources** worded "Satisfactory Wiki, Railway: Buffer stop" and "Satisfactory Wiki, Railway: Building"; the owner may want other pages or sections.
- **The not-checked reason** adds the pipe kinds' "import the save again to check this" to the ticket's "the snapshot doesn't hold the rails".
- **The list keeps the server's order**: kinds aren't moved by whether they have risks, as the pipe tab does, since the order is the point. A not-checked kind shows "–" on its chip.
- **A risk in the list reads "Track end at x, y"** (metres, rounded), since rail ids have no display name.
- **The highlight** is drawn on the rail layer's pane even when the rail layer is switched off, and fits the map with up to zoom 1, as a focused pipe piece does.
- **The tab's icon** is `alt_route`; its place is after Pipe design.
- **The recording edited by hand** (above), not recorded anew.

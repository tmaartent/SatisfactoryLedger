# Step 191 · Needless parts as design risks

Ticket #244 of spec #242, on branch `feat/244-needless-parts-as-design-risks` off `feat/one-kind-of-design-risk`. Step 190 made the domain find one kind of design risk; this step makes the API answer with it and the web show it: needless parts are listed and counted with the other design risks (BR-A24, BR-A25). It also does card 2 of the architecture review of 2026-12-09: one Pipe design tab for the map and the 3D view, with the parts on unconnected networks shown only when asked for.

## What was built

- **API:** `/snapshots/{id}/design-risks` answers with `risks` and `kinds` only. A needless pump is in `risks`, its kind among the 15 `kinds`, in the domain's order (needless kinds last). `NeedlessPartResponse`, `NeedlessPartKindResponse` and the two API-side enums of step 190 are deleted; `SnapshotDesignRisks.For` maps the one list without a split. The summary now reads "What the Pipeline Manual advises against …". A breaking change: the web is the only caller.
- **Web client:** generated again. The hand-written `PipeDesignKind` union and the `PipeDesignPart` and `PipeDesignKindText` interfaces are deleted; `design-risk-list.ts`, `area-model.ts` and `design-risk-highlights.ts` work on `DesignRiskResponse` and `DesignRiskKindResponse` directly.
- **One Pipe design tab:** `PipeDesignTab` takes the map's rows as its look (a `<details>` per kind: tick box when it found something, colour dot, title, its count or *not checked*; opening to the manual's text, the reason it wasn't checked and the parts). The map's inline tab in `map-page.html` is gone; the map passes `[partsLinkToPlace]="true"`, so a part is a link to its place, and the 3D view's parts are buttons that frame the piece. Each page passes its own first sentence through `<ng-content />`. The *Needless parts* heading, its text and its empty line are gone, and with them the map's "N shown." line.
- **Unconnected networks:** `designRiskListing(risks, showUnconnected)` in `design-risk-list.ts` says which parts are listed and how many stand on unconnected networks. The tab shows "Show N more on unconnected networks (no machine on them yet)", off on each visit and not there when no part is unconnected. Ticked, each such part is marked "· unconnected". The map keeps the toggle's state in `showUnconnectedRisks` and draws only the listed parts; the area view keeps it in its own `showUnconnectedRisks`, lights up only the listed parts, and counts them for the factory tile.
- **The factory tile** reads `designRiskCount`, the area view's listed parts: needless parts included, unconnected ones once the toggle is ticked.
- **Markers:** one class, `design-risk`, for every kind; the needless kinds keep their calmer colours from `pipeDesignLooks`. `.needless-part` is gone from `styles.scss`.
- **`OwnerWorldCounts`** and `owner-counts.sh` count the one list.

## Tests

- **API (seam 3):** `WorldDesignRiskApiTests`: the answer's members are `risks` and `kinds` only, a pump that lifts nothing is among the risks with its kind (BR-A25); the "every kind hits" test counts 14 kinds, leaving out *a pump on a gas line*, which the Pipe Test World doesn't build.
- **Pipe Test World (seam 2):** `NeedlessPartsTests` reads the merged answer's `Risks` and `Kinds`; `DesignRisksTests` takes the domain's `DesignRiskKind` in its theories again (the `nameof` and `Enum.Parse` of step 190 are gone).
- **Web unit:** a first `pipe-design-tab.spec.ts` (12 cases through a host component): the page's sentence, the order in bands with the needless kinds last, the calmer colour, the manual's text and the not-checked reason, a part's numbers and placement, unticking a needless kind, focus versus link, the unconnected toggle (count, marking, absent when it hides nothing), "No design risks stand here." `map-page.spec.ts` keeps what is the map's own: the rows are the tab's, links carry `focus=`, markers per listed part in the dots' colours, the needless one calm, unticking takes markers off, the unconnected ones join once shown. The needless describe and the `area-model.spec.ts` needless case are gone: one kind, one rule.
- **Journeys (seam 4):** `pipe-design.spec.ts` (map): 15 rows, the needless kind last among those found and its link to its place, the toggle with "Show 1 more…", 64 markers then 65, "· unconnected" on the feed pipe. `pipe-design-3d.spec.ts`: one list in the area and on the factory page, the needless kind last and grey, unticking and framing it; the tile reads "1 design risk" with a needless pump, and follows the toggle from 1 to 2.
- **Recorded answers:** `web/e2e/fixtures/api.json` edited by hand into the new shape (needless parts appended to `risks` with `placement: null`, needless kinds to `kinds`); `recording.spec.ts` checks them against the contract. Two states a fresh import doesn't produce are made in the journeys by editing the answer: a needless pump inside the area (as before, now in `risks`) and an unconnected copy of the feed pipe risk between the smelters.
- **Evidence:** `pipe-design-tab` (the map's tab) and `pipe-design-in-3d` (the 3D tab, now taken with the needless pump in the list). `needless-parts` and `needless-parts-in-3d` are gone: their view is the tab's.

## Technical choices to overrule

- **The tab's part is a link or a button by an input,** `partsLinkToPlace`, rather than a projected template per page: two behaviours, one flag.
- **The first sentence is projected** with `<ng-content />`, so the tab holds no page's wording.
- **The toggle counts every unconnected part in scope,** listed or not, so its "N more" stays the same when ticked; it disappears only when no part is unconnected.
- **The tick box's label is "Show <title>"** on both views (it was "Show on the map" and "Light up <title>").
- **"N shown." is gone from the map:** the counts per kind and the toggle's number say it.
- **The kinds' `count` from the API is still not read:** a row counts the parts it lists, which follows the area and the toggle.
- **The "every kind hits" API test leaves *a pump on a gas line* out by name,** since the Pipe Test World has no gas line; the domain tests cover that kind.
- **The test class `NeedlessPartsTests` keeps its name:** "needless part" is a word for the docs and two kinds, and the class tests those two kinds.

## Design

`World.Domain/Pipes` owns the concept and is unchanged. The World module's interface narrows: the answer loses two members and the module loses four types. On the web, `design-risk-list.ts` owns listing (`designRiskListing`, `kindGroups`) and `PipeDesignTab` owns the tab; the map page loses its inline tab and six helpers, the area view loses `needlessPartsHere`. Deletion test: delete `designRiskListing` and the unconnected rule reappears in the tab, the map's markers and the area's lights and tile; delete `PipeDesignTab` and two tabs come back. `partsLinkToPlace` earns its keep only while the two pages want different clicks.

**Files:** `src/Modules/World/SatisfactoryLedger.World/DesignRisks/{DesignRisksResponse,DesignRiskKindResponse,DesignRiskEndpoints,SnapshotDesignRisks}.cs` (deleted: `DesignRiskKind.cs`, `NeedlessPartKind.cs`, `NeedlessPartResponse.cs`, `NeedlessPartKindResponse.cs`); `api/openapi.json`; `tests/SatisfactoryLedger.Api.IntegrationTests/World/{WorldDesignRiskApiTests,OwnerWorldCounts}.cs`; `tests/SatisfactoryLedger.World.Tests/{DesignRisksTests,NeedlessPartsTests}.cs`; `scripts/agent/owner-counts.sh`; `web/src/app/world/design-risks/{design-risk-list.ts,pipe-design-tab.*}`; `web/src/app/world/map/map-page.{ts,html,scss,spec.ts}`; `web/src/app/world/area/{area-page.ts,area-page.html,area-model.ts,area-model.spec.ts,design-risk-highlights.ts}`; `web/src/styles.scss`; `web/e2e/{pipe-design,pipe-design-3d}.spec.ts`; `web/e2e/fixtures/api.json`; `docs/guide/primer.md`; `docs/architecture/reviews/2026-12-09.md`; this log.

## .NET and Angular points

- **The schema follows the response's enum:** with the API-side enums gone, `DesignRiskResponse` carries the domain's `DesignRiskKind`, and `api/openapi.json` lists its 15 members. The domain enum is `public`, so the World test theories take it as an `[InlineData]` argument directly; the internal one of step 190 couldn't be (CS0051). Springdoc would do the same with a domain enum on a DTO.
- **`<ng-content />`** puts the caller's markup inside a component, styled by the caller: React's `children`, a Thymeleaf fragment parameter.
- **`model()` with `[(showUnconnected)]="showUnconnectedRisks"`** binds a page's writable signal both ways, so the toggle's state lives in the page (the area view, which the factory tile reads) while the tab flips it. Java has no template binding to compare; in React it's a `value` and `onChange` pair lifted to the parent.
- **`<details>` with a checkbox in its `<summary>`:** the box stops the click's propagation so ticking doesn't fold the row.

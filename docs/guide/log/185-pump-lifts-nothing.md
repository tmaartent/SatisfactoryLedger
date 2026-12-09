# Step 185 · A pump that lifts nothing

Ticket #236 of spec #235 (needless parts), on branch `feat/236-pump-lifts-nothing` off the integration branch `feat/needless-parts`. The first **needless part** kind, end to end, and the shape that #237 (a pump on a gas line) and #238 (the 3D tab) reuse. BR-A25 is new.

## What was built

- **World domain, `DesignRisks.Find`:** the report gains `NeedlessParts` and `NeedlessUnchecked` beside `Risks` and `Unchecked`. A new `NeedlessPartKind` enum (one member, `PumpThatLiftsNothing`; #237 adds the second) and a `NeedlessPart` record shaped like `DesignRisk` (kind, piece, machines, unconnected, numbers). Per pump, `NetworkView.RoomLeftWithout` reruns BR-A22's reach (`HeadLift.Reaches`) at the design head lift with that one pump as a plain piece (`Lift = null`); the pump is needless when every piece of its network reached before is still reached (to within the design risks' 0.05 m). Its number, *room left without it*, is the smallest margin over the reached pieces past its outlet. Skipped: pumps built backwards (`IsBackwards`), pumps on a gas line, pumps the fluid doesn't reach. Not checked without `KnownPipeFacts.PumpDirection`, through the same `LeftOut` the design risks use, now generic over the kind.
- **Adapter and API:** `DesignRisksResponse` gains `needlessParts` (`NeedlessPartResponse`: kind, piece, position, machines, unconnected, numbers) and `needlessKinds` (`NeedlessPartKindResponse`: kind, title, summary, pages, count, checked, not-checked reason). Additive only: the pages still make one call. `DesignRiskTexts.Of(NeedlessPartKind)` holds the title, summary and page (p. 7). `api/openapi.json` and the web models are regenerated.
- **Web, the map's Pipe design tab:** below the design risks, a **Needless parts** heading, one line on what they are, and the kinds in the same folding rows (checkbox, dot, count or *not checked*, the manual's advice, the list with links to `?focus=`). The two sections share one `<ng-template #kindGroup>`. Needless parts get markers of their own class, `.needless-part`, in a calmer blue-grey (`#90a4ae`) with an offset of their own (`[-15, 20]`), so the design risks' marker count and colours are unchanged.
- **Shared web module, `design-risks/design-risk-list.ts`:** made generic so #237 and #238 add data, not code: `PipeDesignKind = DesignRiskKind | NeedlessPartKind`, `PipeDesignPart`, `pipeDesignLooks` (was `designRiskLooks`, now holds both families), `listedParts` (was `listedRisks`) and `kindGroups` (was `designRiskGroups`), whose groups hold `parts` (was `risks`). The 3D tab and its highlights only follow the renames; #238 adds its section.
- **Docs:** BR-A25 *Needless parts* in `docs/domain/business-rules.md`; the glossary entry was already on the integration branch.

## Tests

- **Seam 2, hand-made layouts** (`PumpThatLiftsNothingTests`, BR-A25): two pumps stacked on a climb, only the second reported, with *room left without it: 2 m* and its machines; an unpowered pump on a level line, both *a pump without power* and needless; a backwards pump on a level line, not needless; a pump whose removal leaves a pipe between the design and the max head lift, not reported; a pump past which a pipe would be short, not reported; no pump direction, not checked. `HandMadeLayout` gains heights and fluid outputs (every pipe, pump and output now has them), `Pump(id, at, outlet, powered, headLift)` and `Without(facts)`; the existing feed line and heap tests still pass.
- **Seam 1, the Pipe Test World** (`NeedlessPartsTests`): `14 right` reported, with 8 m of room; `14 wrong`, `6 Right`, `6 Wrong`, `VOP` not; the unpowered `6 Wrong` pump stays *a pump without power*; the kind's title, summary, page and count; `Pumps = null` leaves it not checked with the design risks' reason.
- **API** (`WorldDesignRiskApiTests`): the answer carries `needlessParts` and `needlessKinds`; the every-kind test still counts 13 design risk kinds.
- **Web spec** (`map-page.spec.ts`): the section below the design risks, its row, advice, number and link; its marker in the dot's colour, apart from the design risks' markers, gone when unticked. The existing tests now look in `.design-risks`.
- **Journey** (`pipe-design.spec.ts`): the first journey asserts the heading, the one kind with `· 1`, the advice (p. 7) and *room left without it: 8 m*, and takes the **`needless-parts`** shot; the markers journey asserts the one `.needless-part` marker in its dot's colour, and none once the tab closes. `risk-markers` now shows that marker too.

## Not as the ticket says: `14 wrong`

The ticket's acceptance criteria say `14 wrong` reports *a pump that lifts nothing*. Its network has one pump, `Build_PipelinePump_C_2147120223`, and it is **built backwards** (BR-A24 reports it so). The spec's story 13 and the grilling decision say a pump built backwards is never needless, so it isn't reported, and the Pipe Test World has **one** needless pump, not two. The probe in the spec's notes didn't skip backwards pumps. **The owner decides:** keep the rule (as built), or report a backwards pump too.

## The recorded answers

An AppHost from the main checkout was already running on port 4200, so mine couldn't start beside it, and stopping someone else's wasn't mine to do. Instead, a throwaway integration test (not committed) imported the game file, the resource nodes and the saves into the Testcontainers database through this branch's API and wrote each `design-risks` answer out. For Development and the Pipe Test World, `risks` and `kinds` came out identical to the recording, and only `needlessParts` and `needlessKinds` were added to `web/e2e/fixtures/api.json` (54 lines added, nothing else changed; Prettier-formatted). Development has no needless pump (count 0, checked).

## The owner's world

The owner's newest real save, *Desert Start Cleaned_autosave_2.sav* (7 Dec), imported the same way: **119 pumps that lift nothing**, all on connected networks; none of them is one of its 4 *pumps without power*. Before this step there was no such count (0 reported). These are model results: the reach is BR-A22's estimate, not the game's. After the review fixes the count is 99; see step 186.

## .NET / Angular points

- **`where TKind : notnull`** on the generic `LeftOut<TKind>`: `Dictionary`'s key requires it, and with warnings as errors an unconstrained type parameter doesn't build. Java's `HashMap` takes a null key and has no such constraint. See the primer.
- **A `let-` variable in an `<ng-template>` is `any`.** Indexing `pipeDesignLooks[group.kind.kind]` with it fails under `strictTemplates` (TS7053), so the template calls the typed `colourOf(kind)` and `placementText(placement)`. See the primer.
- **Records shaped alike, not shared:** `NeedlessPartResponse` repeats `DesignRiskResponse`'s fields minus `placement` instead of a common base record, so the OpenAPI schema stays two flat objects and the generated TypeScript two plain interfaces; on the web, the structural `PipeDesignPart` interface fits both, as TypeScript's typing is structural (Java's nominal typing would need a shared interface).

## Technical choices to overrule

- **One kind member for now:** `NeedlessPartKind` has only `PumpThatLiftsNothing`; #237 adds `PumpOnAGasLine` with its own text and need (`Gases`).
- **"Every piece reached before"** is over the pump's whole network, and only pieces with a known top count; the number is over pieces past the pump's outlet. **A pump the fluid doesn't reach, or with nothing reached past it, isn't reported** (it would be needless only vacuously).
- **The reach is rerun over the whole layout per pump** (`HeadLift.Reaches` takes no network); fine for 119 + pumps, cheap to narrow later.
- **The number's name** is *room left without it*; floored at 0 when a piece sits inside the 0.05 m tolerance.
- **Markers:** a separate class `.needless-part` (same shape as `.design-risk`), colour `#90a4ae`, offset `[-15, 20]`. No count line (`N shown.`) for the needless section; the chip counts carry it.
- **Renames in the shared web module** (`pipeDesignLooks`, `listedParts`, `kindGroups`, `group.parts`) so the needless kinds aren't listed under "design risk" names.
- **The recording spliced, not re-recorded** (see above); the answers' other fields are unchanged and checked equal.

## Design

The module that owns the concept is the World domain's pipe layout checks (`DesignRisks`): its interface is still a `PipeLayout` in and one `DesignRiskReport` out; the report widens by two fields, as the spec agreed. `RoomLeftWithout` sits on the private `NetworkView` beside `HeightLeftNearTheLimit` and reuses its reaches, `Side` and tolerance. Deletion test: deleting `NeedlessPartsOf` loses the only place that knows a pump can be needless; deleting the generic `LeftOut` puts a second copy of the not-checked filter back. On the web, `design-risk-list.ts` stays the one home of the Pipe design tab's kinds, looks and grouping, now for both families; the map page's `#kindGroup` template keeps the two sections from drifting apart.

**Files:** `src/Modules/World/SatisfactoryLedger.World.Domain/Pipes/{DesignRisks,DesignRiskReport,NeedlessPart,NeedlessPartKind}.cs`; `src/Modules/World/SatisfactoryLedger.World/DesignRisks/{SnapshotDesignRisks,DesignRiskTexts,DesignRisksResponse,NeedlessPartResponse,NeedlessPartKindResponse}.cs`; `api/openapi.json`; `tests/SatisfactoryLedger.World.Domain.Tests/Pipes/{HandMadeLayout,PumpThatLiftsNothingTests}.cs`; `tests/SatisfactoryLedger.World.Tests/NeedlessPartsTests.cs`; `tests/SatisfactoryLedger.Api.IntegrationTests/World/WorldDesignRiskApiTests.cs`; `web/src/app/world/design-risks/{design-risk-list.ts,pipe-design-tab.ts,pipe-design-tab.html}`; `web/src/app/world/area/design-risk-highlights.ts`; `web/src/app/world/map/{map-page.ts,map-page.html,map-page.scss,map-page.spec.ts}`; `web/src/styles.scss`; `web/e2e/{pipe-design.spec.ts,fixtures/api.json}`; `docs/domain/business-rules.md`; `docs/guide/primer.md`; this log.

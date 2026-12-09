# Step 191 · One head lift status per piece, on the map and in the 3D view

Ticket #249 of spec #248 (card 5 of the architecture review of 2026-12-09). Branch `feat/249-head-lift-status`, from the integration branch `feat/head-lift-status`.

## What was built

- **The status, decided once** (`World.Domain/Pipes/HeadLift.cs`): `HeadLift.Statuses(pieces, links, outputs)` gives each piece the fluid reaches a `PieceHeadLift(HeadLiftStatus Status, double Metres)`:
  - **within head lift**, top at or under the design reach: the metres to spare under it;
  - **near the limit**, top between the two: the height left under the max reach;
  - **short of head lift**, top above the max reach: how far above.

  `HeadLift.Tolerance` (0.05 m) counts a top that much above a limit as under it, at both limits. A piece the reaches leave out (a gas network, a piece no fluid reaches) has no status. The numbers are not rounded here.
- **Near the limit reads the status** (`DesignRisks.cs`): `HeightLeftNearTheLimit` used to compare the reaches and the top itself; it now takes the status's number when the status is near the limit. `NetworkView`'s tolerance is `HeadLift.Tolerance`, so *a buffer too high to fill* uses the same 0.05 m at the max (it already did, now from the one constant).
- **The map's pipe answer** (`World/Map`): `MapConveyor.HeadLiftToSpare` is gone; a pipe has `HeadLift: MapHeadLift?` with the status and its number rounded to 0.1 m. `PipeHeadLifts.ToSpare` became `PipeHeadLifts.Of`. `api/openapi.json` has `HeadLiftStatus` and `MapHeadLift`; the web client is generated again.
- **Web** (`world/map/map-model.ts`): one look per status, `headLiftLook(headLift)`, gives the colour, whether it's marked (drawn thicker, as before), and the sentence. The map's tooltip, the map's pipe colour and the 3D view's tube colour (`tubeColour`) and its side panel all read it. Short of head lift is orange; the others use the pipe colour. The sentences: "Head lift: 3.2 m to spare", "Head lift: near the limit, 0.6 m left under the max", "Head lift: 4.3 m short: fluid may not get across". `shortOfHeadLift` and `describeHeadLift` (the sign test) are gone.
- **The recorded answers** (`web/e2e/fixtures/api.json`): the two map answers have `headLift` in place of `headLiftToSpare`. Edited, not recorded again: see *Technical choices*. The Pipe Test World's map has pipes in all three statuses (384 within, 2 near the limit, 10 short).
- **Review file:** card 5's **Status:** is "decided 2026-12-09; spec #248".

## Tests

- **Head lift on hand-made pieces** (`HeadLiftTests`): each status with its number; a top 0.05 m and 0.06 m above the design and above the max; no number below 0 at exactly 0.05 m above; no status on a gas pipe or on one no fluid reaches. The two `Headroom` tests went with `PipePiece.Headroom`, which nothing in `src/` called any more.
- **Near the limit and buffers** (`DesignRisksTests`, `PipeTestWorldTests`): unchanged, and still green.
- **The map on the Pipe Test World** (`HeadLiftMapTests`): "10 wrong" is near the limit and not short; "10 max" is short, with a number above 0; a snapshot without pump data has no status. `WorldMapTests`: the water extractor's pipe is within head lift with 10 − 4.3 = 5.7 m to spare (was 11 − 4.3 at the max).
- **The migration test** (`CatalogMigrationTests`): the pipe past a Mk.1 pump, with the old 120 m pump, is within head lift with 7 + 100 m to spare under the design (was 9 + 110 at the max).
- **Web:** the map model spec covers each status's sentence and colour, the area model spec the tube colour per status, the map page spec the short pipe's tooltip.
- **Journey** (`e2e/pipe-design.spec.ts`, "a pipe's head lift status on the map"): focuses a pipe in each status on the Pipe Test World's map and asserts the tooltip's sentence, no orange at a within or near pipe, and orange at the short one (pixels of #ffa726 in a 40 px square at the focus). Evidence: `head-lift-near-the-limit`, the tooltip of a pipe near the limit.

## Design

- **Owner of the concept:** the head lift module, `HeadLift` in `World.Domain/Pipes`. Its interface widens by one function, `Statuses`, and two types, `HeadLiftStatus` and `PieceHeadLift`; `Reaches` stays, since the design risks still read the reaches at the max without unpowered pumps and without needless pumps.
- **Callers:** `DesignRisks` (near the limit) and the map (`PipeHeadLifts.Of`) both ask `Statuses`, so BR-A22's thresholds live in one place. The web chooses a colour and a sentence per status and compares nothing.
- **Deletion test:** delete `Statuses` and the comparison of top against two reaches with a tolerance comes back in the design risks and in the map, as it was. It earns its place. `PieceHeadLift` and `MapHeadLift` are two records of the same shape: the domain's carries the exact number, the map's the rounded one shown, and the map keeps its answer types its own (as `DesignRiskResponse` beside `DesignRisk`).
- `PipePiece.Headroom` is deleted: its one caller, the map, now reads the status.

## .NET points

- **A property pattern that binds a value** (`HeightLeftNearTheLimit`): `x is { Status: HeadLiftStatus.NearTheLimit, Metres: var left } ? left : null` checks null, a constant and binds a field in one go. Java 21 gets close with record patterns (`instanceof PieceHeadLift(var s, var left) && s == NEAR_THE_LIMIT`), TypeScript with a discriminated union narrowed by `if (x?.status === 'nearTheLimit')`. Added to the primer.
- **A domain enum on the wire:** `HeadLiftStatus` is a World.Domain enum used directly in the map answer, as `DesignRiskKind` is in the design risks'. The API's `JsonStringEnumConverter` with camelCase (`Program.cs`) turns `NearTheLimit` into `"nearTheLimit"`, and the OpenAPI document lists the three strings, so ng-openapi-gen makes a TypeScript union `'withinHeadLift' | 'nearTheLimit' | 'shortOfHeadLift'`. Spring with Jackson would write `NEAR_THE_LIMIT` unless told otherwise.
- **`Record<HeadLiftStatus, …>` in TypeScript** (`headLiftLooks`): a map with a key per member of the union, so a fourth status fails to compile until it has a look. The C# side has no such check on a `switch` over an enum without a default arm; the compiler only warns (CS8509) when the switch is an expression.
- **A Leaflet tooltip lingers for a moment** after the map redraws its pipes: the journey takes the last tooltip. Added to the primer.

## Technical choices to overrule

- **Names:** `HeadLiftStatus` (the glossary's term) with `WithinHeadLift`, `NearTheLimit`, `ShortOfHeadLift`; `PieceHeadLift` for a piece's status and number; `MapHeadLift` for the map's; JSON `headLift: { status, metres }`, null without an estimate.
- **Within head lift's number is never below 0:** a top up to 0.05 m above the design reach is within head lift with 0 m to spare, not −0.05 m. Near the limit was already clamped to 0 the same way.
- **The recorded answers were edited, not recorded again.** The new `headLift` of each pipe was computed by the back end itself, from the same two save files the tests read (`WorldMap.For` on `TestWorldSnapshot.Document` and `PipeTestWorld.Document`, in a throwaway test), and written where the recording had a `headLiftToSpare`. Checked against the old recording: every short pipe was short before by the same metres (within 0.1 m), and every pipe with no spare still has no status. 76 pipes holding Nitrogen Gas get a status from the tests' catalog, which doesn't know Nitrogen Gas as a gas; the recording's catalog does, so those stay null, as the app answers. No other field changed.
- **The near-the-limit pipes in the recording have 0 m left** ("10 wrong" tops out exactly at 11 m): the journey asserts "near the limit, 0 m left under the max", the recording's truth, rather than an invented 0.6 m.
- **The 3D view's side panel** shows the sentence as one line, `Head lift: …`, in place of the `Head lift in the model` term and its value, so the map and the 3D view say the same words.
- **The tooltip says "Head lift:"**, no longer "Head lift in the model:", as the spec's sentences have it.

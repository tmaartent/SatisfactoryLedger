# Step 169 · The Pipe design tab: design risks by kind

Ticket #206, the tracer bullet of the spec *The Pipe design tab: design risks on the map* (#204). Branch `feat/206-pipe-design-tab`, on the integration branch `feat/pipe-design-tab`, which brought in the glossary term *Unconnected Network*.

## What was built

- **A design risk's position is required.** Its piece is always a built pipe, pump, valve or fluid buffer, which the save places; a piece without a place throws (`SnapshotDesignRisks.PositionOf`), a bug that fails loudly. The contract's `position` is a plain `$ref` to `DesignRiskPosition`, no longer `oneOf` with `null`.
- **A *Pipe design* tab** in the map page's sidebar, right after *Info*. It lists the design risks of the snapshot the map shows, and asks again when another snapshot is picked. A section per kind that folds open and shut (`<details>`), with the kind's title and count; inside, the Pipeline Manual's summary and pages, then a line per risk: its piece, linked to focus the map on it, the machines on its network ("Build_Blender_C ×2, Water Extractor", up to three names then "and N more", or "no machines"), and its numbers with their units, plus *comes last* / *shares evenly* for a secondary output.
- **Unconnected networks** are behind a switch, off by default. The counts and the "N shown." line count only what's listed.
- Only kinds with listed risks are shown, in the endpoint's order; #207 adds the empty and not-checked kinds, greyed, below them. Colours, per-kind checkboxes and markers are #208.
- **The contract's nullable enums say `null` once.** The real answer for Development.sav failed its own schema: `placement: null` matched both branches of `oneOf` (see .NET points). A document transformer drops `null` from every enum's own list; `ArrangementQuality` gets the same fix.
- **The page tests' recording** gains the design-risks answer for its Development snapshot, the real one the endpoint gives (two risks: a pump without power, a feed pipe below the input), so `npm run e2e` stays green. #209 re-records it all.

## How

- **Backend:** `DesignRiskResponse.Position` is non-nullable; `PositionOf` ends in a `throw` expression. Tests: `WorldDesignRiskApiTests` (every risk has a position; the contract says it's required; a placement's `null` once), `DesignRisksTests` (a placeless piece throws).
- **Web:** `design-risk-list.ts` holds the pure parts: which risks are listed, grouping by kind, the machine summary, a number's text, the placement's words. `MapPage` adds a `designRisks` resource on the snapshot's params (like the others), a `showUnconnected` signal and two `computed`s; the piece's name comes from the world map already loaded (`conveyors` for pipes, `logistics` for pumps, valves, junctions and buffers).
- **Files:** `src/Modules/World/SatisfactoryLedger.World/DesignRisks/{DesignRiskResponse,SnapshotDesignRisks}.cs`, `src/SatisfactoryLedger.Api/Program.cs`, `api/openapi.json`, `web/src/app/world/map/{design-risk-list.ts,map-page.ts,map-page.html,map-page.scss,map-page.spec.ts}`, `web/e2e/fixtures/api.json`, the two test files above.

## Technical choices to overrule

- **The piece is named from the world map**, not from a new `className` on the contract: the ticket agreed the contract's change (the position), and the map page has the world map anyway. Until the world map loads, or for a piece it doesn't hold, the line shows the piece's id.
- **The tab's order is -0.5**, between *Info* (-1) and *Factories* (0); the prototype's 0.05 would have put it after *Factories*.
- **"N shown."** with N the risks listed (after the unconnected switch), in the intro line "What the Pipeline Manual says will fail. N shown."; #208 adds the sentence about ticking a kind.
- **The switch's wording** is the prototype's: "Show unconnected networks (no machine on them yet)".
- **Numbers read `name: value unit`**, one decimal at most ("above the lowest other source: 1.5 m"), joined with " · ".
- **The machine summary** orders by count, most first, and names three before "and N more", as the prototype did.
- **The nullable-enum fix** is a document transformer for the whole contract, not only design risks: the same defect sat in `ArrangementQuality`. It narrows the generated TypeScript enum types by `null`; every property that may be null still says so.
- **The recorded answer** is the endpoint's real one for Development.sav, taken through a throwaway integration test (not committed), not a hand-made body.

## Review

Not yet reviewed.

## Design

- **The module that owns the concept:** the World module's design risks (`SatisfactoryLedger.World/DesignRisks`) for the endpoint; on the web, the map page, with the listing rules in `design-risk-list.ts` beside `node-filter.ts`, its twin for the resource nodes.
- **The interface changes:** `DesignRiskResponse.position` becomes required, as the ticket agreed; `SecondaryOutputPlacement` and `ArrangementQuality` lose the `null` that the property's `oneOf` already says.
- **Deletion test:** delete `design-risk-list.ts` and its filtering, grouping and wording spread into the component and the template, which already holds six tabs; it earns its place and #207/#208 add to it. The document transformer: delete it and a real answer fails its own contract again.

## .NET points

| .NET / C# | Java / Spring | TypeScript / Angular |
|---|---|---|
| **A `throw` expression ends `PositionOf`:** `at is { } ? new DesignRiskPosition(…) : throw new InvalidOperationException(…)`, so the method stays one expression and its return type non-nullable. | `Optional.map(…).orElseThrow(…)`; a ternary can't throw. | A `throw` must be a statement; a helper `fail()` returning `never` stands in. |
| **Non-nullable reference type on the record (`DesignRiskPosition` without `?`)** is what makes the generated schema required: ASP.NET Core reads the nullability annotations. | Springdoc needs `@Schema(requiredMode = REQUIRED)` or `@NotNull`. | The generated interface reads `position: DesignRiskPosition` instead of `null \| …`, so the page needs no check. |
| **`AddOpenApi(options => options.AddDocumentTransformer(...))`** changes the finished OpenAPI document, here dropping `null` from enum lists. | An `OpenApiCustomizer` bean in springdoc. | — |
| **`resource({ params, loader })`** in Angular reloads by itself when the snapshot id changes, so the tab follows the snapshot without any code of its own. | No server-side twin; nearest is a Reactor `switchMap` from a stream of ids to a `Mono` of the answer. | Like React Query's `useQuery` keyed on the id. |

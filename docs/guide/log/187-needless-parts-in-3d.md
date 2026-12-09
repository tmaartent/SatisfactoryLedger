# Step 187 · Needless parts in the 3D view

Ticket #238 of spec #235, branch `feat/238-needless-parts-in-3d` off `feat/needless-parts`. The 3D view's Pipe design tab (area page and factory page) gets the **Needless parts** section below the design risks, built on the shared web code of step 185.

## What was built

- **`PipeDesignTab`** takes a new input `needlessParts`; its `unticked` and `focused` models widen to `PipeDesignKind` and `PipeDesignPart`. One `<ng-template #section>` stamps out both sections (chips with checkbox, advice, list, nothing-found line, not-checked reasons), as the map page's `#kindGroup` does; the new section has its own heading, one line of text and "No needless parts stand here."
- **Area page:** `needlessPartsHere` filters the answer's `needlessParts` by the area, through `partsStandingIn` (was `risksStandingIn`, now generic). The lit parts are the design risks and needless parts together, minus the unticked kinds; `designRiskHighlights` takes `PipeDesignPart[]` and colours from `pipeDesignLooks`, so the needless kind gets its blue-grey `#90a4ae`, x-ray, with a marker. A click frames the piece through the existing `focusedRisk` path: no selection, no switch to *Info*.
- **The factory tile** still counts `risksHere()` only (BR-A25 / story 24).

## Tests

- **Spec** (`area-model.spec.ts`): a needless part is held by the same area rule.
- **Journey** (`pipe-design-3d.spec.ts`): Development has no needless pump, so two journeys use a `page.route` variant of the recorded answer (`withANeedlessPump`). On the area page: heading, one chip with its colour and count, the design risk's chip unchanged, the lit pixels in `#90a4ae` rise, the advice and *room left without it: 8 m*, unticking and ticking, a click turns the camera (brighter pixels) with the tab still open, *Info* clears. On the factory page: the tile reads *0 design risks* while the needless part is listed. Screenshot `needless-parts-in-3d`, the one view that looks new. The existing journeys scope their `.nothing-found` and `.not-checked` lookups to `.design-risks`.

## .NET / Angular points

Only web work. The generic `partsStandingIn` and the widened models are in the primer (Frontend table); the `let-` variable being `any` was already there (step 185).

## Design

The module that owns the concept is `design-risks/design-risk-list.ts` with `PipeDesignTab`; the tab's interface widens by one input and two model types, and the area page adds no new highlighting code. Deletion test: deleting `needlessPartsHere` leaves the section empty; deleting the shared `section` template puts a second copy of the chip markup back.

## Technical choices to overrule

- **Same highlight path:** needless parts share `focusedRisk`, `untickedRisks` and `DesignRiskHighlights` with the design risks, so there is one focused piece at a time across both sections.
- **The test pump is the recorded water extractor** (a building standing in the area), not a pump: the answer is faked, and any piece in the area lights up.
- **Two sections in one component** rather than a second component: the template is stamped from one `<ng-template>`.

**Files:** `web/src/app/world/design-risks/{pipe-design-tab.ts,pipe-design-tab.html}`; `web/src/app/world/area/{area-model.ts,area-model.spec.ts,area-page.ts,area-page.html,design-risk-highlights.ts}`; `web/e2e/pipe-design-3d.spec.ts`; `docs/guide/primer.md`; this log.

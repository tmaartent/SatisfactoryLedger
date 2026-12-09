# Step 192 · Review fixes for one kind of design risk

The code review of spec #242's integration branch (`feat/one-kind-of-design-risk`, tickets #243 and #244) found five things. This step fixes them on `fix/242-review-fixes`. Nothing changes in behaviour.

## What changed, per finding

- **`NeedlessPartsOf` is now `PumpsThatDoNothing`** (`World.Domain/Pipes/DesignRisks.cs`). Story 18 asks for no "needless" types or tables in the code. The new name says what the method finds: pumps on a gas line and pumps that lift nothing, which in the glossary's words do nothing where they're built.
- **One private record, `RiskFound(Piece, Kind, Numbers, Placement = null)`, replaces the four-field tuple** that `SecondaryOutputRisks`, `PumpsThatDoNothing` and `Find` passed along. Its `Placement` defaults to `null`, so the kinds that have no placement leave it out, and the `(SecondaryOutputPlacement?)null` cast is gone. `RisksOf` still gives `(Kind, Numbers)`, and `Find` adds the part's id.
- **The page computes `designRiskListing` once.** The page owns it, because the area view already needed it for the factory tile and the lit parts, and the map for its markers. `PipeDesignTab` used to take `report` and `risks` and compute the listing a second time. It now takes `kinds` and `listing`: still two inputs, and no copy. The map no longer passes `report` and `report.risks` side by side. It passes `report.kinds` and its `riskListing()`, and the area view passes its `riskListing()` the same way. In the area view, `risksHere` and `risksListed` became one `riskListing`.
- **`partsStandingIn` / `partInCentimetres` are now `risksStandingIn` / `riskInCentimetres`** (`area/area-model.ts`), since they take design risks.
- **The map journey unticks *A pump that lifts nothing*** (`web/e2e/pipe-design.spec.ts`, the marker test): its marker leaves the map (63 of 64), then comes back when ticked again. This is ticket #244's criterion that a needless kind's tick box works like any other. No new screenshot.

## The flaky axe sweep (not this branch)

`check.sh all` on the integration branch once failed `[tablet] sweep.spec.ts` "the world map › has nothing axe finds against WCAG A and AA" with `label-content-name-mismatch`, 10 nodes. All 10 are icon buttons: the area-select FAB, the menu trigger, the import button and the sidebar rail buttons. Each has an `aria-label` and a `<mat-icon>` ligature as its text. Blocking the Material Symbols stylesheet reproduces the same 10 nodes. Without the font, axe reads "highlight_alt" as visible text that differs from "Select an area". All these buttons are older than spec #242, so the cause is a race with the icon font loading from Google Fonts, not this branch. The axe test now waits until a Material Symbols font face is `loaded` before it runs.

Leaving as decided: the kind texts in World.Domain (the owner's decision) and `partsLinkToPlace`.

## Design

`World.Domain/Pipes/DesignRisks` keeps its interface; `RiskFound` is private. `design-risk-list.ts` still owns listing, and `PipeDesignTab`'s interface changes from `report` + `risks` to `kinds` + `listing`. Deletion test for `RiskFound`: without it the tuple and its null padding come back in three places.

## .NET and Angular points

- **A positional record with a default parameter** (`SecondaryOutputPlacement? Placement = null`) is a constructor with an optional argument. A Java record has no default component values, so you'd write a second constructor.
- **`document.fonts`** is the browser's `FontFaceSet`. Each face's `status` says whether it has loaded, which is how a test waits for an icon font.

# Step 162 · No comments: the arrangement pages

Ticket #144 of spec #134 (no comments, ADR-0036). The web folder of the optimal arrangement, `web/src/app/world/arrangement`, with its specs, its templates and its stylesheets, holds no comment any more. Its 14 files are off `comment-allowlist.txt`, so the ESLint `local/no-comments` rule now checks them too. Branch `refactor/no-comments-144`.

## What changed

- **Comments out,** some 700 lines over 15 files: `/** … */` summaries, `//` notes, the `<!-- … -->` blocks in `arrangement-page.html` and the `//` lines in the two `.scss` files. The dates and "asked …" notes they held are in the step logs that built the page (steps 85 to 108).
- **Names that took over from a comment:**

  | Where | Was | Now |
  |---|---|---|
  | `arrangement-model.ts` | `undefinedColour`, `first` | `undefinedFactoryColour`, `firstMergedBuilding` |
  | `arrangement-model.ts`, `levelShown` | parameters `levels`, `own`, `belt` | `picked`, `pieceLevels`, `beltRunLevels` |
  | `arrangement-model.ts` | `rampMetres`, `LabelledLine`, `half` | `rampLengthMetres`, `ShortestLabelledLineCentimetres`, `halfFoundationCentimetres` |
  | `arrangement-page.ts` | `LeastZoom`, `SmallestArea` | `LeastZoomWithoutMapArt`, `SmallestAreaSideCentimetres` |
  | `arrangement-page.ts` | `resized`, `lengths`, `[r, d]` | `followsTheMapFramesSize`, `lengthsCentimetres`, `[mergerHalfSide, splitterHalfDiagonal]` |
  | `arrangement-page.ts` | `{ opacity: 0, weight: 10 }`, `together: null` | `invisibleWidePointingTarget`, `together: serverDefault` |
  | `belt-floor-3d.ts` | `beltWidth`, `beltThickness`, `pipeRadius`, `userData['belt']` | `…Metres` each, `userData['pointedBeforeFactories']` |
  | `belt-floor.ts` | `own`, `belts`, `faded` | `pieceLevels`, `beltRunLevels`, `fadedForFactoriesPicked` |
  | `run-settings.ts` | the `8` of a foundation | `foundationSideMetres` |
  | `arrangement-page.scss` | `112px`, `127px`, `z-index: 1001` | `$shell-toolbar-and-padding`, `$phone-shell-toolbar-padding-and-tab-bar`, `$above-leaflet-panes-and-controls` |
  | the specs | `nothing`, `art`, `world`, `rubber`, `footprints`, `entry`, the stub `ResizeObserver` | `canvasContextThatDrawsNothing`, `mapArtInTwoTiles`, `worldWithRubbersMachine`, `whatSuppliesRubber`, `smelterTenMetresByTwo`, `entryTwelveMetresUp`, `ResizeObserverThatNeverCallsBack` |

- **The rule reference:** BR-O2 (the belt floor below the factories) was on three comments in `arrangement-page.ts`. It is in the `describe` titles of `belt-floor.spec.ts` and of the ceiling test in `run-settings.spec.ts` now. BR-O2 was not on `untested-rules.txt`, so that list is unchanged.
- **Nothing reached the API contract or the database:** every rename is local to the web folder, so no migration and no client regeneration. `serverDefault` is `null`, sent as before.
- **One directive kept:** the `eslint-disable-next-line` in `arrangement-page.spec.ts`, without the text after it.

Checked: `npm run lint`, `npm run typecheck`, the folder's five specs (157 tests) and `npm test`.

## Technical choices to overrule

- **SCSS variables for the stylesheet's numbers.** A comment in a stylesheet is the same kind of comment; the three numbers it explained got names, the rest of the notes went.
- **The template's notes went without a replacement:** they told why a layout was chosen and when it was asked; the element and class names (`progress`, `floor-3d`, `hint-3d`, `touch`) already say what they are.

## Design

- **The module that owns the concept:** the arrangement page folder; no interface outside it changes.
- **Deletion test:** each new constant names one fact the comment used to state; inlined again, the fact would need its comment back.

## Angular / TypeScript points

| Angular / TS | Java / Spring |
|---|---|
| **SCSS `$variables` are compile-time:** `calc(100dvh - #{$shell-toolbar-and-padding})` interpolates the value into the CSS, nothing is left of the name at run time. CSS custom properties (`--scene`) are the run-time kind. | Like a `static final` constant folded in by `javac`, against a property read from the environment at run time. |
| **A named class expression in a stub** (`class ResizeObserverThatNeverCallsBack { … }` passed to `vi.stubGlobal`) names the stand-in where the comment did. | A named inner class instead of an anonymous one. |

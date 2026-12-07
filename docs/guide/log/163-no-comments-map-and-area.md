# Step 163 · No comments: the map and area pages

Ticket #145 of spec #134 (no comments, ADR-0036). The web folders `world/map` and `world/area`, with their specs, templates and stylesheets, hold no comment any more. Their 35 files are off `comment-allowlist.txt`. Branch `refactor/no-comments-145`.

## What changed

- **Comments out,** about 450 over 39 files (TS, HTML and SCSS). Most repeated the code or the "asked on" history the step logs already keep.
- **No rename reached the contract or the database.** Every rename stays inside the web app.
- **Names that took over from a comment:**

  | Where | Was | Now |
  |---|---|---|
  | `map/remove-map.ts` | `removeMap` | `map/leaflet-zoom-timer-workaround.ts`, `removeMapWorkingAroundLeafletZoomTimer` |
  | `AreaPage` | `choosable` (private) | `choosableAsFactoryMachine`, exported from `area/selection.ts` |
  | `AreaDrag` / `AreaSelection` | `minimum` | `minimumSideCentimetres` |
  | `MapPage` | `MinZoom`, `SmallestArea` | `MinZoomWithoutMapPicture`, `SmallestAreaSideCentimetres` |
  | `MapPage` | `generators`, `drawOthers` | `generatorFindings`, `drawLogisticsAndConsumers` |
  | `MapPage` | `fitting`, `lastFit`, `flow` | `zoomStartedByThePage`, `lastZoomedTo`, `modelFlow` |
  | `AreaPage` | `factoryMargin`, `FadedOpacity` | `factoryViewMarginCentimetres`, `UnconnectedToFactoryOpacity` |
  | `hold-to-extent.ts` | `Holdable`, `extent`, the size check | `HoldableLeafletMap`, `mapPictureExtent`, `laidOut` |
  | `hidden-nodes.ts` | `Key`, an empty `catch` | `StorageKey`, `keptForThisVisitOnlyWhenStorageIsBlocked` |
  | `visible-part.ts` | `least` | `leastPixelsToCentreIn` |
  | `area-model.ts` | `FlatFootprintHeight`, `half` | `FootprintHeightWithoutVolumes`, `monotoneChainHalfHull` |
  | `map-model.ts` | `reach` | `widenedToFurthestBuilding` |
  | `map-page.spec.ts` | the jsdom stand-ins | `canvasContextThatDoesNothingInJsdom`, `ResizeObserverThatNeverCallsBackInJsdom` |

- **Leaflet's zoom timer workaround** has a name that says so, a primer entry, and a spec that reproduces the bug: with `L.Browser.any3d` forced on and fake timers, a map removed mid-zoom throws `'_leaflet_pos'` on a plain `remove()` (checked), and nothing with the workaround.
- **Rule references moved to tests.** Rules named in a `describe` title now:

  | Rule | Spec, describe |
  |---|---|
  | BR-A6, BR-A22 | `map-model.spec.ts` "what flows through a pipe in the model", "a pipe's head lift in the model"; `map-page.spec.ts` "a pipe in the model" (new) |
  | BR-A11 | `map-page.spec.ts` "a held-back machine's tooltip" |
  | BR-A12, BR-A22 | `area-model.spec.ts` "the colour of a belt, lift or pipe in 3D" |
  | BR-A15 | `map-page.spec.ts` "a generator burning a known fuel" (new) |
  | BR-A16 | `map-model.spec.ts` and `map-page.spec.ts`, the drone port |
  | BR-W2 | `selection.spec.ts` "selecting machines for a factory", with "what can be chosen as one of its machines" (new) |
  | BR-W5 | `factory-outlines.spec.ts` "the machines that cannot be chosen", "the owner of a machine" |
  | BR-W8 | `map-page.spec.ts` "the buildings belts end in" (new) |
  | BR-W9 | `map-page.spec.ts` "a resource node's pin, coloured by its purity" |

  BR-A15 is off `untested-rules.txt`. Each new map page test was checked red by breaking the code it covers.
- **A test for a comment's warning:** `mapExtent` folds with `reduce`, because `Math.min(...points)` throws on a large world. The spec "reaches past a large world's belts" passes 300,000 curve points.

## Design

- **The module that owns the concept:** the map and area pages own their names. The one interface change: `choosableAsFactoryMachine` leaves `AreaPage` for `area/selection.ts`, beside the other rules of choosing machines, so a test can reach it without three.js. `AreaDrag`'s option `minimum` is now `minimumSideCentimetres`, which the arrangement page passes too.
- **Deletion test:** the new test seams are existing pure modules, and the one new helper (`keptForThisVisitOnlyWhenStorageIsBlocked`) only names what the empty `catch` did. Inlined again, its name would need the comment back.

## TypeScript points

- **Module augmentation** (`declare module 'leaflet' { interface Map { _animatingZoom: boolean } }`) adds a field to a library's type, as `building-outline.ts` does for `_pxBounds`. Java has no counterpart; a subclass or reflection would do it there.
- **`Object.assign(L.Browser, { any3d: true })`** sets a property the typings mark `readonly`: the readonly is a compile-time promise only. The spec puts the old value back after each test.
- **A type predicate on a generic** (`<B extends { kind: string }>(b: B | null | undefined): b is B`) narrows the caller's own type, so `AreaPage` keeps its private `AreaBuilding` type and the test passes plain objects.

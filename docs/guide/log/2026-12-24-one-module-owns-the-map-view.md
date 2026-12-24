# One module owns the map's view

Issue #453, card 2 of the architecture review of 2026-12-24. It takes over card 7 of 2026-12-22 and the shortcut of `2026-12-24-open-map-on-everything.md`. Nothing visible changes.

## What was built

- **`mapView`** (`web/src/app/world/map/map-view.ts`) owns what the map shows. The page gives it three asks, each a signal of a view (bounds, margin, greatest zoom) or none: **the link** (`?focus=` a building), **a highlight** (a factory or a count picked, or the `factory` link) and **everything in the world** (the resource nodes on the map without a snapshot). The rails and the vehicles call `view.highlight(bounds, margin, maxZoom)` when a risk or a route is picked. `attach(map)` hands it the Leaflet map.
- **The opening view's rule, written down** (the order today's effects gave):
  1. Asks that change at the same moment: **the link beats a highlight, a highlight beats everything in the world.**
  2. A later ask is shown: the last one asked wins. So the factories arriving after the world show the linked factory, and a factory picked by hand after a `focus` link is shown.
  3. **Everything in the world is shown once, and never after something else was shown.**
  4. The last view is shown again, clear of the sidebar, when the part of the map that is seen changes, until the map is dragged or zoomed by hand or the highlight is let go.
- **The map page** (`map/map-page.ts`) lost `fitted`, `lastZoomedTo`, `zoomStartedByThePage`, `fitVisible`, `coveredSides`, `endAFlingWithItsMoveendBeforeThePageZooms`, `fitAgain` and the three effects whose order decided. It now says what each ask is (`linkedBuildable`, `highlightedView`, `everythingInTheWorld`) as `computed`s, and keeps two effects that only draw: the rings round a count picked and the mark on the linked building.
- **The rails and vehicles** (`rails/rails-on-the-map.ts`, `vehicles/vehicles-on-the-map.ts`) take `Pick<MapView, 'highlight'>` instead of a `FitVisible` callback; the type `FitVisible` is gone from `route-on-the-map.ts`.
- **Tests:** `map/map-view.spec.ts` tests the rule on the module with a stand-in map, without `MapPage`: the link or a highlight beating everything at once, the factories arriving after the world, everything only once, a tall screen whose sheet covers the lower part, the seen part changing, a drag or a hand zoom letting go, the highlight let go, a fling ended first, and a view asked during a zoom shown when it ends. The rails' and vehicles' specs now pass `{ highlight }`; no test moved, since `map-page.spec.ts` had no view test.

## Framework points

No .NET in this step. **Angular runs effects in the order they were made**, field initializers before the constructor; three effects that each fit the map made that order the rule. One effect that reads all three asks, and remembers their last values in a plain field, decides by what changed instead. Spring's closest: one listener for every event that decides, instead of listeners ranked by `@Order`. In the primer under Frontend.

## Design

- **`map-view.ts` owns the map's view.** Its interface: `mapView({ link, highlight, everything, seen, size })` returning `highlight(...)` and `attach(map)`. It hides who started a zoom, the sides the sidebar covers, ending a fling (`_stop`), waiting out a running zoom (`_animatingZoom`), showing the view again when the seen part changes, and which ask wins.
- **`ViewableMap`** names the six members of Leaflet's map the module uses, so a test hands it a stand-in; `L.Map` fits it through the declarations in `leaflet-zoom-timer-workaround.ts`.
- **Deletion test:** without it the page's effects fit the map again in an order nobody wrote down, and the rails and vehicles reach into the page through a callback.

## Shortcuts

- **Holding to the map picture stays outside** (`holdToExtent`, on the page's `resize`). Its zoom without animation (`efb0fc4`) is a zoom the page didn't start, so it lets go of the view, as before. The deep version moves the hold into `mapView` too, so the opening view and the least zoom are worked out together; carded for #459, since the ticket didn't name it and the tall-screen journeys pass.
- **`removeMapWorkingAroundLeafletZoomTimer`** still touches `_animatingZoom` from the page when the map is destroyed; it belongs with the map's life, not its view.

## Technical choices to overrule

- **Small differences from today's order, each a case the old order got by accident:**
  - **Everything in the world is remembered** like any other view, so a sidebar opening after the opening view fits everything again in the part still seen. Before, the highlight's effect, run right after, cleared it (unless the map was made after the world arrived).
  - **A highlight ready before the map was made** is shown when the map is attached; before, only the world and the link were.
  - **The page's rails and vehicles count as a highlight**, shown at once, as before.
- **`highlight` is the one method the families get** (`Pick<MapView, 'highlight'>`), with the same arguments as `FitVisible` had, so their specs only changed how the stand-in is passed.
- **The size of the map comes in as a function** (`size`), so the module doesn't hold the page's element.

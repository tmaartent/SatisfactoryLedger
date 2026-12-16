# 2026-12-16 · The map fits again when its shown part changes size

#325, on PR #315's branch. The owner chose to fix the app: the map's last fit (a picked risk, a chosen train, highlighted buildings) is now redone whenever the part of the map that shows changes size, not only when the sidebar's `collapsed` or `sheet` signal changes. Working on it found the flaky test's real cause elsewhere: Leaflet dropped the fit.

## What was built

- **The map fits again on any resize of its shown part** (`web/src/app/world/map/map-page.ts`): the shown part is the map's frame less what the sidebar covers (`coveredBySidebar`). On a phone the sheet lies over the map, so the frame itself doesn't change size when the sheet's content grows. A `ResizeObserver` now watches three boxes: the map's frame, `app-sidebar` and its open `.tab`. Any of them changing size calls `fitAgain`: Leaflet learns its size, and the last fit is redone. After the user's own zoom or pan, nothing is refitted (`lastZoomedTo` is null), as before. The observer is disconnected on destroy.
- **The sidebar effect is gone, as a separate step.** It's now the effect that observes the boxes again (`afterRenderEffect`) when the sidebar's tabs, open tab, collapsed or sheet change, because the sidebar and its tab come and go. Observing a box reports its size at once, so the effect still fits again on those signals.
- **The flake's real cause: a fit Leaflet dropped.** The *Train doesn't fit in a passing lane* risk's bounds are a horizontal line, so the strip's height never limited that zoom. The trace shows the risk's fit issued while an earlier zoom was still animating (`_animatingZoom`), and Leaflet ignores a new view then. The map stayed at the earlier zoom (62 px). `fitVisible` now waits for that zoom's `moveend` and fits then.
- **A fit forgotten after a fling.** A new fit stops a pan still under way (a fling). That ends the pan with a `moveend`, which cleared `zoomStartedByThePage` before Leaflet started the fit's zoom, a frame later. The page then took its own zoom for the user's and forgot the fit. `fitVisible` now stops the pan before it claims the zoom.
- **Page test** (`web/e2e/rails.spec.ts`, the Trains journey): on a phone, after the chosen train's route is fitted, the sheet is lowered the way shrinking content would lower it, without its signals changing. The route must then sit centred in the part of the map now shown (within 4 px). Red without observing the sidebar (99–126 px off), green with it. The repeat run that failed about 1 in 12 times (`--repeat-each=24`, iPhone) passed 24/24 four times and 48/48 once; one more run had a single timeout.
- **Primer:** `afterRenderEffect` (Frontend).

## Design

All of this stays in `MapPage`, the one owner of the map's view. Its interface doesn't change. Nothing new to delete: the observer replaces the old one (which only invalidated the size), and the old sidebar effect became the effect that keeps the observer's boxes current.

**The arrangement page** (`world/arrangement/arrangement-page.ts`) has a `ResizeObserver` that only invalidates the size, and no last fit to redo. It closes the sidebar where it would cover the map (`closeWhereItCovers`) and fits with a fixed padding. So it isn't the same pattern, and it's left as it is.

## .NET notes

None: a web-only step. The Angular point (`afterRenderEffect` against `effect`) is in the primer.

## Technical choices to overrule

- **Observe the sidebar's boxes, not only the map's frame.** On a phone the sheet overlays the map, so a `ResizeObserver` on the frame alone never fires when the sheet grows (the test shows it).
- **Observe again on every sidebar signal** with `afterRenderEffect` (the DOM is updated by then), rather than a `MutationObserver` on the sidebar, or one more `setTimeout`.
- **Two Leaflet internals:** `_animatingZoom` was already declared in `leaflet-zoom-timer-workaround.ts`. `_stop()` is declared there now. The public `stop()` also calls `setZoom`, which fires a `moveend` and made the deferred fit re-enter itself (a stack overflow in the repeat run).
- **Wait for `moveend`, not `zoomend`:** the zoom's `moveend` comes after its `zoomend` and clears `zoomStartedByThePage`. Fitting on `zoomend` would have the new fit's zoom taken for the user's.
- **The test asserts the route is centred, not larger:** on Android the route is already at the fit's highest zoom, so it can't grow. Its centre must still move with the shown part.

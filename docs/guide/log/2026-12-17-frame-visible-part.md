# Framing into the seen part of the 3D view (PR #369, spec #357)

**Goal:** fix a bug the owner found on a phone: the 3D view wasn't centred, with a lot of black at the top. On a phone the tab sheet lies over the lower part of the canvas, and the canvas runs on below the window, but framing centred what it framed in the whole canvas, so a chosen risk (and the area itself) sat at the bottom edge of what could be seen, or under the sheet. Branch `fix/357-frame-visible-part`, from `feat/357-rails-in-3d`.

## What was built

- **`Stage.frame` takes the seen part** (`web/src/app/world/stage/stage.ts`): an optional box in the canvas's pixels, defaulting to the whole canvas. What it frames lands in the middle of that box and is sized to it as it would be to a whole screen of that size: the `distance` callback gets the box's width-to-height ratio, and the distance grows by the canvas height over the box height.
- **`Stage.lookInto(seen)`** moves the middle of the view into a new seen part without moving the camera: what was framed keeps its size on screen and its place in the world.
- **How:** a view offset on the camera (`PerspectiveCamera.setViewOffset`). The camera's projection is shifted so its middle, where it looks and what the view turns around, falls on the middle of the seen part. Pressing, hit-testing and `onScreen` all go through the projection, so they follow with no change. With nothing covered the offset is cleared: desktop and tablet with the tab beside the view draw as before. A resize keeps the shift.
- **The area page** (`web/src/app/world/area/area-page.ts`): `frameBox` (the area on load, a chosen rail design risk or train risk, See in 3D, a focused pipe part) passes `seenBox`, the part the toolbar, the window edge and the sidebar leave. A `ResizeObserver` on `app-sidebar` (fixed to the bottom on a phone, its height following the sheet) calls `lookInto` with the seen part again when the sheet opens, folds, goes full or changes tab.
- **Tests:** `stage.spec.ts` (Vitest, fake renderer): the middle of the seen part, the size as on a screen of that size, a resize, a press in the middle of the seen part, and `lookInto`. The journey `web/e2e/rails-3d.spec.ts` asserts on a phone that the chosen risk's lit pixels sit around the middle of the seen part, for a chosen train risk and for See in 3D.

## .NET points

None: a web-only step. The web point:

- **The sheet's signals say when it changed, not when it's laid out.** A first version recentred from an `afterRenderEffect` on the sidebar's `collapsed`, `sheet` and open tab. Alone it passed; in the full e2e run, on both phones, it measured the sheet before it reached its new height, and nothing measured again. A `ResizeObserver` fires after layout, each time the sidebar's box changes, like a listener on the outcome rather than on the command that asked for it (Spring: reacting to `AFTER_COMMIT`, not to the call that began the transaction).

## Design

- **Module:** `Stage` (`world/stage`) owns the camera and now owns where on the canvas the view's middle is. Its interface widens by one optional parameter of `frame` and one method, `lookInto`; both hide the view offset, the distance scaling and the resize. The area page only says which part is seen; `seenBox` already answered that for the risk card and the box-drawing choices.
- `ScreenBox` (`world/map/visible-part.ts`) is the type of the seen part; `SeenBox` in `world/area/selection.ts` has the same shape and is passed in as is.

## Shortcuts

- **`SeenBox` and `ScreenBox` are one shape twice** (`world/area/selection.ts`, `world/map/visible-part.ts`). Deep version: one type for a box on screen, used by the card placement, the box choices and the stage. Not now: a rename across the area page outside this bug.
- **The seen part is read from the DOM in the page** (`seenBox`, area page), and the page watches the sidebar's element for changes. Deep version: the sidebar module answers what it covers as a signal. Not now: the map page reads it the same way (`coveredBySidebar`).

## Technical choices to overrule

- **A camera view offset rather than moving the camera's target.** The view turns around the middle of the seen part, not around a point below it, and presses need no change.
- **A sheet change recentres but doesn't reframe.** Opening, folding or a full sheet moves the view's middle to the middle of the new seen part (a shift, as a map pans), keeping the zoom and the angle the owner turned to. Only a framing (load, a chosen risk, See in 3D, a focused pipe part) sizes to the seen part. A view framed under an open sheet thus shows small once the sheet folds.
- **A seen part with nothing left** (no width or height) frames into the whole canvas. `coveredBySidebar` already treats less than 120 px left as nothing covered.
- **A `ResizeObserver` on the sidebar, not the sidebar's signals,** triggers the recentring (see the web point above).
- **The e2e assertion** polls until the risk's middle settles (the risk's own framing can land after the area's under load) and allows the risk's middle within 20 % of the seen part's height and width from its middle, on phones only (on tablet the tab may cover from the side; the assertion's seen part only cuts from below).

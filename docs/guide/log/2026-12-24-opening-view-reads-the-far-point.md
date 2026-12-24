# The opening-view journey reads the pointer at the far point

Test-only. `e2e/opening-view.spec.ts` failed twice under load, once on phone-android after #453 and once on tablet before it. In the failing run the empty world opened at 29.7 px/m instead of 0.125.

**Why it was the test:** the map can't show more than 8 px/m (`maxZoom: 3`, one map unit a metre). And 29.7 is exactly 0.6 × 396 px (the map's width on phone-android) ÷ 8 m, where 8 m is one pixel at the whole-world zoom. So `openingView` took the pointer's reading at *near + 1 px* as its reading at the far point. Its retry only asked for the far reading to lie right of and below the near one, and the reading one pixel on already did.

**What changed:** `placeUnder` can wait until the readout differs from earlier readings. `openingView` reads near and near + 1 px, then waits at the far point until the readout says neither. It passed twice on each device that runs it.

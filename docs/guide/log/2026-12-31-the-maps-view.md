# The map's view, for the map's whole life

**Kind:** fix

Card 2 of the architecture review of 2026-12-31. Its four likely bugs and the less certain one all reproduced with a failing test, and are fixed. Two more turned up on the way.

## What was built

- **The map moves only for something new.** It no longer jumps back to a factory when the analysis finishes.
- **A linked building keeps the view.** A factory in the same link only lights up, whichever is found first.
- **Once the player has dragged or zoomed,** what was still being looked for no longer moves the map. Choosing something, or clicking a link again, still does.
- **A train, vehicle or drone chosen before the world is there** keeps the view.
- **A link to a building beyond the map picture** opens on that building.
- **The map opens right on its place with a map picture too.** It was about 40 pixels off on a wide screen; found while testing, not in the review.
- **Leaving the map while it moves** throws no error in the console any more, on the arrangement page either, and a view that waits for a zoom to end no longer moves a map that is gone.

`/code-review` found a fault that the tests didn't: while Leaflet still panned back inside the map picture, `mapView` took its own zoom for the player's and dropped a factory that was still being looked for. It's reproduced on a real Leaflet map and fixed: a zoom is the map's own only in the frame in which it starts.

Files, in `web/src/app/world/map/`:

- `map-view.ts`: opens the map, holds it to its extent, decides what it shows and takes it down.
- `map-page.ts`: only says what is asked for and how far the map may go.
- `hold-to-extent.ts`: goes back inside the picture at once, without an animation.
- `leaflet-animations-workaround.ts` (was `leaflet-zoom-timer-workaround.ts`): also silences a pan Leaflet has lost track of.
- `web/e2e/opening-view.spec.ts`: a page test with the factories and the analysis held back.

## Points worth noticing

No .NET this time. In the primer:

- **A request has an identity of its own.** `mapView` compared the views it was given, and a `computed` makes a new object each time it runs, so "worked out again" looked like "asked again". Like comparing Java objects with `==` where an id was meant.
- **Leaflet can run two pans at once** and stop only one of them.

## Design

`mapView` owns the concept. Its interface widens by the extent and the least zoom; a link and a highlight now say *what* they ask for beside the view. In return the page no longer knows the order *hold, move, take down*, and keeps no map of its own. By the deletion test, that order and the rule of who may move the map would come back in the page.

`holdToExtent` and the removal stay modules of their own, because the arrangement page uses them too.

## Shortcuts

- **Panning with the arrow keys** doesn't count as the player moving the map: Leaflet gives it no event of its own. The deep version is `mapView` listening for the keys itself; it's narrow, and the owner decided on dragging and zooming.
- **A pinch in the very frame in which the map starts a zoom of its own** is taken for the map's.
- **The size jsdom's map gets in a test** is written out in several tests; a shared helper is the deep version.
- **The arrangement page moves its own map** in four places, by the owner's choice: the deep version is `mapView` there too, once that page changes.

## Technical choices to overrule

- **Both shared helpers changed,** though card 2 leaves the arrangement page out: the console error and the leftover pan come from them. That page now goes back inside the picture at once, where it glided.
- **One `fix:` commit for four of the behaviours** (jumping back, the late factory, the player's own move, a choice before the world): one mechanism fixes them all, and half of it wouldn't stand on its own.
- **A newer request goes before an older one,** and among those made together the link goes first. So a factory chosen while a linked building is still being looked for keeps the view.
- **A linked building that isn't in the snapshot** leaves the view to the factory of the same link.
- **The branch builds on the review's** (`docs/architecture-review-2026-12-31`), because it updates the review's status lines.

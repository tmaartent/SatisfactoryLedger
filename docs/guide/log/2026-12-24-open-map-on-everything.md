# The map opens on everything in the world

Issue #329. The map opened fitted to the machines only, so a world with only rails or vehicle paths opened on the whole world, and one with a few machines opened with its rails out of view.

## What was built

- **One rule for every world:** the map opens fitted to all buildings, conveyors, rails, train stations with their platforms, vehicle paths, truck stations and vehicles. Resource nodes don't count. A world that places nothing opens on the whole world.
- **`placesInTheWorld`** (`web/src/app/world/map/map-model.ts`) answers where everything stands, in map points. Buildings and conveyors come in centimetres, rails, paths and vehicles in metres; a curve's tangents are left out.
- **The map page** (`map-page.ts`) fits to those places once, in `openOnEverythingInTheWorld`, apart from drawing the machines. A link to a building and a highlighted factory still decide the view.
- **A tall screen:** there the map picture raises the least zoom, and Leaflet's `setMinZoom` zoomed in with an animation that undid the opening view. `holdToExtent` (`hold-to-extent.ts`) now zooms in at once.
- **Tests:** the places are tested in `map-model.spec.ts`. The new `web/e2e/opening-view.spec.ts` reads the view back through the pointer's coordinates in the legend, for the rail, truck, pipe and development worlds, an empty world, a link to a building and a highlighted factory, and on a tall screen with a map picture. It lists what should be in view itself, on purpose: it checks `placesInTheWorld` rather than repeating its answer.
- **Tidied tests:** the `rail-layer`, `tracks-before-blocks` and `vehicle-path-layer` shots now show the opening view or one step closer. `rails.spec.ts` and `vehicle-paths.spec.ts` no longer look for the tracks and paths first. One pick of a train stays, after the counts that the opening view now shows: switches only show close by, and the close-up of the platforms built turned round, at the edge of the rail world, needs a place whatever the opening view is.

## Framework points

No .NET in this step. In Angular, **effects run in the order they were made**, so the opening view is registered before the highlighted factory and the linked building, and those have the last word. It is like `@Order` on Spring listeners, but by position in the constructor.

## Design

- **`map-model.ts` owns where the world's things are on the map.** `placesInTheWorld` hides the two units and which parts of an answer are places.
- **Deletion test:** without it, the opening view and the drag limit would each list the kinds of things and convert the units.

## Shortcuts

- **The order of the effects decides who wins the view.** The deep version is one function that answers the opening view from the link, the highlight and the world. Carded for the next architecture review, since the order was already how the link and the highlight worked; the page test catches a change of order.

## Technical choices to overrule

- **The drag limit uses the same places** (`mapExtent`), so on the map and on the arrangement page it now also reaches rails, paths and vehicles outside the map art. Otherwise the map could open on something it can't be dragged to.
- **A curve counts by its points, not by the line drawn between them.** A bend can reach slightly past its points; the margin of 24 pixels around the fit is there for it.
- **The legend isn't avoided.** On a desktop it covers the lower left of the map, as before, so part of a wide or tall world opens behind it.

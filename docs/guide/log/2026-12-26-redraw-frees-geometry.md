# A redraw of the 3D view frees the shapes it replaces

Issue #427 asked whether redrawing an area's 3D view leaks geometry. It did: every redraw, such as after saving or deleting a factory, left the shapes of the drawing before on the graphics card until the page closed.

## The numbers

`renderer.info.memory.geometries` in the real page (desktop, the recorded area of 5 machines, 28 objects drawn), read by a throwaway Playwright probe that reloaded the factories 20 times and then changed the chosen machines 10 times:

| Moment | Before | After |
|---|---|---|
| Page loaded | 53 | 28 |
| 10 redraws | 333 | 28 |
| 20 redraws | 613 | 28 |
| 10 factory previews later | 621 | 29 |
| Defining stopped | 621 | 28 |

Before, each redraw left all 28 behind, so a larger area leaks more per redraw. The factory preview, which the issue didn't name, left its belts behind too.

## What was built

- **`emptyGroup`** (`web/src/app/world/stage/stage.ts`): lets go of the shapes in a group and takes them out of the scene. It can spare one shape that several objects share, such as the ball that marks a preview's handovers.
- **The area's 3D view** (`area-in-the-scene.ts`) empties its three layers through it: the area, the factory preview and the selected conveyor. The first two are the fix.
- **Closing the view** empties all three layers, and lets go of the ball. Before, it did so for the area only.
- **The rails, vehicles, vehicle boxes, routes and design risk highlights** already did both steps, each in its own copy. They use `emptyGroup` now, and behave as before.
- **The material caches stay as they are:** they are keyed by colour, so they don't grow with the redraws.

## .NET points worth noticing

No .NET in this step. A three.js geometry is like a Java `AutoCloseable` or a .NET `IDisposable` without `try`-with-resources or `using`: the garbage collector doesn't free what it holds on the graphics card, only `dispose()` does. The primer has a row on it.

## Design

- **`stage/stage.ts` owns it,** beside `disposeGeometry`: what the graphics card holds is the stage's concern. Its interface grows by one function; no drawing's interface changes.
- **Deletion test:** without `emptyGroup`, six drawings have to remember both steps, which is how the area's came to forget one.

## Shortcuts

- **Two drawings keep their own clean-up,** `lit-risk-in-the-scene.ts` and `arrangement/belt-floor-3d.ts`, because they let go of materials of their own in the same walk. A deeper `emptyGroup` would take those in as well; two different cases are too few to say what its interface should be.

## Technical choices to overrule

- **A shared shape is named by the caller,** as `emptyGroup`'s second argument, rather than marked on the shape itself.
- **The probe isn't kept.** It reached into the page through Angular's and three.js's debugging hooks. The unit tests check the same thing by listening for each shape's `dispose` event.

## Tests

`area-in-the-scene.spec.ts`: a redraw lets go of every shape it replaces, outlines included; a preview does too, but keeps the shared ball; closing the view lets go of everything drawn.

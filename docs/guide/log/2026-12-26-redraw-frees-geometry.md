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

- **`AreaDrawing.empty`** (`web/src/app/world/area/area-in-the-scene.ts`): lets go of the shapes in a layer and takes them out of the scene. The area, the factory preview and the selected conveyor are all emptied through it. It spares the ball that marks a preview's handovers, which every marker shares.
- **Closing the view** empties all three layers, and lets go of the ball. Before, it did so for the area only.
- **The material caches stay as they are:** they are keyed by colour, so they don't grow with the redraws.

## .NET points worth noticing

No .NET in this step. A three.js geometry is like a Java `AutoCloseable` or a .NET `IDisposable` without `try`-with-resources or `using`: the garbage collector doesn't free what it holds on the graphics card, only `dispose()` does. The primer has a row on it.

## Design

- **`AreaDrawing` owns its layers,** and its interface doesn't change.
- **Deletion test:** without `empty`, four places have to remember both steps and the shared ball, which is how two of them came to forget.

## Shortcuts

- **The same two steps in other drawings:** `rails-in-the-scene.ts`, `vehicles-in-the-scene.ts`, `route-drawing.ts`, `vehicle-boxes.ts` and `design-risk-highlights.ts` each let go of their shapes and then clear their group. The deep version is one function beside `disposeGeometry` in `stage/stage.ts`, which takes the group and the shapes to spare. Not now, because those drawings already let go of their shapes.

## Technical choices to overrule

- **The probe isn't kept.** It reached into the page through Angular's and three.js's debugging hooks. The unit tests check the same thing by listening for each shape's `dispose` event.

## Tests

`area-in-the-scene.spec.ts`: a redraw lets go of every shape it replaces, outlines included; a preview does too, but keeps the shared ball; closing the view lets go of everything drawn.

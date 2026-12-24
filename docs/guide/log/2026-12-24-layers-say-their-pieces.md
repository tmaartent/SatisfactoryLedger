# Each layer in the 3D view says what its pieces are

Ticket #450 of spec #449, card 1 of the [architecture review of 2026-12-24](../../architecture/reviews/2026-12-24.md), and the shortcut carded in [deepen saved places](2026-12-24-deepen-saved-places.md). Nothing visible changes.

## What was built

- **A layer's pieces** (`LayerPieces` in `area/layers-in-the-scene.ts`) now also give `names`, what can be pressed now, and `pressed`, what the pressed piece says, as data the page lays out.
  - The rails (`area/rails-in-the-scene.ts`) name *rail* and say `{ kind: 'rail piece', piece }`, the text `railPieceText` words. `RailsInTheScene.picked` is gone.
  - The vehicles (`area/vehicles-in-the-scene.ts`) name *vehicle path*, and *vehicle* only outside a factory's view, and say `{ kind: 'vehicle path', path }`. `VehiclesInTheScene.picked` is gone.
- **The layer module** (`layersInTheScene`) answers two more questions:
  - `pressed`: `'area'` when the area's building or belt is pressed, else the first layer's pressed piece in the list, else `null`.
  - `canBePressed`: the hint's sentence and the empty Info tab's, from the area's names and then each layer's. In the Info, neighbours that show the same thing share one clause: *a rail piece or a vehicle path to see what it is*.
- **The area** (`area/area-in-the-scene.ts`) names its own pieces: a building, and a belt, pipe or lift.
- **The area page's template** (`area/area-page.html`) shows `layers.canBePressed().hint` and `.info`, and lays out `layers.pressed()` per kind. The `factory() ? …` about vehicles is gone from both texts.

## .NET points worth noticing

No .NET changed. Two points of Angular and TypeScript, in the primer:

- **A template's `@if (x; as alias)` narrows like a `const`.** `@if (pressed === 'area') { … } @else if (pressed.kind === 'vehicle path')` narrows the union in each branch, as a Java `switch` over a sealed interface would. A signal called a second time isn't narrowed.
- **A string literal in a `computed` widens where nothing expects it.** Each layer's `pressed` gives its return type, so `kind: 'rail piece'` stays a literal type. A Java enum constant does the same job.

## Design

The layer module owns the concept *what in the 3D view can be pressed, and what was*. Its interface grew by `pressed` and `canBePressed`, and a layer's pieces by `names` and `pressed`. What it hides from the page: the order in which a pressed piece wins, that the area comes first, and how the names become two sentences. The page lays out the answer and nothing else.

**The deletion test:** without `canBePressed`, the hint and the Info text go back into the template, with a `factory()` check that copies the vehicles layer's rule. That is how #445 had to fix the two drifting apart. Without `pressed`, the template's `@if` chain decides again which piece wins. `PressableLayer` is one line: it says that a layer has pieces, so the rails' and the vehicles' tests reach `layer.pieces` without a `?`.

The buildings and belts stay outside the layers, as #426 decided: the area gives only its names and whether something of it is pressed. Their Info stays in the template, for #452. The pipe risks have no pieces and keep their own `defining` check.

## Shortcuts

| Shortcut | From | Done or carded |
|---|---|---|
| The hint's words are in the page's template | [deepen saved places](2026-12-24-deepen-saved-places.md) | Done |

This ticket leaves one new shortcut. The touch hint (*Click any object to inspect it.*) names no pieces and stays in the template. The deep version lets `canBePressed` give it too, if the owner wants it to name the pieces. Not now: it says nothing a layer knows, and no test asks for it.

## Tests

- New in `layers-in-the-scene.spec.ts`, on small made-up layers:
  - *what the Info tab says of the pressed piece*: what its layer says, the first layer's, and the area before any layer.
  - *what can be pressed*: the area's names and then each layer's, and following what a layer shows now.
- New on the layers: the rails name a rail and say a rail piece (`rails-in-the-scene.spec.ts`); the vehicles name a vehicle path, and a vehicle only outside a factory's view, and say a vehicle path (`vehicles-in-the-scene.spec.ts`).
- No test moved. The rails' and the vehicles' tests of a pressed piece now read `layer.pieces.pressed()` in place of `picked()`, through a `pressed` (rails) or `pressedPath` (vehicles) helper in each spec's `inScene`.
- The Playwright tests are unchanged. The hint's (`layout.spec.ts`) and the empty Info's (`vehicle-paths-3d.spec.ts`) still pass.

## Technical choices to overrule

- **The area's names live on `AreaInTheScene`**, as data beside its pieces, not in the layer module. #452's module of what a building or belt says could own them later.
- **The first layer in the list wins** when two have a piece pressed. The template used to put the vehicles first and the rails second. A press lets go of every other piece, so both are never pressed at once and nothing visible changes.
- **`pressed` says `'area'`** rather than carrying the building or belt, since their Info stays in the template until #452.
- **The Info lays out a rail piece in the `@else`** of the vehicle path's branch: the union has two members.

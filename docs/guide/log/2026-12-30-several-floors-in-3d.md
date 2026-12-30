# Several floors at once in 3D (#556)

**Kind:** feature

In the lift panel, **+** adds the floors up to that one, **−** hides one, also in the middle, and a mouse drag shows the floors it passes. The roof comes off and goes on by itself. Belts, lifts, pipes, rails and vehicle paths end at every edge beside a hidden floor.

## What was built

- **`shown/what-is-shown.ts`** has the rules: `add`, `hide` and `showBetween` beside `showOnly` and `showAll`, and per stop whether it `canHide`. `line` now takes a line's lowest and highest point and says whether any part of it is in a range.
- **`area/height-cut.ts`** is new: it cuts a material at any number of ranges of height, and tells a press what the cut leaves. `area/cuts.ts` holds one for lines and one for what is lit up; the layers call `applyTo` on their materials. The planes around the area stay planes.
- **A picked belt, pipe, lift, rail piece or vehicle path is let go** once no part of it is on a floor shown, also in the Info tab. Under the height slider the selection still stays.
- **`shown/lift-panel.ts`** has the buttons and the drag. A finger scrolls the panel; only a mouse drags over floors.

**Tests.** The rules in `what-is-shown.spec.ts` were seen failing with the new methods empty. The layers' specs were written together with their code; five changes that break the code each made one fail. The specs read the ranges a material would draw with through `area/height-cut.testing.ts`, because jsdom doesn't run a shader. The shader itself is checked in the browser: `factory-floors.spec.ts` counts the pixels of the lift through all floors, which must be two pieces as long as on floor 4 and floor 1 alone. Without the `discard` it fails. The test takes `middle-floors-hidden-in-3d` on all four devices.

**Changed expectation:** in `what-is-shown.spec.ts`, a line wholly outside the ranges is now not shown, where `line` used to be true for every line of a factory with floors.

**Answers made by hand:** `web/e2e/factory-with-floors.ts` as in #555, checked against `api/openapi.json`. Its lift now has a loose end, so it is drawn red and can be told from the rest.

## Drawing time

On a copy of the owner's world with its own factories, every other middle floor hidden, in milliseconds while turning the view (`VIEWS=floors scripts/agent/owner-drawing.sh`, one run, median of five turns):

| Factory | Frame, all floors | Frame, hidden | Longest, all | Longest, hidden | Draw calls, all | Draw calls, hidden |
|---|---|---|---|---|---|---|
| Rocket Fuel Power Plant, 16 floors, 360 machines | 28.7 | 20.4 | 39.4 | 31.4 | 2150 | 1418 |
| Modular Frames, 10 floors, 140 machines | 7.8 | 7.7 | 8.5 | 8.4 | 640 | 432 |
| Ficsite Trigons, 22 floors, 96 machines | 7.7 | 7.8 | 8.5 | 8.4 | 859 | 509 |

The last two are at the screen's own pace in both cases, so they only show that hiding floors costs no frames. The floors in these answers are from before today's change of BR-W16.

## three.js points worth noticing

- **Clipping planes can't leave out a middle** (primer, *Frontend*): a material's planes all have to hold, or with `clipIntersection` any of them, never a mix.
- **A uniform is shared by reference.** Every cut material points at the same object with the ranges, so one write moves the cut everywhere, like beans sharing one mutable `@ConfigurationProperties` object.

## Design

- **Owner of the concept:** still `what-is-shown.ts`; `Lift` grew by three methods and `canHide`. The panel doesn't know why a floor can't be hidden.
- **Deletion test for `HeightCut`:** without it every layer's material would need the shader lines and the uniforms, and a press its own copy of the ranges.

## Shortcuts

None. Both of #555 are done: `Cuts` cuts by every range, and a picked line on a hidden floor is let go.

## Technical choices to overrule

- **The ranges are cut in the shader,** not by drawing everything once per range, which would multiply the draw calls.
- **At most 64 separate ranges.** That takes a factory of more than 127 floors.
- **+ on a floor between two shown ones brings back only that floor.** From outside it fills up to the nearest one shown.
- **+ on a floor never brings the roof along,** and + on the roof brings no floor. A drag onto the roof does include it.
- **With floors and the roof shown, the last floor can't be hidden.** The roof alone is still possible, by pressing it.
- **While dragging near the panel's edge the list scrolls as the mouse moves,** not while it is held still.
- **+ and − are 30 px wide, 44 px on a touch screen.**

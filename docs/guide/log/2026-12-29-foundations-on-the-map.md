# The map draws foundations as a roof plan (#547)

**Kind:** feature

The map shows every foundation of a snapshot as a faint roof plan under the buildings: higher slabs cover lower ones, each slab has a thin dark edge, and zoomed in the grid of the separate foundations fades in. An older snapshot looks as it did, with one line in the Info tab that says what to import.

## What was built

- **`web/src/app/world/foundations`, a new module.** `foundationsOf(snapshot)` loads the answer and gives two things: `fromAbove`, the slabs from the lowest up with their outlines and edges, and `missing`, the line to show or nothing.
  - `foundation-shapes.ts` describes each of the 17 shapes once, in a box from -1 to 1: its rim from above, and how high its top and bottom are at each spot. The map only needs this for tilted pieces; the solids of #548 can start from it.
  - `slabs-from-above.ts` turns the answer into slabs: outlines per shape and rotation, the order, and which sides are a slab's edge.
- **The layer:** `foundations-on-the-map.ts` draws, through `layerOnTheMap`. `canvas-under-the-buildings.ts` is its own canvas, between the map picture and the buildings, which takes no clicks.
- **The Info tab** shows `missing` at the top, whatever the analysis is doing.
- **Page tests:** `web/e2e/foundations.spec.ts`, with the recorded answers taken anew. Only the four foundations answers are new in the recording; the others are the same.
- **Three existing specs** looked for the buildings' canvas as the first one in Leaflet's overlay pane. The foundations' canvas now comes before it, so they ask for the pane's own canvas (`.leaflet-overlay-pane > canvas`).
- **Measuring:** `owner-times.sh` can keep the answers in a folder, and the new `owner-drawing.sh` times the map drawing them.

## Measured on the owner's world

On a copy of the save, with the owner's permission: 93,005 pieces, 8,930 slabs. The answers were swapped in inside the browser, so nothing was imported into the owner's database.

| Answer | Before (#546) | Now |
|---|---|---|
| Map | 1,843 ms (1,746 to 1,980), 1.57 MB | 1,864 ms (1,805 to 2,009), 1.57 MB |
| Foundations | 716 ms, 0.50 MB | 725 ms (637 to 854), 0.50 MB |

Drawing, in Chromium on the graphics card, 1600 by 1000 pixels. Medians per step, buildings and rails included:

| Step | Work, without | Work, with foundations | Longest frame, without | Longest frame, with |
|---|---|---|---|---|
| Pan, whole world | 375 ms | 349 ms | 125 ms | 108 ms |
| Zoom in | 486 ms | 530 ms | 169 ms | 188 ms |
| Pan, zoomed in | 573 ms | 524 ms | 186 ms | 104 ms |
| Zoom out | 541 ms | 508 ms | 176 ms | 186 ms |
| The foundations arrive, once | 69 ms | 576 ms | | 632 ms |

Panning and zooming differ by no more than chance. When the foundations arrive, the page stands still once for about 0.6 seconds. Without a graphics card, a pan with the whole world in view costs about 0.2 seconds more than without foundations.

## .NET points worth noticing

- The only .NET change is in `OwnerWorldTimes`: `Environment.GetEnvironmentVariable("…") is { Length: > 0 } folder` tests for "set and not empty" and names the value in one go. Java's pattern matching for `instanceof` can't look at a property without a record.
- Two web quirks went into the primer: a long `Path2D` built call by call, and an own Leaflet layer as a class.

## Design

- **The module is deep:** a snapshot in, slabs to draw out. It hides the answer's form, 17 shapes, turning and tilting, the drawing order, and which sides are a slab's edge. The layer knows colours, strengths and zoom only.
- **`area-model.ts` now exports `rotate`**, instead of a second copy of the same sum.

## Shortcuts

- **A quarter pipe is a box in `foundation-shapes.ts`,** or a round one for an outer corner. From above that is right when it is level. #548 needs its curve, and stairs need their steps.
- **`owner-times.sh` and `owner-counts.sh` are still two like scripts,** as #546 noted.
- **The 5 cm at which two sides meet** is also in the domain's slab rule. Here it only decides which lines are left out of the edge, and a wrong guess hides under the fill.

## Technical choices to overrule

- **The edge is always drawn, also with the whole world in view,** as the ticket says. The prototype left it out from afar.
- **A ramp is drawn with its slab,** at the slab's height and without an edge between them. So a flight of ramps that climbs over another deck is covered by that deck.
- **Foundations without a slab** (quarter pipes, tilted ones, loose ramps) are drawn together per metre of height, as in the prototype, and have an edge around each such group.
- **An inner corner extension is an L:** the box without a quarter circle of 4 m at its +X, +Y. No save measured so far holds one, so this follows from what it has to fit against. **The owner should look at one in the game.**
- **A failed answer says so in the same place,** "The foundations couldn't be loaded: …".
- **The line stands at the top of the Info tab,** above the findings.
- **In the recorded answers each foundation is on one line.** 14,994 foundations make the file 6.7 MB instead of 5.3; laid out as the rest it would have been over 8. No foundation was left out.
- **Round and tilted outlines have unit tests, but no screenshot:** no committed save holds such a piece until the test world of #539. They were looked at on the owner's world, where they are right.

# The 3D view draws foundations solid (#548)

**Kind:** feature

The 3D view of a factory and of an area drawn on the map shows the foundations solid, in their real shapes, with a dark edge around each slab and a fainter grid between its foundations. The height slider cuts them, and a press on one does nothing. On the map the foundations now arrive a few slabs a frame, instead of in one go of 0.6 seconds.

## What was built

- **The map, first and in its own commit.** `foundations-on-the-map.ts` made every slab's edge and paths in one go. Now it makes and paints them from the lowest slab up, 8 ms a frame. A `Worker` would have been more code and taken only half the work away: the paths and the painting must stay on the page's own thread.
- **`foundation-shapes.ts`** describes each of the 17 shapes as blocks: corners in a box from -1 to 1, each with its top and bottom. Stairs have 16 steps and quarter pipes a curve of 8 stretches. The map's outlines now come from the same blocks.
- **`solid-slabs.ts`** turns the answer and an area into slabs: triangles, edge and grid, ready for the scene. `meeting.ts` finds which sides, lines and walls of a slab meet, for the map and for 3D. `turned-shapes.ts` turns a shape in the game's own space, before the scene mirrors it.
- **`foundations-in-the-scene.ts`** is the layer. It only draws.
- **`layers-in-the-scene.ts`: a layer can block a press.** `SceneLayer` has a new optional `blocks()`: the objects that stop a press without being picked. A press that meets one first does nothing at all: it reaches nothing behind, **the current selection stays**, and the Info tab doesn't open. This also holds **while a factory is being defined**. A hover text of something behind stays away too. Where the clips cut a foundation away, the press goes through.
- **The Info tab** shows the map's line for an older snapshot, a Catalog without foundations, or a failed answer.
- **`stage.ts`: a 3D view rests while nobody touches the page** (own commit). It drew 60 frames a second also when nothing moved. Now it does so while the camera moves and for half a second after a touch, a key or a resize; else 10 a second. The page tests, which draw without a graphics card, needed this: with foundations three of them timed out, because every frame cost more and parallel pages starved each other.
- **A bug that was already there:** with no building left under the height slider, nothing was cut. Now the slider's own height counts then.
- **The map's slab edge** ran on between a whole foundation and the two halves against it. It no longer does.
- **`owner-drawing.sh`** needs no AppHost any more, and times the 3D view too.

## Measured on the owner's world

93,005 foundations, 8,930 slabs, in Chromium on the graphics card. The machine was busier than for #547, so compare the columns.

**When the foundations arrive on the map**, our longest script went from about 0.6 seconds to 0.08 to 0.1. What is left is putting the pieces into slabs, in one go. The longest frame was 0.63 seconds before. In three runs of the script it was 0.11, 0.19 and 0.51 since, and 0.11 to 0.29 in separate runs. So it still varies, and **a hitch of half a second can still happen, once**. Our scripts don't fill that time; it probably goes to the browser's graphics process making room for a new canvas, since an empty canvas in the same page once took 0.47 seconds.

**In 3D**, around the busiest place:

| Area | | Without | With foundations |
|---|---|---|---|
| 400 by 400 m, 7,687 foundations in 401 slabs | a frame while turning | 10 ms | 12 ms |
| | draw calls a frame | 2,436 | 2,839 |
| | longest frame when they arrive, once | 9 ms | 171 ms |
| 800 by 800 m, 19,956 foundations in 1,081 slabs | a frame while turning | 16 ms | 22 ms |
| | draw calls a frame | 4,386 | 5,469 |
| | longest frame when they arrive, once | 16 ms | 339 ms |

Foundations add one draw call a slab and two for all lines together. The buildings, one each, make most of them.

## .NET points worth noticing

None: this step is in the web app only. Three browser and three.js quirks went into the primer: work in slices, a clipping plane at infinity, and the inside of a cut mesh.

## Design

- **The module grew deeper:** `Foundations` has one new member, `solidIn(area)`. It hides the shapes, the turning, the mirrored scene, and which faces and lines fall away. The 3D layer knows colours and cuts only.
- **`blocks()` is one member on the layer interface.** Without it every layer that is only in the way would have to fake a pick. Only foundations use it so far.

## Shortcuts

- **Faces that meet in part stay.** Two walls fall away when they are the same, after a side longer than 4 m is halved. A 1 m foundation beside a 4 m one leaves a wall inside, which nobody sees until a cut. The deep version cuts the walls to what is left; it would earn its keep once floors show the inside of slabs.
- **The solids of an area are made in one go,** not in slices as on the map: about 0.1 seconds for an area of 400 by 400 m.

## Technical choices to overrule

- **A cut foundation shows a darker inside,** so that it looks solid rather than hollow. The other colours are the prototype's.
- **A foundation is in the area when its middle is,** as for buildings. The edge of the area then gets a slab's dark line.
- **Stairs have 16 steps,** whatever their height.
- **An inner corner quarter pipe curves around its +X, +Y corner,** to fit the inner corner extension and the straight quarter pipes beside it. No save measured holds one. **The owner should judge it,** with the double ramps and the upright corner ramps.
- **A view that nobody touches is drawn 10 times a second.** What arrives by itself then shows up to 0.1 seconds later.
- **The calm grey of a needless pipe risk is close to the foundations' grey.** It still lies on top of everything, but stands out less than on the dark background.

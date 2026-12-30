# The review findings on the foundations (#544)

**Kind:** other

The review of PR #550 found three bugs, three tests that claimed too much, and some places with two owners. The bugs never reached `main`, so this isn't a `fix`.

## What was built

- **A ramp's slab depends only on its own flight.** `RampsInARow` cuts the ramps into flights, the ramps connected foot to head, and gives each flight its slabs apart. A slab at the foot of one lower ramp now reaches every other ramp in the flight that has none at its own foot. Before, a ramp beside it got none, unless some ramp elsewhere had a slab at its top.
- **Foundations shifted along their shared side.** `meeting.ts` compared whole sides, or halves of them. It now finds the stretch two sides share, whatever the shift: that stretch is grid, the rest is edge, and in 3D the walls along it fall away. The map and the 3D view ask the same function.
- **Two foundations at the same place look like one.** Each side now knows which way it faces. Two sides that face each other meet; two that face the same way are drawn once.
- **The height of a slab comes from the domain.** The answer has a new list, `slabTops`: per slab, its lowest level top. The map used to work that out itself, with a threshold of its own for tilted. It now only sorts by it.
- **Smaller ones:** `Foundation` has one table from shape to top and slope, and the rise follows from it. A slab from above gives placed outlines, so the offset is added in one place. The glossary has Foundation, Corner extension and Quarter pipe.

**Tests.** The API test names the slab each ramp gets. *The height slider cuts them away* looks for tops below the lowest one and finds none; the old check passed because the cut showed *more* tops, once the machines were gone. A new page test puts a roof over a Packager, takes a spot where the machine was seen before the roof came in, presses it and expects no pick.

## Measured on the owner's world

93,005 foundations, 8,930 slabs, on the same copy of the save.

| | Before (#549) | After |
|---|---|---|
| Map answer | 1,893 ms | 1,878 ms |
| Foundations answer | 729 ms, 0.50 MB | 716 ms, 0.51 MB |
| Slabs alone | 334 ms | 326 ms |

The slabs stay far under the 1 second agreed.

The longest frame when the foundations arrive, from `owner-drawing.sh`:

| | Before (#548) | After |
|---|---|---|
| Map | 110 to 510 ms | 457 and 493 ms |
| 3D, 400 by 400 m | 171 ms | 197, 203 and 213 ms |
| 3D, 800 by 800 m | 339 ms | 348 and 393 ms; 666 ms with the test runs beside it |

The figures before come from the log of #548, on another moment of the machine. Timed side by side in Node, without drawing, the old and the new code take:

| | Old | New |
|---|---|---|
| Map, all edges | 392 ms | 572 ms |
| Map, the slowest slab, in one go | 54 ms | 77 ms |
| 3D, 400 by 400 m | 146 ms | 90 ms |
| 3D, 800 by 800 m | 390 ms | 254 ms |

So the map does more work, in slices of 8 ms but for its largest slab. The hitch of up to half a second was there before.

## .NET points worth noticing

- **An indexer:** `public TopFace this[int piece]` lets `faces[piece]` work on a class of our own. Java has only `get(int)`.
- **Tuples compare in order:** `slab.Min(piece => (z, x, y))` finds the lowest, and breaks a tie by x, then y. In Java that is `Comparator.comparing(…).thenComparing(…)`.
- **`foreach (((double top, _, _), var slab) in …)`** takes a nested tuple apart in the loop's head, as JavaScript does with `for (const [[top], slab] of …)`.

## Design

- **`Slabs.Of` answers with slabs,** as card 2 of #549 foresaw: `OfEachPiece` and `Tops`. It is wider than #546 agreed, and has a caller: the map's drawing order. The outline of a slab still waits for the floors spec.
- **`TopFaces`** replaces the pair `TopFace?[] faces, double widestPiece` that went to two constructors. It gives the level pieces, the sloping ones, and an empty `PlacesNearby` of the right size. Without it, both classes filter the array and pass on the width again.
- **`meeting.ts` is deeper:** sides in, and out come the lines between, the lines around and the walls left open. `partsThatMeet` and its 4 m are gone.

## Shortcuts

- **Walls of unlike height stay** where a thin foundation lies beside a thick one: card 3 of #549, unchanged. Only walls of the same height fall away.
- **The edge of the largest slab is still made in one go.** The deep version would hand out the edge in parts.

## Technical choices to overrule

- **A flight with slabs at two feet:** BR-W15 speaks of *the* slab at the bottom, not of two. Each lower ramp keeps the slab at its own foot. A ramp that rests on both goes with the one it shares most of its foot with, then the lowest number. **The owner may want to decide this one.**
- **A flight with a slab at any foot never takes one at its top,** also not for a ramp with a deck right at its head.
- **A stretch of 5 cm or less doesn't count,** as shared or as left over.
- **A ramp standing on a slab** gets the slab's grid at its foot in 3D, not an edge of its own there.
- **The recorded answers were adjusted, not recorded anew:** `slabTops` was worked out from their level foundations, and is the only change. The API test asserts the same two heights for the truck test world.
- **The roof in the new page test** isn't in any recorded world, so the test adds it to the answer.

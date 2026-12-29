# ADR-0039: Foundations beside the snapshot document, slabs and floors worked out on request

- **Status:** Accepted
- **Date:** 2026-12-29
- **Amends:** [ADR-0016](0016-world-snapshots-as-one-document.md): one part of a snapshot is stored beside its document.

## Context
Foundations are going to be drawn on the map and in 3D, and a factory's floors chosen (BR-W15, BR-W16, wayfinder map #531). A world holds up to about 97,000 of them, more than twice its other buildables, and only those two views use them. Every other answer loads the whole snapshot document.

A slab follows from the snapshot alone. Who owns it, and which floors a factory has, also follow from the factories, which the player edits at any time.

Measured on the owner's world, 93,005 pieces: joining them into 8,930 slabs takes 0.25 to 0.4 s in a quick C# version, without ramps, layers, owners and floors. The map answer takes 2.5 s and is 2.8 MB compressed; the factories answer takes 1.7 s and is 0.09 MB.

## Decision
- **Stored beside the document:** the pieces of a snapshot get a column of their own in `world.snapshots`, read only by what needs them. The sizes and shapes are copied from the Catalog at import, as ADR-0016 does for everything else.
- **Worked out on request:** slabs, ramps, owners and floors aren't stored, and there is no sixth background job (ADR-0037). If the full rules add more than 1 second to an answer on the owner's world, the slabs, and only the slabs, become a stored kind.
- **Two answers:** a new foundations answer holds every piece with its slab, and doesn't change when a factory is edited. The factories answer adds to each factory its slabs, its floors with their heights, and the buildings on each floor. The map answer stays as it is.
- **One owner per concept:**
  - `World.SaveFile` reads the pieces, and hides the save's lightweight part, removed pieces and class names.
  - The Catalog knows a foundation's size, slope and shape, and hides the Docs file's native classes and roof flag.
  - `World.Domain/Foundations` holds BR-W15 and BR-W16 whole.
  - One module in the web app holds what is shown, a choice of floors or a height, and both the map and the 3D view ask it.

## Alternatives considered
- **In the snapshot document:** no exception to ADR-0016, but every answer would read up to 97,000 pieces it doesn't use.
- **A sixth stored kind:** an answer that waits for a job and can be pending or failed, for a calculation of well under a second. Owners and floors would go stale at every edit of a factory.
- **In the map answer:** one request less, but the arrangement page loads that answer too, and it would grow for every reader.
- **Floors worked out in the web app,** as in the prototypes: the rules would sit outside the domain, away from its tests.

## Consequences
- The pages that don't draw foundations stay as fast as they are.
- Deleting a snapshot still deletes one row.
- The number of a slab means something within one snapshot only, and only until the slab rule changes. Nothing stores it.
- The foundations answer and the factories answer both work out the slabs, so they have to number them the same way: one function of the snapshot's pieces.
- A snapshot from before this holds no foundations. It is drawn as before, and says to import the save again.

# The lift panel on the map (#557)

**Kind:** feature

While a factory with floors is highlighted, the map shows the lift panel of 3D at its top right, without **+** and **−**. A press shows one floor of that factory, *All* shows everything. Its other floors are gone, with their machines, lines, slabs and ramps; the rest of the world, the ground slab included, stays.

## What was built

- **`shown/what-is-shown.ts`** gives the map its own answer, `whatIsShownFromAbove`. It is the lift of 3D, with a `ShownFromAbove` that only ever hides what is the factory's own: a building or slab is there or not, and a line gives the parts of it that are left.
- **`map/buildings-and-belts-on-the-map.ts`** doesn't draw a hidden building, so no press reaches it, and lets go of a tapped one. A line keeps its place among the others and gets shorter; its popup closes. The highlight, which the map frames, doesn't know about floors, so the map stays where it is.
- **`foundations/foundations-on-the-map.ts`** paints only the factory's own slabs again, from the shapes it already has.
- **`design-risks/pipe-risks-on-the-map.ts`** leaves out the marks on a hidden floor. The list in the tab keeps them, as in 3D.
- **The panel's place:** `seenPart`, which the map already used to centre things, says which part of the map isn't under the sidebar. The panel stays inside it, below the buttons, and scrolls when it doesn't fit. So it moves aside for an open tab, and stays above the sheet on a phone.

**Tests.** The rules in `what-is-shown.spec.ts` were seen failing first, against an answer that hides nothing. The layers' specs were written together with their code; eight changes that break the code were tried. Seven made a spec fail, the eighth showed a line that wasn't needed, now removed. The page test `floors-on-the-map.spec.ts` takes `one-floor-on-the-map` and `one-floor-on-the-map-beside-a-tab` on all four devices.

**Answers made by hand:** `web/e2e/factory-with-floors.ts` as in #555, checked against `api/openapi.json`. Each floor now can stand some foundations beside the one below, because floors straight above each other look the same on a map.

## Ficsite Trigons: pipes and a slab edge without a machine

Looked at on a copy of the owner's world, floor by floor. **They still show, and it follows from the rules.** The prototype cut by the same heights, so the cause is the same.

- **The factory is two towers and a block, with one list of floors.** Of the two towers, one has machines at 43, 87, 131 m and so on, the other at 51, 72, 93 m. BR-W16 numbers all their floors together by height, 22 in all.
- **The pipes:** a machine goes as a whole with the floor it stands on, but a line is cut by height, over the whole factory. A floor of one tower is therefore also a slice through the other one, halfway up a storey: its pipes there show, its machines don't. That is so on 18 of the 22 floors.
- **The slab edge** has two causes. Six floors hold no machine at all, only belts, pipes and their slab. And the deck of 19 foundations at 38 m in the first tower belongs to no factory (BR-W15), so it stays on every floor, with the dark edge of a slab of nobody.

**A question for the owner:** should a line follow the floors of its own tower, as a subfloor now does? That is a change of BR-W16, not made here.

On the same copy, choosing a floor takes about 0.4 s of work, with a longest frame of 0.3 s (`VIEWS=map-floors scripts/agent/owner-drawing.sh`, one run, the medians over the floors of the two factories with the most).

## Points worth noticing

- **Leaflet's `closeTooltip()` returns the tooltip,** though its type says the layer, so a call chained after it goes to the wrong object (primer, *Frontend*).
- **CSS variables as an interface:** the page sets `--seen-right` and `--seen-bottom` on the panel and the stylesheet does the sums, a bit like properties a Spring configuration reads.

## Design

- **Owner of the concept:** still `what-is-shown.ts`. The map's answer is a second, smaller interface, because "only its own" and "parts of a line" mean nothing to a scene that cuts everything by height.
- **Deletion test:** without `whatIsShownFromAbove`, four places on the map would each have to know which pieces and slabs are the factory's own.

## Shortcuts

- **Choosing a floor draws all machines and logistics of the map anew,** as a highlight does. The deep version touches only the factory's own buildings and keeps their order; lines and slabs already work that way.

## Technical choices to overrule

- **The panel shows every stop lit at first,** as in 3D.
- **A drag over the panel does nothing on the map,** since it shows one floor or all.
- **Another highlight, or none, starts at All again,** also when the same factory is highlighted anew.
- **A press where something is hidden goes to what lies there,** and on empty map lets go of the factory, as any press on empty map.
- **A pipe risk's mark goes with its floor,** though the issue doesn't name it.

# Deepen what the floors touched (#558)

**Kind:** fix

The last ticket of spec #551. The spec's diff was read against `origin/main` for the three concepts the spec names. Two things were deepened; the rest is carded below.

## What was done

- **Choosing a floor on the map touches only the factory's own buildings** (`map/buildings-and-belts-on-the-map.ts`, own `perf:` commit). Before, every machine and all logistics of the world were drawn again. Now a hidden building keeps its shape and its place among the others, but isn't painted and takes no press. Lines and slabs already worked that way.
- **A preview names the pieces a factory would own as a saved factory does** (`FactoryTraces.cs`, own `fix:` commit). While a factory is being defined in 3D, the pipes and junctions in the middle of a pipe network it would own weren't marked as its own, and the list held the network's hub, which is no building. One function, `Drawn`, now answers for both.

On a copy of the owner's world, for the two factories with the most floors (`VIEWS=map-floors scripts/agent/owner-drawing.sh`, one run each, medians over the floors):

| Factory | Work per press, before | after | Longest frame, before | after |
|---|---|---|---|---|
| Ficsite Trigons, 22 floors | 313 ms | 122 ms | 217 ms | 30 ms |
| Pure Copper Ingots Tower, 20 floors | 305 ms | 134 ms | 213 ms | 31 ms |

**Tests.** Two new tests in `buildings-and-belts-on-the-map.spec.ts`: the other buildings stay as they are drawn and a hidden one comes back in its place (seen failing first), and a building stays hidden without a label when the map is drawn anew (it passed before too, and guards the new way of hiding). In `FactoryTracesTests` a preview on the Pipe Test World names the same pieces as the saved factory, seen failing first. No test moved or went away.

**One page test was right by luck.** In `floors-on-the-map.spec.ts`, *take no press while hidden* opens the map on a smelter with a link and presses the middle. When the factories arrive after the world, the highlight moves the map away from the linked smelter, and the middle is a Constructor under a miner. Drawing everything anew used to lift the Constructor above the miner, so the press still opened the factory; now the order stays, and the test failed every time. It now lets the factories arrive first, so the smelter is in the middle. The map's own behaviour is card 6.

**No new screenshot:** the map looks the same, and the recorded answers hold no pipe network, so no page test can show the marked pipes.

## The three concepts

- **Slabs, owners and floors:** `Slabs` in `World.Domain/Foundations` holds BR-W15 and BR-W16 whole. `FactoriesOnSlabs` only turns a snapshot into machines, places and lines for it. One gap: the web app works out a slab's underside itself (card 1).
- **What is shown:** `shown/what-is-shown.ts` alone knows floors, ranges and the slider. Both pages use it and the one `LiftPanel`; every layer asks for a building, slab, line or height, and `HeightCut` cuts by the ranges it is given.
- **A foundation's shapes:** the layers ask `Foundations` for outlines, solids and undersides, and none reads the answer itself.

## The spec's shortcuts

| Shortcut | From | Now |
|---|---|---|
| `Cuts` can't leave out a middle floor | lift-panel-in-3d | Done in #556 |
| A picked belt on a hidden floor stays picked | lift-panel-in-3d | Done in #556 |
| Choosing a floor draws all buildings anew | lift-panel-on-the-map | Done here |
| The preview names logistics in another way | own-lines-lit | Done here |
| The slabs are worked out on each request | slabs-of-factories, floors-of-a-factory | Carded (2) |
| Coverage counted in squares of 2 x 2 m | floors-of-a-factory | Carded (3) |
| A foundation counts as the outline of its flat top | slabs-of-factories, floors-of-a-factory | Carded (4) |

## Cards for the next architecture review

1. **The web app works out a slab's underside** (`foundations/slab-undersides.ts`), with its own 5 cm, and both pages hand it to `what-is-shown.ts`. The domain knows an underside too. The deep version: each floor in the factories answer says where it starts, and `whatIsShown` no longer needs the foundations. Not now: it makes the answer wider than the spec agreed.
2. **Store the slabs with the snapshot.** The owner's decision (ADR-0039): it needs a migration, and the time is within the 1 second.
3. **Work out the area of the shapes instead of counting squares.** It can change which slabs near 75% are floors, so it should be compared on the foundation test world (#539) first.
4. **A real outline per foundation shape in the domain.** It changes who owns a slab near a corner extension, and the shapes are only in the web app today; also for after #539.
5. **`connected` in the preview has the gap that `logistics` had:** it names a pipe network's hub and not the pipes in the middle, so a factory's 3D view draws those as faint as pipes of others. The same function would fix it. It is older than this spec and changes how that view looks, so it isn't done here.
6. **A highlight that arrives after a link moves the map away from the linked building** (`map/map-view.ts`). On a link with both `factory` and `focus`, what the map opens on depends on which answer comes first. Older than this spec.

**The review is due:** ten step logs of kind `feature` have come since the review of 2026-12-27 was closed, and this one makes eleven.

## Leaflet and .NET points worth noticing

- **`setStyle({ stroke: false, fill: false, interactive: false })` hides a Leaflet path in place** (primer, *Frontend*). On a canvas, removing a layer and adding it again puts it on top of the others; the style leaves the order alone, and repaints only the part of the canvas the path is in.
- **`ILookup` answers an unknown key with an empty sequence,** where a Java `Map` gives `null`, so `Drawn` needs no check for a hub without pipes.

## Design

- **Owners:** which pieces a factory owns stays in `FactoryDefinition`; how they are named in an answer is in `FactoryTraces`, once. What is shown stays in `what-is-shown.ts`; the map layer only remembers which shapes it has hidden.
- **Interfaces:** none changed. `FactoryPreview.Logistics` keeps its shape in the contract and holds more pipes and no hub.

## Shortcuts

None new.

## Technical choices to overrule

- **A hidden building stays on the map as an unpainted shape,** so its place in the drawing order is kept, at the price of the browser still holding it.
- **The three places in 3D that let go of a picked line stay apart** (area, rails, vehicles). Each is one condition on `shown.line`, and sharing it would hide nothing.

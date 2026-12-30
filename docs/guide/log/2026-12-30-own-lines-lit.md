# A highlighted factory lights its own splitters, lifts and storage (#552)

**Kind:** feature

Highlighting a factory on the map now lights its own splitters, mergers, storage, junctions, pumps, valves and fluid buffers with its machines. Before, they faded with the rest of the world, so its lines looked broken. A line shared with another factory still fades (BR-W3), and a highlight by status is unchanged.

## What was built

- **The factories answer has a new list per factory, `ownLogistics`:** the id of every drawn piece of logistics it owns, belts, lifts and pipes included. The `logistics` count keeps its meaning. A factory that isn't traceable has an empty list. In `FactoryTrace.cs` and `FactoryTraces.cs`.
- **Every pipe of a network the factory owns.** In the graph a pipe network is one hub, with only the pipes at its ends beside it. Pipes in the middle, and junctions, were in no factory's logistics. The answer now names them all, and leaves the hub out: it is no building.
- **`SnapshotDocument.HubOfPipePieces()`** says which hub a pipe piece is in. `PipeFlows` worked that out by itself; it now asks the snapshot too (own `refactor:` commit).
- **The map:** a `Highlight` of a factory has `ownLogistics` beside `pieces`, in `buildings-and-belts-on-the-map.ts`. One function there, `litIn`, says whether a building is lit.

**Tests.** The API test names the five own pieces on the Development save that aren't belts. On the Pipe Test World, two Packagers on one pipe network own all its pipes, junctions and valves; one of them alone owns none. In `opening-view.spec.ts` the page test of the logistics' colour first highlights Iron Plates, reads the map at its four own buildings and at four containers nearby, and takes the shot `factory-with-its-own-logistics-lit`.

**The recorded answer was edited by hand:** `web/e2e/fixtures/api.json` got the list for Iron Plates, as `TraceAll` gives it on the same save. `recording.spec.ts` checks it against the contract. Recording anew would have needed the AppHost.

**The MCP server and the Assistant don't get the list:** the MCP server reads the answer into a record of its own, which doesn't have it. Only its tests' fake answers changed.

## .NET points worth noticing

- **`ToLookup` turns a map around:** `HubOfPipePieces()` is a dictionary from piece to hub, and `ToLookup(entry => entry.Value, entry => entry.Key)` makes it hub to pieces, like `groupingBy(…, mapping(…))` in Java. A hub nobody knows gives an empty sequence, not a null.
- **A conditional inside `SelectMany`:** `isHub ? pieces[id] : [id]` works because the collection expression `[id]` takes the type of the other branch. In Java both branches would be a `Stream`.
- **`Assert.Subset` takes the larger set first** (primer, *Testing*).

## Design

- **Owner of the concept:** which line belongs to a factory stays in `FactoryDefinition`, unchanged. Which pipes a hub stands for is the snapshot's own knowledge, since the snapshot made the hub.
- **Deletion test:** without `HubOfPipePieces()` its thirty lines would be in `PipeFlows` and in `FactoryTraces`.

## Shortcuts

- **The preview names logistics in another way.** `FactoryPreview.Logistics` still holds the hub's id and not the pipes in the middle. The deep version is one answer to "which drawn pieces does a factory own", asked by both. Not now: the 3D view reads the preview, and #552 is about the map.

## Technical choices to overrule

- **The list names belts and pipes too,** though a highlight never faded those: the map needs them to hide a floor (#557), and the contract then changes once.
- **Fluid buffers, junctions, pumps and valves are lit too,** not only the four kinds the ticket names. They fade like splitters, and would leave the same gaps in a pipe line.
- **Lit logistics keep their grey-blue, with the thick edge of a lit machine,** not the factory's colour. Over foundations the grey-blue stands out less than the machines do.
- **The map still moves to the machines only.** A long line to a miner would otherwise zoom it out.

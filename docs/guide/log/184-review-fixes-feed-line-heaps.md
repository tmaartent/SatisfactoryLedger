# Step 184 · Review fixes on the feed line and heaps

The code-review findings on spec #225's integration branch (`feat/pipe-design-feed-line-heaps`), on branch `fix/225-review`.

## What changed

- **The heap check follows the spec's "before"** (`fix`). A branch's highest piece is found among the pipes before the first junction, pump, valve or buffer; the piece it stops at no longer counts, so a junction or pump at the top of a climb can't carry the risk or set the climb. Test first, Seam 2 (`HeapTests`, `HandMadeLayout` gains `Pump(id, at)`): a climb ending in a junction or a pump at the top reports on its pipe. `OF 2` and `OF 4` still hit, `OF 0`, `OF 8`, `OF 13` and `VOP` still don't. BR-A24 already said "before" and stays.
- **No change in either world.** A throwaway test (not committed) dumped every design risk of the Pipe Test World and of the owner's *Desert Start Cleaned* snapshot (the JSON the step 181 probe read) before and after: identical, 66 risks in the test world, and **37 *Machines past a heap are served last*** (12 rule 30) in the owner's world. The recorded answers (`web/e2e/fixtures/api.json`) and `pipe-design.spec.ts` stay as they are.
- **`DesignRisks.NetworkView`, refactor:** `RoutesFrom` and `HighestBefore` share one `BreadthFirst(start, avoid, goesOn)` (the map it returns is also the route back); the input filter is one `InputEnds`; the test per junction is `HeapsAt(junction)`, an iterator yielding each heap's top piece and a `Heap(Climb, Lower)` record; the 8 m constant is `PriorityCircuitHeapMetres` (the page stays cited in `DesignRiskTexts` and BR-A24). `FeedLineTolerance` and `HeapTolerance` stay two constants: two rules, each with its own 1 m.
- **Web, refactor:** the pieces' geometry for the lit risks moved out of `AreaPage.drawRiskHighlights` into `designRiskHighlights` in `world/area/design-risk-highlights.ts`, beside the class that draws them; the page's private `tube` became `tubeGeometry` in `box-geometry.ts`, beside `boxGeometry`; `riskAt` became `riskInCentimetres`.
- **The owner's decision, recorded in BR-A24's rule 30:** a header running more than 1 m below level inputs, between machines, is on their feed line and reported, even on a build made right for other rules. In the Pipe Test World, `23a`/`23b` and `24` + `32` add 20 rule 30 hits that way, and they stay.

## .NET points

- **An iterator's guard runs lazily.** `HeapsAt` uses `yield return`, so its `if (…) yield break;` runs when `Heaps` enumerates it, not when it's called; Java has no `yield` (a hand-written `Iterator` is the closest). See the primer.
- **`Dictionary.GetValueOrDefault`** gives `null` for a missing key when the value is a reference type such as the `Heap` record, so `HeapToppedBy` is one expression; Java's `map.get(key)` does the same by default.

## Technical choices to overrule

- **`HeapsAt` instead of `HeapOf`:** one junction can have several heap branches, so the method yields each, named for that.
- **`LowestWayToAnInput` keeps its own walk:** it's a minimax (Dijkstra) over a priority queue, not breadth-first; folding it into `BreadthFirst` would take a queue parameter.
- **`tubeGeometry` moved to `box-geometry.ts`** so the highlights can build a pipe's tube without the page; the area page's other tubes call it too.
- **No new web spec for `designRiskHighlights`:** a refactor with no behaviour change; the page tests (`pipe-design-3d.spec.ts`) cover the lit pieces.
- **One `refactor(world)` commit** for the rename and the shared walk, both in `DesignRisks.cs`.

## Design

The module that owns the concept is still the World domain's pipe design risks (`DesignRisks`); its interface is unchanged (`HeapToppedBy` is internal to the private `NetworkView`). Deletion test: deleting `BreadthFirst` puts the same queue loop back into two walks; deleting `HeapsAt` puts the per-junction test back inline in `Heaps`. On the web, `designRiskHighlights` gives the highlights' look and geometry one home, and `AreaPage` keeps only the camera framing.

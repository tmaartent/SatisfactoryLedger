# Step 181 · Machines past a heap are served last

Ticket #230 of the spec *Pipe design risks: the feed line, heaps and the factory page* (#225). Branch `feat/230-heap-check`, on the integration branch `feat/pipe-design-feed-line-heaps`.

## What changed

- **A thirteenth design risk kind, *Machines past a heap are served last*** (`DesignRiskKind.MachinesPastAHeapServedLast`, p. 17). At each junction on a fed liquid network, with a **branch** being a way fluid leaves the junction toward inputs (its side doesn't reach what feeds the network, and has an input):
  - **(a)** the branch's highest piece, walking from the junction up to and including the first junction, pump, valve or buffer, stands 1 m or more and under 8 m above the junction, and the highest input on its side lies 1 m or more below that piece;
  - **(b)** another branch reaches an input by a way whose highest point is 1 m or more lower than (a)'s top: the lowest way over the pipe links of that branch's whole side (a minimax path, see the primer).
  
  The risk sits on (a)'s highest piece, with "climbs above the junction" and "the other branch's way is lower by", both in metres; its machines are its network's, as for every kind. Gas lines are skipped. The thresholds are `HeapTolerance = 1` and `PriorityCircuitHeapOfThePipelineManualPage17 = 8`.
- **`PipePart.TopMetres`**, a piece's highest point (a pipe's highest curve point, or a junction's, pump's, valve's or buffer's position), read by `SnapshotDesignRisks.PartOf` for every piece.
- **Text** (`DesignRiskTexts`): title *Machines past a heap are served last*; summary "A branch that climbs over a heap and comes back down is served after a branch that stays lower: when the supply runs short, its machines get what's left. Built on purpose, as the manual's "Overflow Junction" with "a heap about 8 m tall", that's a priority circuit; a lower heap gives the same priority by accident." Pages "p. 17". "Overflow" appears only inside the quote.
- **API**: the kind enum gains `machinesPastAHeapServedLast`; `api/openapi.json` regenerated, nothing else in the contract changes.
- **Map's Pipe design tab**: `designRiskLooks` (now in `web/src/app/world/design-risks/design-risk-list.ts`, read by the map and the 3D tab) gives the kind cyan `#26c6da` and the offset `[0, 20]`, below the full 4×3 grid of the other twelve.
- **BR-A24** describes the new kind.
- **Tests.** Seam 2 (`HeapTests`, through `DesignRisks.Find` with `HandMadeLayout`, which gains heights: `Pipe(…, top:)`, `Junction(…, at:)` and `TapOverAHeap`): a manifold with two taps over a 3 m heap and an end machine fed level reports both taps' crowns and not the end machine's branch; the numbers and machines; taps that all climb the same with no level end report nothing; heaps of 0.9, 8 and 13 m report nothing; a riser that stays up reports nothing; a heap on a gas line reports nothing. Seam 1 (`DesignRisksTests`, the Pipe Test World by its signs): `OF 2` and `OF 4` hit, `OF 0`, `OF 8`, `OF 13` and `VOP` don't; the risk sits on the heap's crown with climbs 2 m and 4 m. `WorldDesignRiskApiTests` expects 13 kinds, every one hitting on the test world.
- **Recorded answers re-recorded** (`web/e2e/record.mjs`) against this worktree's AppHost, with the catalog, the node table, Development and the refreshed Pipe Test World imported into its own database. New snapshot ids throughout; the pipe world now has 64 risks (63 on connected networks), of which 46 are *a feed pipe below the input*: the fixture of #226 and the feed line of #227 had not been recorded yet. `pipe-design.spec.ts` follows the new counts and asserts the new kind: its count (2) in the tab, and two markers in its own colour, different from the pump's. The `pipe-design-tab` and `risk-markers` shots look different (one more kind, more markers) and keep their names.

## The owner's world

A throwaway test (not committed) ran `SnapshotDesignRisks.For` on the stored snapshot of the owner's newest big save, *Desert Start Cleaned* (`Desert Start Cleaned_autosave_2.sav`, saved 7 Dec), dumped from the database: **37 *Machines past a heap are served last***, as the spec expects: 25 taps climbing 3 m and 12 climbing 2 m, each beside an other branch's way lower by the same, on the Plastic, Rocket Fuel and Rubber manifolds. Rule 30 stays at 12.

## Technical choices to overrule

- **The walk for (a) includes the piece it stops at** (the next junction, pump, valve or buffer), as the probe that counted the 37 (`HeapProbe`, `probe/rule-30-whole-network`) did. The spec says "before"; the counts without it weren't taken. `VOP` stays quiet either way: its pump tier climbs 3.4 m to the pump, but the junction's other branch is the 8 m tier, not lower.
- **Heights come from a new `PipePart.TopMetres`**, not from the head-lift heights (`PipeLayout.Heights`), which are empty when a snapshot doesn't say which way pumps push: the spec says the check needs no fact a snapshot may lack, so no "not checked" reason.
- **On a tie for the highest piece, the one whose bottom lies highest wins** (the heap's crown, not the pipe climbing to it). In the test world the up pipe, the crown and the down pipe all top out at the same height.
- **A network with any gas on it is skipped whole**, as *a full line with no loop back* does; `CarriesGas` is per network in the snapshot anyway.
- **A heap's piece is reported once**, with the first junction's numbers, if two junctions ever name the same piece (none does in either world).
- **The new kind's look**: cyan `#26c6da`, offset `[0, 20]` (a fifth row, centred).
- **No `30 wrong` row** in the rule 30 test: the refreshed fixture has no `30 wrong` sign (the sign lookup finds none).
- **The AppHost**: the main checkout's AppHost was stopped and this worktree's run for the recording, in its own database.

## Design

The module that owns the concept is the World domain's pipe design risks (`DesignRisks`). Its interface is unchanged: a `PipeLayout` in, a `DesignRiskReport` out, with one more `DesignRiskKind`; `PipePart` gains an optional `TopMetres`. The check lives in `NetworkView` beside the other walks (`Heaps`, a lazy map from heap crown to its numbers, worked out once per network, with `HighestBefore` and `LowestWayToAnInput`), read by `RisksOf` like rule 30's `FeedLineDips`. Deletion test: deleting `Heaps` deletes the kind and nothing else; deleting `TopMetres` would tie the check to the head-lift heights, which a snapshot that doesn't say which way pumps push leaves empty.

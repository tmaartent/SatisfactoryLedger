# 2026-12-15 · Pipes: the pipe result from the pipe layout document

#312 of spec #310. A prefactor: World builds a narrow **pipe layout document** from a snapshot, and one computation takes it and gives the **pipe result** (the pipe design risks of BR-A24 and BR-A25 with their kinds, and the head lift per pipe of BR-A22). The design-risks endpoint and the map's head lifts still answer on request, through this computation; their answers are unchanged (the API contract `api/openapi.json` did not change, and every existing pipe test passes with its assertions).

**Design:** the pipe rules stay in World.Domain. The new seam is `PipeResult.Compute(PipeLayoutDocument)` in **World.Results**, which both World and (from #314) the analysis service can reach; World's side is `PipeLayoutDocument.From(SnapshotDocument)`. The deletion test: deleting `PipeResults` would put the rule calls and the domain-to-document mapping back into two callers (World today, the analysis service in #314), so it earns its place. `SnapshotDesignRisks` and `PipeHeadLifts`, which each built the layout from the snapshot, are gone; the snapshot reading lives once, in `SnapshotPipeLayout`.

## What was built

- **`World.Contracts/Pipes/`** (no references, like the analysis documents):
  - `PipeLayoutDocument`: the parts (kind, place in metres, power, outlet, flow limit, heights, whether a segment or Mk.2), the links, the networks with whether each is a gas line, the ends (with the rate and fluid), the buildings at the ends (id, class, recipe), the known facts, the pieces' heights and pump lifts, the fluid outputs and the end heights. Nothing of the save format: heights and places are already in metres.
  - `PipeResult`: the risks (kind, piece, place, machines, numbers, placement), every kind with its title, summary, pages, count and whether it was checked, and the head lift of every curved pipe.
  - Their own copies of `DesignRiskKind`, `HeadLiftStatus`, `SecondaryOutputPlacement`, `KnownPipeFacts`, `PipePartKind`.
- **`World.Results/PipeResults.cs`:** `PipeResult.Compute(layout)` turns the document into the domain's `PipeLayout`, runs `DesignRisks.Find` and `HeadLift.Statuses`, and writes the result. Head lifts only when the layout knows the pump direction and the gases, as before.
- **`World/Pipes/SnapshotPipeLayout.cs`:** `PipeLayoutDocument.From(snapshot)`, the code that was in `SnapshotDesignRisks.LayoutOf` and `PipeHeadLifts`, now writing the document.
- **World's answers:** `DesignRisksResponse.From(PipeResult)`; `WorldMap.For` takes the head lifts from the result. The response records now use the contracts' enums (same names, same JSON).
- **`Rate.FromExactString("90/7")`** in the SharedKernel, the reverse of `ToExactString`.
- **Tests:** `DesignRisksTests`, `NeedlessPartsTests` and `HeadLiftMapTests` go through `PipeTestWorld.ResultOf(snapshot)` = `PipeResult.Compute(PipeLayoutDocument.From(snapshot))`, asserting on the `PipeResult`. Two `RateTests` for the exact string.

## .NET notes

- **Static extension members again:** `extension(PipeResult) { public static PipeResult Compute(…) }` in World.Results and `extension(PipeLayoutDocument) { public static … From(SnapshotDocument) }` in World, as `AnalysisDocument.Compute` does. The records live in the contracts, which reference nothing; the code that builds them lives where its inputs are. Java has nothing like it: there it would be a `PipeResults.compute(layout)` utility class.
- **Two enum copies mapped by name** (`Enum.Parse<TTo>(value.ToString())`), new primer row.
- **An ambiguous name (CS0104):** `PipeLinkDocument` exists in both `World.Snapshots` and `World.Contracts.Pipes`; `SnapshotPipeLayout` names the one it means with its namespace.

## Technical choices to overrule

- **Rates travel as exact strings** (`"90/7"`, `Rate.ToExactString`), not as doubles like the flow network: the pipe rules compare rates exactly (ADR-0004), and a double could tip a "near the limit".
- **The result holds the kinds' titles, summaries and pages**, and the numbers already in their units, so a stored result is the whole answer (#314) and an endpoint only copies it. A change to a kind's text then needs the pipe result's version raised.
- **The buildings at the pipe ends** travel in the layout document (id, class, recipe), only so the result can name a risk's machines.
- **No JSON (`ToJson`/`FromJson`) on the two documents yet:** nothing in `src/` calls it until #314 sends them over HTTP.
- **The map works out the whole pipe result** to show the head lifts, design risks included, until #314 stores it: slower on a big world in the meantime.
- **`SnapshotDesignRisks.NumberOf` stays** as a one-line adapter for the rail design risks and train risks, which use it; #311 is changing the rail code in parallel and can call `PipeResults.NumberOf` directly.

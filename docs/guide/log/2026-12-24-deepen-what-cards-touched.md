# Deepen what the review's cards touched (#459)

Ticket #459 of spec #449, the last of the run on the architecture review of 2026-12-24. It starts from the *Shortcuts* of the run's step logs, does those that stay inside what the run touched and change nothing the owner sees, and cards the rest. Then it closes the reviews of 2026-12-24 and 2026-12-22.

## What was built

**The simulation asks the network what a connection carries.** `World.Simulation/ItemsOnConnections.cs` kept its own copy of the rule (`_carries`, `CarriesOf`, `CarriedBetween`, `CanCarry`) and its own list of each node's outgoing connections (`_out`). `FlowNetwork.CanCarry(edge, item)` and `FlowNetwork.OutOf` are now `public`, and the copy is deleted. The simulation's tests are unchanged and pass.

**A risk family without a rank gets its report from one place.** `World.Domain/Risks/DeclaredRiskOrder.cs` (new): `DeclaredRiskOrder.Checked(risks, notChecked)` lists every kind in the order the enum declares it, with its count and its own *not checked because*, and keeps the risks as found. `RiskKindRanking.Checked` counts through the same code (`DeclaredRiskOrder.Counted`) after ranking. `DesignRisks.Find` (the pipes) no longer counts per kind itself.

**The design risks drawn while their tab is open.** `riskOfTheOpenTab` (`risks/risk-choice.ts`) gains `drawn`, beside `lit`: the design family's shown risks while its tab is open, and none behind another tab. A design family hands it `shown`. The pipes (`pipeRiskChoice`, so the map and 3D) and the vehicle paths (`vehicleRisks`) read `drawn()`, so `pipe-risks-on-the-map.ts`, `area/pipe-risks-in-the-scene.ts` and `vehicles-on-the-map.ts` no longer read the open tab. The 3D pipes still draw nothing while a factory is being defined.

**One screenshot of a chosen risk's card.** `rail-design-chosen-risk` and `train-risk-card` (both from #457) were near-identical, and `pr-evidence.sh` refuses such a pair. `train-risk-card` is gone from `e2e/rails.spec.ts`: `train-risk-picked` already shows the Trains tab with its card, and its assertions stay.

Files: `World.Domain/Flow/Objects/FlowNetwork.cs`, `World.Simulation/ItemsOnConnections.cs`, `World.Domain/Risks/DeclaredRiskOrder.cs` (new), `World.Domain/Risks/RiskKindRanking.cs`, `World.Domain/Pipes/DesignRisks.cs`, `web/src/app/world/risks/risk-choice.ts`, `design-risks/pipe-risk-choice.ts`, `design-risks/pipe-risks-on-the-map.ts`, `area/pipe-risks-in-the-scene.ts`, `vehicles/vehicle-risks.ts`, `vehicles/vehicles-on-the-map.ts`, `web/e2e/rails.spec.ts`; the reviews `docs/architecture/reviews/2026-12-24.md` and `2026-12-22.md`.

## .NET points worth noticing

- **A generic and a plain type may share a name.** C# tells `RiskReport<TKind, TRisk>` and a static `RiskReport` apart by their number of type parameters, as `Tuple` and `Tuple<T1>` are; Java allows only one class of a name per package. Here the one-type-per-file rule (SA1649) wants both in `RiskReport.cs`, so the factory got its own name. In the primer.
- **`internal` to `public` is the whole seam change.** `internal` is Java's package-private, but per assembly (project), not per package. The simulation is another assembly, so it couldn't call `FlowNetwork.CanCarry` and copied it. `InternalsVisibleTo` would have opened every `internal` member to it; making the two members `public` opens only those.

## Design

- **What a connection carries** is owned by `FlowNetwork`. Its interface grows by `CanCarry(edge, item)` and `OutOf`, which the solver and `FuelBelts` already used. Deletion test: the simulation's copy was the second adapter of the same rule; deleting it removes a place where the two could disagree.
- **The risk report of a family** is owned by `World.Domain/Risks`. `DeclaredRiskOrder` is its second way in, beside `RiskKindRanking`. Deletion test: delete it and the count per kind is written again in the pipes, as it was.
- **What a risk tab draws** is owned by `riskOfTheOpenTab`. Its interface grows by `drawn`; it hides the open-tab rule for the drawn risks as it did for the lit one. Deletion test: delete `drawn` and the rule comes back in three page modules.

## Shortcuts

Every shortcut of the run's step logs, done or carded. A carded one is in *Carried to the next review* of the 2026-12-24 review.

| Shortcut | From | Done or carded |
|---|---|---|
| The simulation keeps its own copy of what a connection carries | [could bring beside the solver](2026-12-24-could-bring-beside-the-solver.md) | Done |
| The pipes build their kind counts beside the ranking | [pipe risks shared](2026-12-24-pipe-risks-shared.md) | Done |
| Which design risks are drawn while their tab is open is read from the open tab | [risk tabs once](2026-12-24-risk-tabs-once.md) | Done |
| The map's chosen pipe risk card is written inline | [pipe risks shared](2026-12-24-pipe-risks-shared.md) | Done by #457 (`design-risks/pipe-risks-tab.ts`) |
| The map says *In: / Out: / Holds:*, 3D *Holds / Waiting to leave / Holds* | [3D Info through the module](2026-12-24-3d-info-through-the-module.md), [what a building says](2026-12-24-what-a-building-says-on-the-map.md) | Carded: changes what the map shows, the owner's call |
| The map writes its own limit line with `limitText`; 3D the module's `why` | the same two logs | Carded: the map's tooltip is HTML text, 3D lays out parts with icons; one wording changes how the tooltip looks |
| The 3D page joins findings, owners and bottlenecks for the colours | [3D Info through the module](2026-12-24-3d-info-through-the-module.md) | Carded: asking `buildableText` per building would build every line of text on each recolour; the deep version gives the module a cheap *looks* per piece, used by the map's colours too |
| The arrangement reads a ready analysis of any version | [analysis stored kind](2026-12-24-analysis-stored-kind.md) | Carded: an outdated analysis would answer 409, the owner's call |
| A failed analysis row of version 0 shows *pending* | the same log | Carded: changes what a snapshot shows |
| The forward machinery for the turn of each stays in the solver | [could bring beside the solver](2026-12-24-could-bring-beside-the-solver.md) | Carded: needs a second seam in `SendAsked`, which #458 ruled out |
| An unreliable figure is not made better | the same log | Carded: the owner decided it stays |
| The touch hint names no pieces | [layers say their pieces](2026-12-24-layers-say-their-pieces.md) | Carded: changes what the page says |
| Holding to the map picture stays outside `mapView` | [one module owns the map view](2026-12-24-one-module-owns-the-map-view.md) | Carded: changes when the view lets go on a resize, which the tall-screen journeys show; wants its own tests |
| `removeMapWorkingAroundLeafletZoomTimer` is the page's | the same log | Carded: it belongs with the map's life, which has no module yet |
| `PipeRisk` copies two fields onto each wire risk | [pipe risks shared](2026-12-24-pipe-risks-shared.md) | Carded: the deep version changes the pipes' answer |
| The vehicles build their two choices apart | [risk tabs once](2026-12-24-risk-tabs-once.md) | Carded: `vehicleChoice` holds the listing, route and standing too, made with page-specific inputs |
| The chosen risk's card sits at the top of a long tab | the same log | Carded: a layout choice for the owner |
| The vehicle details still say *which hands out …* | [station says the analysis](2026-12-24-station-says-the-analysis.md) | Carded: changes what the details say |
| `describeRefuelling` stays in `map-model.ts` | the same log | Kept, as that log says: the two refuelling sentences mirror each other |
| `ToWorldGraph` builds its own vehicle path layout | [truck station one layout](2026-12-24-truck-station-one-layout.md) | Carded: both already call `DocumentToVehiclePathLayout.LayoutOf`; one layout per snapshot means handing it through the graph's builder, outside what the run touched |
| The factory line stays the map's | [what a building says](2026-12-24-what-a-building-says-on-the-map.md) | Kept: it says what a press does on the map |

This step leaves no new shortcut.

## Technical choices to overrule

- **`FlowNetwork.CanCarry(edge, item)` and `OutOf` made `public`**, rather than `InternalsVisibleTo` for the simulation, which would open every `internal` member.
- **The name `DeclaredRiskOrder`**, a static class beside `RiskKindRanking`, rather than a static `RiskReport` (file name clash) or `RiskReports` (taken by `World.Results`).
- **`drawn` on `riskOfTheOpenTab`**, with `shown` optional on the design family: the rails' design risks hand it too, through `riskChoice`, but don't read it.
- **Which screenshot stays:** `rail-design-chosen-risk`, since `train-risk-picked` already shows the Trains tab with its card.

## Tests

- **New:** `World.Domain.Tests/Risks/DeclaredRiskOrderTests.cs` (*a family without a rank lists its kinds as declared and its risks as found*); `risks/risk-choice.spec.ts` *draws the design risks it shows while their tab is open, and none behind another tab*.
- **Changed:** `vehicles/vehicle-risks.spec.ts` hands the design family its `shown`.
- **Moved:** none. The pipe tests of `DesignRisks` and the simulation's tests pass unchanged through the new seams.
- **Screenshot dropped:** `train-risk-card` (`e2e/rails.spec.ts`).

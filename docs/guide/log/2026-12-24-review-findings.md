# 2026-12-24: the code review's findings on spec #449

Branch `fix/449-review-findings`, off `feat/449-deepening-cards`. One commit per finding.

## What was done, per finding

**a. The pipe card is the shared chosen-risk card.** `design-risks/pipe-risks-tab.ts` wrote its card inline with its own `ChosenPipeRisk`. It now puts in `<app-chosen-risk kind="pipe design risk">`, as the rail, train and path tabs do. `pipeRiskChoice().details` is a `ShownRisk`: the piece is its `place`, the machines are its `about`, and its numbers go in a new optional `numbers` (one line each). `RiskDetails` leaves out an `order` or `summary` that is empty, so the pipe card still says what it said: title, piece · machines, numbers, See in 3D on the map, Clear. Two things look a little different: the machines are no longer muted, and the margins are the shared card's. The `:host-context(.chosen-risk)` style in `RiskDetails` was dead code (only the old pipe card had that class, and it didn't use `RiskDetails`), so it is gone.

**b. The vehicles use `riskChoice`.** `vehicles/vehicle-risks.ts` became `vehicles/vehicle-risk-choice.ts`, and `vehicleRisks` is gone (it was a middle man). `vehicleRiskChoice(view)` loads the fleet and the path design risks, hands both to `riskChoice`, and builds `VehicleChoice` and `PathDesignChoice` from what `riskChoice` gives back. Both pages make all of this with one call. `vehicleChoice` and `pathDesignChoice` no longer build `designRiskChoice` or `underOneRiskChoice`, and they lose the `choose` that only `vehicleRisks` called. `riskChoice` also hands out `untickedDesignRisks`, `shownDesignRisks` and `drawn`. For the scene, the area filter of the design risks is the area's own `holds`.
- `riskOfTheOpenTab`'s `design.shown?` is now required, since both callers (`riskChoice` and the pipes) pass it. `underOne?` stays optional, because the pipes have no risks under a chosen one.
- `pipeRiskChoice`'s `kept?` stays optional. It has two callers: the map, which keeps every risk, and the scene, which keeps those in the area.
- `underOneRiskChoice` is no longer exported.

**c. `area-page.ts` joins no finding.** `areaInTheScene` takes `analysis` and `factories`, and works out the findings by machine, the owners (`machineOwners`) and the set of bottleneck belts itself. These only ever served its colours. `area-page.ts` lost all three computeds.

**d. Page evidence for #457.** `vehicle-paths.spec.ts`: on the map's Vehicles tab, *See in 3D* is on the chosen risk's card, and the tab has only that one. `vehicle-paths-3d.spec.ts`: the same on the map before the link is followed, and none in the 3D Vehicles tab. `rails-3d.spec.ts`: no *See in 3D* in the 3D Rail design and Trains tabs. The pipe tab in 3D was already asserted. No new screenshot: the changed views are the existing `vehicle-risk`, `risk-focus` and `risk-framed-in-3d`, retaken.

**e. #455.** The old cargo walk (`WorldGraph.LinesInto`) went upstream through pipes but took nothing from them: in the world graph, a pipe's `Carrying` is empty. `TruckStationsInTheFlow` walks past pipes and drops their contents, which is the same behaviour. A new test pins it down: `What_a_pipe_into_a_truck_station_holds_is_not_brought_but_what_lies_behind_it_is`.
- The duplicated shape now has one owner. `Holding.Of(stock)` (Domain) gives the items a stock holds some of, and is used by both `FlowUnknownSource.Holds()` and `StationCargo.HeldAt`. Tested in `HoldingTests`.
- `LinesUpstream.Into` did not know about sorters. Both callers, `WorldGraph.LinesInto` and `TruckStationsInTheFlow`, wrote "a line before a sorter" themselves. `Into` now takes `sorts` and `pastSorters`, so the stop-at-sorters rule lives in one place.

**f. Small.** `MapView.highlight` takes a `ViewAsked`. In `map-view.ts`, `Why` is now `Ask` (the kinds of view the map is asked for), `before` is now `lastAsked`, and `why`/`reason` are now `strongest`/`ask`. `ResultKinds.cs` got its missing space.

**Left as asked:** #450's template branching on the pressed kind, #458's pass in the solver, and the node-type switches in `FuelBelts`/`FlowNetwork`.

## Tests moved

- `vehicles/vehicle-risks.spec.ts` became `vehicle-risk-choice.spec.ts`. It now tests the real choice against a fake `Api` instead of stubbed signals. It also took over the map spec's "two legs of one vehicle" link tests, which called `VehicleChoice.choose`, now gone.
- `vehicle-choice.spec.ts` builds its choice through `vehicleRiskChoice`.
- `vehicles-in-the-scene.spec.ts` asks the scene's `choose` with a tab instead of `design.choose`/`choice.choose`.

## .NET points

- **Generic math.** `Holding.Of<TAmount>(...) where TAmount : INumber<TAmount>` compares `entry.Value > TAmount.Zero` for `decimal` and `double` alike. Java can't do this: it has no static members on a type parameter, so you'd write two overloads. Added to the primer.

## Design

- The vehicles' risk choice is owned by `vehicleRiskChoice`. Its interface is `{ choice, design, lit, drawn, choose }`, and it hides the two loads and how they are joined into `riskChoice`. Deletion test: delete it, and both pages would wire fleet, design risks, `riskChoice`, `vehicleChoice` and `pathDesignChoice` again by themselves.
- `areaInTheScene` takes raw answers and owns what its colours mean.
- `Holding` is small, but it is the one owner of "what a stock holds". Deletion test: its two callers would each write the filter again.

## Shortcuts

- On a phone, the `vehicle-risk` evidence shot scrolls the card so far that its heading and *See in 3D* sit under the sheet's header. This was so before this step; the e2e only asserts the link. Deep version: the tab scrolls the card's top into the free part of the sheet. Not done here because it is layout, outside these findings.

## Technical choices to overrule

- The pipe card keeps its content but takes the shared card's look (machines not muted, shared margins), rather than a pipe-only variant of `ChosenRisk`.
- `ShownRisk` gained `numbers?` instead of folding numbers into `sticksOut`. `RiskDetails` now hides an empty `order`/`summary`.
- `riskChoice` exposes `untickedDesignRisks`, `shownDesignRisks` and `drawn` flat, beside its other members, rather than as `design`/`underOne` sub-objects. This leaves the rails' API untouched.
- `vehicleChoice(of, fleet, risks)` and `pathDesignChoice(designRisks, risks)` stay exported. They are only called by `vehicleRiskChoice`, and kept as functions so each file still owns its shape. `listedIn(area)` is shared so the list and the choice filter vehicles alike.
- `Holding` is a static class in `SatisfactoryLedger.World.Domain`, not a member of a stock type. The two stocks are different dictionaries (`decimal`, `double`).
- The full e2e run's first attempt failed once (tablet, `pipe-design.spec.ts:296`, the Pipe design button never stable). Twelve repeats of that test passed, and the second full run passed. I read it as a starved machine on the first page load.

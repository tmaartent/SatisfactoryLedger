# Step 2026-12-22 · Deepening what spec #402 touched

**Goal:** ticket #412, the last of spec #402 (CLAUDE.md, *Deep modules*). It starts from the *Shortcuts* of the spec's eight step logs, then goes over the spec's whole diff against `origin/main` in the `codebase-design` vocabulary (*The design pass* below). The owner's comment on #412 adds one: a truck station where no vehicle refuels must not start its trace as *no drone refuels here*, and the Assistant's evals run for it. Branch `feat/412-deepen-vehicles`, from `feat/402-vehicles-on-the-map`.

## What was built

- **No vehicle refuels here** (`fix(world)`): `FuelBurn.NoOneRefuels` is now a closed pair, `NoDroneRefuels` and `NoVehicleRefuels`. Refuelling says which (`OfDronePorts`, `OfTruckStations`), the blockage trace starts each with its own cause (`TraceCause.NoVehicleRefuels`, wire `noVehicleRefuels`), and the MCP answers word it *no vehicle refuels here*, which `trace_downstream`'s description explains beside the drone cause. BR-A21 and the glossary's *Cause* entry name it, with its plain words. The web's trace starts and the eval set (a case *no vehicle refuels here*, a truck station built in `SmallWorld`) know it.
- **Four eval runs** (`test(evals)`): the whole set, for two wordings of the description, for none, and for the first wording again, which is the new baseline. See *Eval*.
- **A stop whose path node is gone** (`fix(world)`): the reader kept only the stops whose GUID named a path node. It now keeps every stop, under its GUID when no node has it, so the route has no way to or from it and no length, instead of skipping it.
- **One path Info panel** (`refactor(web)`): the map uses `VehiclePathInfo`, as the 3D view does.
- **Truck station findings on the web** (`feat(web)`): `refuellingFindings` and `describeRefuelling` in `map-model.ts` take a drone port's or a truck station's finding. A truck station's tooltip on the map and its 3D Info panel say *Vehicles burn … /min · gets …* or *No vehicle refuels here: its … burns nothing*.
- **One route ribbon in 3D** (`refactor(web)`): `routeRibbon` in `area/ribbon.ts` holds the width, lift, merge and render order the trains' and the vehicles' routes shared.
- **One route outline and stop marker on the map** (`refactor(web)`): `world/route-on-the-map.ts`; the rail layer and the vehicle layer give it their curves, pane, weight (21 and 15 px, as before) and stop places.
- **The design pass** (six `refactor(…)` commits; behaviour stays, and `api/openapi.json` with it):
  - `Refuelling` answers who stops and refuels: `Vehicle.StopsAt`, `TruckStation.RecordOf`, `Refuelling.RefuelsAt` and `OnlyFuelAt`. The results no longer look at docking nodes or gather fuels.
  - `SavedProperties` (save reader) reads an object path, an inventory and a curve for both `SaveFileReader` and `VehiclePathsFromSave`, which each had some of it.
  - `PointInMetres.OfCentimetres` replaces four conversions; `SavedRailLayout.Centimetres` is the one way back, `DocumentToLayout.CurvePointOf` and `RailShapes.Answered(CurvePoint)` the one curve point each way.
  - `StoredAnswers.AnswerAsync` turns a stored result into ready, pending, failed or not found for the rails, rail design risks, vehicles and design risks endpoints.
  - `LayerMaterials` holds the 3D materials the rails and the vehicle paths each cached. `mergedPieces` and `mergedPieceHit` hide where a piece starts in a merged mesh, for the rails, the vehicle paths and the conveyors.
  - `PathLook.showsWay` was always true and is gone; `FitVisible` moved from the rails to `route-on-the-map.ts`, which both layers use.
- **The map answer's description** (`docs(api)`) names a truck station's refuelling and the vehicles that stop there.
- **Tests:** `BlockageTraceTests.Fuel_for_a_truck_station_where_no_vehicle_refuels_starts_there`; `TraceToolsTests.Words_a_truck_station_where_no_vehicle_refuels_by_the_vehicles_not_the_drones`; `SavedVehiclePathsTests.A_vehicle_keeps_a_stop_whose_path_node_is_gone`; `map-model.spec.ts` *a truck station in the model (BR-A28)*; `trace-starts.spec.ts` for the new cause; the map journey in `e2e/vehicle-paths.spec.ts` goes on to IO IN's tooltip with the layer hidden, shot `truck-station-tooltip` (desktop only; a touch screen has no hover); the 3D journey in `e2e/vehicle-paths-3d.spec.ts` ends on a pressed truck station whose Info panel says *No vehicle refuels here*, on every device, shot `truck-station-in-3d-info`; `merged-pieces.spec.ts` now tests the mesh and its hit instead of the two index functions.
- **Tests renamed, none moved:** `RefuellingTests.A_truck_station_where_its_vehicles_only_dock_is_one_where_no_one_refuels` and `A_truck_station_no_vehicle_stops_at_is_one_where_no_one_refuels` end in `…_no_vehicle_refuels`. `describeDronePort` is now `describeRefuelling`, its two tests in the same describe.

## Eval

The whole set ran four times: for two wordings of `trace_downstream`'s description, with the vehicle cause left out of it, and for the first wording again on the final code. **The owner's final decision: the first wording stays, and its scores are the baseline.** Without the wording the scores are as low, and the new case is 0 of 3 faithful.

- **First wording** (`runs/2026-12-22T11-57-07Z.json`): each cause with its own explanation, *(a drone port has the item in its fuel slot, but no drone refuels there, so it burns none)* and the same for a truck station.
- **Second wording** (`runs/2026-12-22T13-24-49Z.json`): *no drone refuels here or no vehicle refuels here (a drone port or truck station has the item in its fuel slot, but burns none)*.
- **Left out** (`runs/2026-12-22T13-52-05Z.json`): the description as it was before #412.
- **First wording again, the baseline** (`runs/2026-12-22T13-57-22Z.json`): the same prompts as the first run, by fingerprint. The first run itself couldn't serve: the guardrail holds the newest run to the baseline and to the current prompt, and the newest was the run without the wording.

| | Before #412 (2026-12-09) | First wording | Second wording | Left out | First again, the baseline |
|---|---|---|---|---|---|
| *names*, whole run | 96 % (55 of 57) | 95 % (57 of 60) | 93 % (56 of 60) | 95 % (57 of 60) | 95 % (57 of 60) |
| *sentences*, whole run | 96 % (55 of 57) | 87 % (52 of 60) | 90 % (54 of 60) | 88 % (53 of 60) | 97 % (58 of 60) |
| *cause*, whole run | 89 % (51 of 57) | 90 % (54 of 60) | 90 % (54 of 60) | 88 % (53 of 60) | 83 % (50 of 60) |
| *names*, same seven cases (confirm run) | 90 % | 86 % (86 %) | 81 % (86 %) | 86 % (none made) | 86 % |
| *sentences*, same seven cases (confirm run) | 95 % | 95 % (90 %) | 95 % (95 %) | 95 % (none made) | 90 % |
| *faithful*, same seven cases | 57 % (12 of 21) | 57 % (12 of 21) | 52 % (11 of 21) | 52 % (11 of 21) | 52 % (11 of 21) |
| *next step follows*, same seven cases | 67 % (14 of 21) | 52 % (11 of 21) | 52 % (11 of 21) | 57 % (12 of 21) | 67 % (14 of 21) |
| The new case: *cause* / *faithful* / *next step follows* | not in it | 3 / 3 / 0 of 3 | 2 / 2 / 2 of 3 | 3 / 0 / 0 of 3 | 3 / 2 / 1 of 3 |

The seven cases are the downstream ones, whose prompt both wordings changed. With the cause left out their prompt is that of the run before #412 again, so in that column they show how far the numbers move with no change; they are judged there only to stand beside the others. The last run's confirm run was over eight cases, the new one with them, against the run without the wording: *names* 88 %, *sentences* 100 %.

- **Verdict on the wordings: drop, for both**, against the run before #412: *names* fell and fell again in the confirm run, and *next step follows* fell. The second is dropped against the first run too.
- **Verdict with the cause left out: keep**, but an empty one: only the new case's prompt differs from the run before #412, and that run doesn't have the case, so there is nothing to compare.
- **Without the wording the new case got worse, and the code checks don't see it.** All three answers pass every check, and all three are unfaithful: they put drones at the Truck Station (*lacks a drone to refuel there*). The first wording had three faithful answers, the second two. The description still explains the drone cause, which is likely where the drones come from; that wasn't tested.
- **Verdict on the first wording again: keep, on the judgements**, against the run without it: over the eight cases *faithful* rose (46 % to 54 %), *next step follows* rose (50 % to 63 %), and *sentences* fell but not again in the confirm run. The two runs of the same prompt differ: *cause* is 83 % after 90 %, on *two starts* and *generators: fuel generator* (three of three each), and the new case is 2 of 3 faithful after 3 of 3 (its third answer has the vehicles transport the fuel). One run is a rough measure.
- **The guardrail is green**, on the new baseline: *names* 95 % and *cause* 83 % are lower than the baseline of 2026-12-09 (96 % and 89 %), *sentences* is 97 % after 96 %.
- **How the verdicts were taken:** the tool compares with the newest committed run before it, which would be a dropped one, a lower bar. So the earlier #412 runs were set aside while the second and third ran and while their verdicts were taken, then put back unchanged. The fourth was compared with the third, with every run in place.

## .NET points

- A nested `abstract record` inside the closed `FuelBurn`, with its own private constructor, closes a set inside the set: `case FuelBurn.NoOneRefuels nobody` still matches both kinds (primer, *A closed set inside a closed set*).

## Design

- **Refuelling** owns who refuels, so it says which kind no one is; the trace only maps the kind to its cause. Deletion test: without the pair, the trace would need the buildable's class name, which the world graph doesn't hold.
- **`refuellingFindings`** is the one place both finding lists meet on the web; the map page and the area page only look up by id.

## The design pass: what it covered

The spec's diff against `origin/main` in `src/` and `web/src` was read, the generated API client aside; test files only where a refactor touched them.

| Part | Outcome |
|---|---|
| Domain: paths, networks, routes, refuelling, traces | Deepened: refuelling |
| Save reader | Deepened: `SavedProperties` |
| Contracts, results, stored snapshots | Deepened: the conversions; carded: the two findings |
| API | Deepened: `StoredAnswers`; the map's description |
| Analysis service | No change; carded: `Refuelled(…, atTruckStations)` with the two findings |
| MCP answers and tools | No change |
| Web map, looks, choice, tabs | Deepened: `PathLook`, `FitVisible`; carded: the key swatches |
| 3D view | Deepened: `LayerMaterials`, `mergedPieces`; carded: the pressable layers |

- **Two readers of an object path:** `ObjectPath` keeps an empty path as the save has it, `LinkedPath` calls it none. Merging them would change what an empty inventory path reads as, so both stay, in one home.

## Shortcuts, per step log

| Shortcut | From | Done or carded |
|---|---|---|
| A truck station starts a trace as *no drone refuels here* | truck station fuel (#407) | Done, with the eval run |
| Truck station findings not shown on the web | #407 | Done |
| A stop whose GUID names no path node is dropped by the reader | #405, #408 | Done |
| The path Info panel markup in two places | #410 | Done |
| The map's route outline and stop numbers copy the rail layer's | #409 | Done |
| The 3D route ribbon repeats the trains' | #411 | Done |
| The area view names each pressable layer (`rails`, `vehicles`) | #410 | Carded below: two layers, the log's own rule is that a third earns it |
| The `/map` answer grows with every curve point | #405 | Carded below |
| Recorded e2e answers edited or added by hand, not by `record-e2e.sh` | #405, #406, #407, #408 | Carded below: this worktree's AppHost would have to run beside the owner's |
| No fuel mark on a station; Info without its vehicles and fuel | #406 | Already done by #407 and #408 |
| A vehicle's error read but not shown | #407 | Already done by #408 |
| The vehicles' swatches through `trainColours` | #408 | Already done by #409 (`routeColours`) |
| `offersTab` decided apart on the map and in 3D | #411 | Kept: their rules differ |

## Cards for the next review

The newest review (2026-12-18) is closed, so the cards are here:

- **`DronePortFinding` and `TruckStationFinding`** are near-identical types for sibling kinds (*One shape per concept*): one finding with its kind would take both, and the web's `RefuellingFinding` union would go. `SnapshotAnalysis.Refuelled` would lose its `atTruckStations` flag, which builds the finding twice. It changes the analysis answer's shape.
- **The area view's pressable layers** are named one by one in `AreaView` (`rails`, `vehicles`); a list of layers with `hitBy`/`letGo` pays at a third.
- **The 3D material caches** in `area-in-the-scene.ts` and `design-risk-highlights.ts` work as `LayerMaterials` does, with other options; one home would need those options in its interface.
- **The `/map` answer's curves**: 426 kB for 189 paths with three tangents per point; send them sampled or without tangents if a big world loads slowly.
- **The Assistant's scores have dropped since the run of 2026-12-09, in cases with an identical prompt.** In the run without the wording, 16 of the 57 answers with the same prompt fail a check, where 10 did. In the baseline run, *cause* passes 29 of 36 answers of the cases #412 never touched, where 33 did. The cause isn't measured: a few runs of one unchanged prompt would tell the model's noise from a real change.
- **The path key swatches** are written out twice, in the map page's and the area page's template and stylesheet, with heights and margins of their own: one small component would take both.
- **Record the e2e answers anew** with `record-e2e.sh`: the Truck Test World's answers were made by throwaway tests and hand edits through the spec.

## Technical choices to overrule

- **A gone stop's id is its GUID**, so it names no node, no station and no path; the Vehicles tab words it as *a path node without a truck station*.
- **No new result or snapshot version** for the kept stop: the snapshot's shape is the same, and a snapshot imported before keeps its stops as read then.
- **The truck station's line in its tooltip and 3D panel** reads as the drone port's: *Vehicles burn {fuel} {n}/min · gets {m}*.
- **The e2e hover** is checked on mouse devices only, and the map is panned with the arrow keys first so the legend doesn't cover the tooltip.
- **One e2e failure seen once**: *factory.spec* *opens the factory on a second tap* on phone-android in the full run; three repeats of it and the vehicle journey passed. It's a double tap on the map, which this branch doesn't change.

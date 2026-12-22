# Step 2026-12-22 · Deepening what spec #402 touched

**Goal:** ticket #412, the last of spec #402 (CLAUDE.md, *Deep modules*). It starts from the *Shortcuts* of the spec's eight step logs, then looks at the spec's diff against `origin/main` in the `codebase-design` vocabulary: after the shortcuts were done, and only the vehicle path layout, refuelling, their results and the web's vehicle choice and map layer, not every file. That look gave cards, no change. The owner's comment on #412 adds one: a truck station where no vehicle refuels must not start its trace as *no drone refuels here*, and the Assistant's evals run for it. Branch `feat/412-deepen-vehicles`, from `feat/402-vehicles-on-the-map`.

## What was built

- **No vehicle refuels here** (`fix(world)`): `FuelBurn.NoOneRefuels` is now a closed pair, `NoDroneRefuels` and `NoVehicleRefuels`. Refuelling says which (`OfDronePorts`, `OfTruckStations`), the blockage trace starts each with its own cause (`TraceCause.NoVehicleRefuels`, wire `noVehicleRefuels`), and the MCP answers word it *no vehicle refuels here*, with one phrase for both causes in `trace_downstream`'s description (reworded after the first eval run). BR-A21 and the glossary's *Cause* entry name it, with its plain words. The web's trace starts and the eval set (a case *no vehicle refuels here*, a truck station built in `SmallWorld`) know it.
- **Two eval runs** (`test(evals)`): the whole set, before and after the rewording, each judged on the eight cases whose prompt changed. See *Eval*.
- **A stop whose path node is gone** (`fix(world)`): the reader kept only the stops whose GUID named a path node. It now keeps every stop, under its GUID when no node has it, so the route has no way to or from it and no length, instead of skipping it.
- **One path Info panel** (`refactor(web)`): the map uses `VehiclePathInfo`, as the 3D view does.
- **Truck station findings on the web** (`feat(web)`): `refuellingFindings` and `describeRefuelling` in `map-model.ts` take a drone port's or a truck station's finding. A truck station's tooltip on the map and its 3D Info panel say *Vehicles burn … /min · gets …* or *No vehicle refuels here: its … burns nothing*.
- **One route ribbon in 3D** (`refactor(web)`): `routeRibbon` in `area/ribbon.ts` holds the width, lift, merge and render order the trains' and the vehicles' routes shared.
- **One route outline and stop marker on the map** (`refactor(web)`): `world/route-on-the-map.ts`; the rail layer and the vehicle layer give it their curves, pane, weight (21 and 15 px, as before) and stop places.
- **Tests:** `BlockageTraceTests.Fuel_for_a_truck_station_where_no_vehicle_refuels_starts_there`; `TraceToolsTests.Words_a_truck_station_where_no_vehicle_refuels_by_the_vehicles_not_the_drones` and a description row; `SavedVehiclePathsTests.A_vehicle_keeps_a_stop_whose_path_node_is_gone`; `map-model.spec.ts` *a truck station in the model (BR-A28)*; `trace-starts.spec.ts` for the new cause; the map journey in `e2e/vehicle-paths.spec.ts` goes on to IO IN's tooltip with the layer hidden, shot `truck-station-tooltip` (desktop only; a touch screen has no hover).
- **Tests renamed, none moved:** `RefuellingTests.A_truck_station_where_its_vehicles_only_dock_is_one_where_no_one_refuels` and `A_truck_station_no_vehicle_stops_at_is_one_where_no_one_refuels` end in `…_no_vehicle_refuels`. `describeDronePort` is now `describeRefuelling`, its two tests in the same describe.

## Eval

The whole set ran twice; the owner asked for the second run, after one rewording of the tool description. The description changes the prompt of every downstream case, so eight cases count as changed; their 24 answers are judged in each run.

- **First wording** (`runs/2026-12-22T11-57-07Z.json`): each cause with its own explanation, *(a drone port has the item in its fuel slot, but no drone refuels there, so it burns none)* and the same for a truck station.
- **Second wording** (`runs/2026-12-22T13-24-49Z.json`): *no drone refuels here or no vehicle refuels here (a drone port or truck station has the item in its fuel slot, but burns none)*.

| | Before #412 (2026-12-09, the baseline) | First wording | Second wording |
|---|---|---|---|
| *names*, whole run | 96 % (55 of 57) | 95 % (57 of 60) | 93 % (56 of 60) |
| *sentences*, whole run | 96 % (55 of 57) | 87 % (52 of 60) | 90 % (54 of 60) |
| *names*, pooled (confirm run) | 90 % | 86 % (86 %) | 81 % (86 %) |
| *sentences*, pooled (confirm run) | 95 % | 95 % (90 %) | 95 % (95 %) |
| *faithful*, pooled | 57 % (12 of 21) | 57 % (12 of 21) | 52 % (11 of 21) |
| *next step follows*, pooled | 67 % (14 of 21) | 52 % (11 of 21) | 52 % (11 of 21) |

Pooled is over the seven changed cases the run before #412 has.

- **Verdict: drop, for both wordings**, against the run before #412: *names* fell and fell again in the confirm run, and *next step follows* fell. The second wording is dropped against the first run too.
- **How the second verdict was taken:** the tool compares with the newest committed run before it, which is now the dropped first run, a lower bar. So the first run's file was set aside while the second ran and while its verdict was taken, then put back unchanged. With it in place, `--verdict` compares with the first run and has no confirm run to use.
- **The new case**, *no vehicle refuels here*: the first wording passed every check in three answers, all faithful, none with a next step. The second passed *cause* in two of three; those two are faithful with a step that follows, and the third says the station is full.
- **Where they fall:** *names* fails on *storage container* in lower case, three of three in both runs against two of three before, and once more on a left-out Conveyor Belt Mk.1 in the second. Outside the changed cases, *sentences* falls on *two starts* and *generators: fuel generator*, whose prompts didn't change.
- **The guardrail is red** (`EvalGuardrailsTests.The_committed_results_hold_for_what_the_model_reads_now_and_the_cases`): *names* and *sentences* are below the baseline, which is untouched. **The owner decides.**

## .NET points

- A nested `abstract record` inside the closed `FuelBurn`, with its own private constructor, closes a set inside the set: `case FuelBurn.NoOneRefuels nobody` still matches both kinds (primer, *A closed set inside a closed set*).

## Design

- **Refuelling** owns who refuels, so it says which kind no one is; the trace only maps the kind to its cause. Deletion test: without the pair, the trace would need the buildable's class name, which the world graph doesn't hold.
- **`refuellingFindings`** is the one place both finding lists meet on the web; the map page and the area page only look up by id.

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

- **`DronePortFinding` and `TruckStationFinding`** are near-identical types for sibling kinds (*One shape per concept*): one finding with its kind would take both, and the web's `RefuellingFinding` union would go. It changes the analysis answer's shape.
- **The area view's pressable layers** are named one by one in `AreaView` (`rails`, `vehicles`); a list of layers with `hitBy`/`letGo` pays at a third.
- **The `/map` answer's curves**: 426 kB for 189 paths with three tangents per point; send them sampled or without tangents if a big world loads slowly.
- **Which vehicles stop at a truck station** is worked out three times, twice in `Refuelling` and once in `VehiclePathShapes` (`vehicle.Stops.Contains(station.DockingNode)`): `VehiclePathLayout` holds both lists and could answer it.
- **Record the e2e answers anew** with `record-e2e.sh`: the Truck Test World's answers were made by throwaway tests and hand edits through the spec.

## Technical choices to overrule

- **A gone stop's id is its GUID**, so it names no node, no station and no path; the Vehicles tab words it as *a path node without a truck station*.
- **No new result or snapshot version** for the kept stop: the snapshot's shape is the same, and a snapshot imported before keeps its stops as read then.
- **The truck station's line in its tooltip and 3D panel** reads as the drone port's: *Vehicles burn {fuel} {n}/min · gets {m}*.
- **The e2e hover** is checked on mouse devices only, and the map is panned with the arrow keys first so the legend doesn't cover the tooltip.
- **One e2e failure seen once**: *factory.spec* *opens the factory on a second tap* on phone-android in the full run; three repeats of it and the vehicle journey passed. It's a double tap on the map, which this branch doesn't change.

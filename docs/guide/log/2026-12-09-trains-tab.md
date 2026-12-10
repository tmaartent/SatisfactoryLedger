# 2026-12-09 · Rails: the Trains tab

The fourth ticket of the spec *Rails and trains on the map* (#271), ticket #277. Branch `feat/277-trains-tab`, on the integration branch `feat/rail-map`.

## What was built

Every train is read from the save and listed in a **Trains** tab on the map. Choosing one shows its locomotives and freight wagons to scale, front first, each facing its way, its **train length**, whether it's a **two-headed train**, and its **timetable** stops in order. A train with no timetable, or a single stop, says it has no route.

- **Save reader:** `SavedRails.Trains`: each `BP_Train_C` with its name (`mTrainName`), its vehicles walked from `FirstVehicle` through the parser's `LocomotiveData.Previous/Next` (always the neighbour not yet visited, so a vehicle coupled back to front keeps its place), each one's kind (`BP_Locomotive_C`, `BP_FreightWagon_C`) and facing (`mIsOrientationReversed`, missing when false), and its timetable's `mStops[].Station`: the **train station identifiers**, as saved. Class names in `RailClasses`.
- **Snapshot document:** `RailsDocument.Trains` (`TrainDocument`, `VehicleDocument`), optional, still version 17.
- **Domain:** `Train` (with `LengthMetres`, 16 m per vehicle, and `IsTwoHeaded`: a locomotive facing each way), `Vehicle`, `VehicleKind`. `RailLayout` takes the trains and answers `Trains` and `TimetableOf(train)`: the stops as train stations, through the `TrainStation.Identifier` #276 kept; a stop at an identifier no station has is left out.
- **Endpoint:** `GET …/rails` answers `trains`: `id`, `name`, `length`, `twoHeaded`, `vehicles` (`kind`, `facesBackwards`) and `stops` (`station`, `name`).
- **Web:** `world/rails/trains-tab.{ts,html,scss}` (`TrainsTab`), its own component as the Pipe design tab is: a pill per train in the train's colour (a radio group; a second click lets go), and for the chosen one its heading (`name · N m`, a `two-headed` badge), the vehicles 16 m × 3 px each (`L▶`, `◀L`, `F`, each with a title), and the stops as a numbered list or the no-route line. `map-page` adds the tab (order −0.9, after Info) with the snapshot's own messages: rails not held, no trains, loading, or a failed call.

## How

- **Domain tests** (`TrainTests`) with the rail layout builder, which gains `Train(name, vehicles, stops…)`: vehicles written front first as `"L> F F <L"` (`<` faces backwards), stops by station name (the builder's stations now carry an identifier). One locomotive: 16 m, not two-headed; a locomotive at each end facing out: 64 m, two-headed; the only locomotive facing backwards: not two-headed; locomotives all one way: not; order and facing kept; stops as stations in order; a stop at a station no longer built left out.
- **Reader tests** (`SavedTrainsTests`) on **hand-built parser objects**: none of the three fixture saves holds a train, locomotive, wagon or timetable (checked with a throwaway probe of every object's class, not kept; `The_test_worlds_hold_no_trains` says so). Name; vehicles in order with kind and facing; a vehicle coupled back to front (its `Previous` pointing behind) still in its place; stops as identifiers; no timetable, no stops. The Rail Test World (#270) is where a real save confirms it, `FGRailroadTimeTable`'s layout included.
- **Endpoint tests** (`RailsTests`): a hand-built document with two stations and a train, stored and read back as JSON: vehicles, length, two-headedness, stops with station names; a version 17 document without trains, and an old snapshot, answer none.
- **Unit specs:** `trains-tab.spec.ts` (pills and colours, choosing and letting go, heading, badge, vehicles to scale, stops, both no-route lines); `map-page.spec.ts` (the tab's list, *No trains run in this snapshot*, *This snapshot doesn't hold the rails*; the tab order now has Trains after Info).
- **Page test:** a journey in `e2e/rails.spec.ts` on the pipe test world, whose **rails answer is edited with `page.route`** to add two trains over its three real train stations: *Fluid Express* (locomotive, three wagons, a locomotive facing backwards; Timmersdala, Tilburg, Skövde) and *Shunter* (one locomotive facing backwards; one stop). It asserts nothing chosen at first, Shunter's 16 m, no badge, `◀L` and its no-route line, then Fluid Express's 80 m, badge, five vehicles of one width and its three stops. The old-snapshot journey now also opens the Trains tab. Screenshot `trains-tab`.
- **Recorded answers:** the two `GET …/rails` answers in `web/e2e/fixtures/api.json` got `"trains": []` **by hand**, what the endpoint answers for the two fixture worlds; `recording.spec.ts` checks them against the contract.

## Design

- **The module that owns the concept:** the World module; trains in its domain (`World.Domain/Rails`), held by `RailLayout`, which already held the train stations their timetables stop at.
- **Interfaces:** `RailLayout`'s constructor takes a sixth list (trains) and gains `Trains` and `TimetableOf`. `SavedRails` gains `Trains`, `RailsDocument` an optional `Trains`, `RailsResponse` `Trains`. `RailLayer.draw` is unchanged; `rail-layer.ts` gains `trainColours`/`trainColour`.
- **Room for #278 and #279:** the chosen train is `MapPage.chosenTrain` (a `signal<string | null>`, the train's id), two-way bound to the tab's `chosen` model; the rail layer can read it to draw the route outline, and the window of blocks goes into `TrainsTab` under the stops.
- **Deletion test:** `Train.LengthMetres` and `IsTwoHeaded` earn their place: the room at a signal (BR-A27) compares the length, and a turning loop is needed only by a train that isn't two-headed; without them each risk would count vehicles itself. `TimetableOf` is the one place that turns an identifier into a station; routes (#278) start from it.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A list inside a tuple compares by reference** (primer): a tuple holding a `List<T>` failed `Assert.Equal` with equal elements; the vehicles are asserted on their own. | `List.equals` compares elements. |
| **A parser's polymorphic extra data:** `vehicle.ExtraData is LocomotiveData coupled` tests the type and binds it in one pattern, as `ComponentObject.ExtraData` is the abstract `ExtraData`. | `if (extra instanceof LocomotiveData coupled)` (Java 16+ pattern matching). |
| **A collection expression mixing types:** `[.. stations.Select(station => new ArrayProperties { … })]` fills the parser's `ICollection<TypedData>`; each spread element converts to the target's element type. | `new ArrayList<TypedData>(list)` needs `List<? extends TypedData>`. |

## Web points

| Angular | Java / Spring, TypeScript |
|---|---|
| **`model()` and `[(chosen)]`:** the tab writes the chosen train, the map page owns the signal; the next tickets read the same signal from the rail layer. | A shared `@SessionScope` bean, or a store in TypeScript. |
| **A CSS custom property per element:** `[style.--train]="trainColour(index)"` sets each pill's colour; the SCSS draws its border and, when chosen, its fill from `var(--train)`. | — |

## Technical choices to overrule

- **The train's colour lives in the web** (`trainColours` in `rail-layer.ts`, six colours cycled, by the train's place in the answer), not in the domain as the block colours are: nothing about the layout decides it. The palette is the prototype's cyan and amber plus four more; it repeats from the seventh train.
- **Trains ordered by name**, then id, by the reader, so the pills and colours stay put between imports of one world.
- **Timetable stops kept as identifiers** in the reader and document, and mapped to train stations by `RailLayout.TimetableOf`; a stop whose identifier belongs to no station is left out silently.
- **The vehicle walk** starts at `FirstVehicle` and stops at a vehicle it has seen, a reference it can't find, or an object that isn't a locomotive or freight wagon; `LastVehicle` isn't read. A train whose first vehicle is missing has no vehicles.
- **A freight wagon's facing** is read and answered but not drawn (`F` either way): it changes nothing about the train.
- **No train is chosen** when the tab opens; clicking the chosen pill lets go of it, back to the map with no train chosen.
- **No route** is the tab's own reading of fewer than two stops (from the answer), not a field of the endpoint; #278's route can replace it.
- **Reader tests on hand-built parser objects**, as for signals and buffer stops, since no fixture save holds a train.
- **The page test edits the rails answer** with `page.route` for the trains, and the recorded answers were edited by hand, as *How* says.

## Checks

`check.sh dotnet` ok, `check.sh web` ok, `check.sh e2e` ok (338 passed, screenshot `trains-tab`); `pipe-design.spec.ts` on tablet passed in this run.

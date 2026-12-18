# How trucks drive, dock, refuel and wait in 1.2

Research for [#381](https://github.com/tmaartent/SatisfactoryLedger/issues/381), under the map [#379](https://github.com/tmaartent/SatisfactoryLedger/issues/379). Researched 2026-12-18, for Satisfactory 1.2 (1.2.0.0 experimental 2026-03-17, 1.2.2.2 main 2026-06-02, up to 1.2.5.0 of 2026-11-04). The precedent for trains is [#263](https://github.com/tmaartent/SatisfactoryLedger/issues/263) (`docs/research/train-routing-and-signals.md` on its branch).

**The headline:** 1.2 threw the old system out. Trucks no longer replay a recorded path. They drive on **vehicle paths** the player builds (one-way splines joined at nodes), along a **route** of truck stations, by a shortest-path search, and they **reserve path blocks** at crossings, so roads now have something like a train's path signals, built in and with no signals to place. Old recorded routes are converted to uneditable "legacy" paths on load.

## Sources

Ranked by trust.

1. **The game's own C++ headers** (Coffee Stain's code, shipped to modders in the SML repo): [satisfactorymodding/SatisfactoryModLoader](https://github.com/satisfactorymodding/SatisfactoryModLoader/tree/0170e5feece4bebcb4baa2ec4806587300160285/Source/FactoryGame/Public) at commit `0170e5f` (2026-11-21), the commit #263 read. Read in full: `WheeledVehicles/FGVehicleAutopilotComponent.h`, `FGVehiclePathSegment.h`, `FGVehiclePathNode.h`, `FGVehiclePathValidation.h`, `FGVehiclePathfinding.h`, `FGVehiclePathPreset.h`, `FGWheeledVehicle.h`, `FGWheeledVehicleIdentifier.h`, `FGDockingStationIdentifier.h`, `FGWheeledVehicleProxyActor.h`, `FGTargetPoint.h`, `Buildables/FGBuildableDockingStation.h`; in part: `FGVehicleSubsystem.h`. Headers give types, enums, doc comments, defaults and which fields are `SaveGame`; not the `.cpp` bodies, so a formula is known only from its comment, and a default in a header can be overridden in the game's blueprints.
2. **The game's Docs file** (`en-US.json`), the copy in the repo at `tests/SatisfactoryLedger.Catalog.Tests/Fixtures/en-US.json`. It holds the Fluid Truck and the vehicle path buildables, so it is a 1.2 file. Read: `Desc_Truck_C`, `Desc_Tractor_C`, `Desc_Explorer_C`, `Desc_FluidTruck_C`, `Build_TruckStation_C`, `Build_FluidTruckStation_C`, `Build_VehiclePath_*_C`.
3. **Coffee Stain patch notes**, as the wiki quotes them: [Patch 1.2.0.0](https://satisfactory.wiki.gg/wiki/Patch_1.2.0.0), [Update 1.2 / Patch 1.2.2.2](https://satisfactory.wiki.gg/wiki/Update_1.2), [Patch 1.2.5.0](https://satisfactory.wiki.gg/wiki/Patch_1.2.5.0), [Patch 1.1.0.0](https://satisfactory.wiki.gg/wiki/Patch_1.1.0.0), [Patch 1.0](https://satisfactory.wiki.gg/wiki/Patch_1.0).
4. **The official wiki** (wiki.gg, community-written): [Vehicle Paths](https://satisfactory.wiki.gg/wiki/Vehicle_Paths), [Truck Station](https://satisfactory.wiki.gg/wiki/Truck_Station), [Truck](https://satisfactory.wiki.gg/wiki/Truck), [Vehicles](https://satisfactory.wiki.gg/wiki/Vehicles). As for #263, wiki.gg was read through a page summariser: short quotes are its exact quotes, whole sections weren't read word for word. Parts of the Truck and Vehicles pages still describe the 0.x recorded paths; those are marked.

Tried and not found: a 1.2 statement on fuel per metre (neither notes nor wiki give one); the Patch 1.0 notes mention no wheeled-vehicle change.

## 1. Paths, routes and how a truck finds its way

**Then (to 1.1):** a path was *recorded* by driving it ("Automated routes can be recorded using the self-driving menu", wiki Truck), a linked list of target points each with a wait time and a target speed (`FGTargetPoint.h`: `mWaitTime`, `mTargetSpeed`), replayed in a loop. In 1.2 these are kept only "for compatibility with legacy saves" (`FGWheeledVehicle.h`: `mTargetNodeLinkedList`, `mTargetList`, `mIsLegacyAutopilotEnabled`, all "Deprecated").

**Now (1.2.0.0):** "Vehicle path automation has been completely remade from the ground up with an entirely new system ... you will be able to place down Vehicle Paths from the Transport tab" (patch notes).
- **Vehicle paths** are buildables: an `AFGVehiclePathSegment` is a spline from a start node to an end node (`AFGVehiclePathNode`); a node with more than one arriving or leaving segment is a junction (`IsTrivialPathNode`). Joined nodes and segments form a **path network** (`UFGVehiclePathNetwork`, rebuilt when the topology changes).
- **One-way only:** "all vehicle paths are unidirectional ... bi-directional vehicle paths are not possible" (wiki). In code a segment has a start and an end node; the graph's links are directed (`LeavingConnections`).
- **Path per vehicle type:** Universal, Truck (also Fluid Truck), Tractor, Explorer and Factory Cart paths (wiki; Docs: `Build_VehiclePath_Truck_C`, "Vehicle: Truck/Fluid Truck"). Each segment stores, per vehicle **path preset**, whether that vehicle can drive it (`mValidationData`, `SaveGame`); the network turns that into a traversal mask per vehicle type (`VehicleTypeTraversalMask`).
- **Stations snap onto a path:** "Build a vehicle path first, and then snap a Truck Station to it" (wiki). The station owns a **docking node** in the network (`mDockingPathNode`, `SaveGame`); its identifier stores that node's GUID (`FGDockingStationIdentifier.h`).
- **The route** is a list of station docking-node GUIDs (`AFGWheeledVehicleIdentifier::mVehicleRoute`, `SaveGame`), with the index of the stop it heads for (`mCurrentTargetWaypointIndex`, `SaveGame`). "You need a minimum of two Truck Stations per Vehicle Path" (wiki); fewer gives the error `TooFewStations`. Autopilot is switched on per vehicle (`mIsAutopilotEnabled`, `SaveGame`); "Vehicles cannot be manually driven along vehicle paths" (wiki). After the last stop it goes back to the first (inferred: the route is a list of stops and the wiki speaks of round trips; the `.cpp` isn't public).
- **Pathfinding:** A* over the network (`FGVehiclePathfinding.h`, `FGraphAStar`), from the node the vehicle is at to the next stop's docking node, filtered by the vehicle type's mask. "A vehicle on a vehicle path always tries to find the shortest path to the next stop"; a new shorter path is taken as soon as it's built (wiki). The cost is a per-link `TraversalCost` whose formula isn't in the header; that it is the length is the wiki's word. **No cost for other vehicles or reservations** in the filter, as for trains. The route is planned again when the route or the network's traversability changes (`mCurrentRouteChangelist`, `mCurrentPathNetworkChangelist`, `InvalidateVehicleRoute`).
- **No waits or conditions per stop.** Nothing in the 1.2 headers sets a wait time, "wait until full" or a load rule per stop; the old target points had a wait time, the new route has only station GUIDs. A truck docks, runs one load/unload cycle and leaves (section 2).
- **Legacy paths:** "When you load a Version 1.1 (or earlier) game save, every old recorded vehicle path/route will be converted into new path segments", shown purple, and they "remain as an un-editable path" (wiki). In code: `SetLegacyConvertedPath`: "Path validation is disabled, and intersections are not calculated for legacy paths" (`mIsLegacyPath`, `SaveGame`). So two legacy routes that cross don't reserve each other's crossing.

**Can a route be predicted from the save?** Mostly yes, as for trains: the network (segments, nodes, their splines and lengths), the route and the current stop are all saved. The gaps are the cost function (assume length) and ties.

## 2. Docking, loading and unloading

- **One vehicle at a time.** A station holds one docked actor (`mDockedActor`, `SaveGame`). Vehicles behind it stop in the path ("vehicles will simply stop before hitting another vehicle", wiki; section 4).
- **One cycle per stop.** "Truck Stations no longer operate in stacks per minute for loading/unload" (1.2.0.0). "After the 8 second docking time, all non-active stacks are loaded onto the docked vehicle"; "The loading / unloading animation takes 8 seconds" (wiki). The header's default cycle is 10 s (`mLoadUnloadCycleLength{10.0f}`), which the blueprint may override: **8 s is the wiki's number, not confirmed in the code.** The building text "Transfers up to 120 stacks per minute" is "a carryover from the previous system and not actually how they function" (wiki). The vehicle undocks by itself "once the docking sequence is complete" (`ForceUndockActor` comment).
- **Load or unload, not both:** a station is in load mode or unload mode (`mIsInLoadMode`, `SaveGame`); "There is no option to have Truck Stations do both Loading and Unloading in one cycle" (wiki).
- **Capacities** (Docs): Truck 48 slots, Tractor 25, Explorer 12, Fluid Truck 3,200 m³ (one fluid slot). Truck Station 48 slots, 20 MW; Fluid Truck Station 3,200 m³, 20 MW. Both stations have one fuel slot (`mFuelInventorySize = 1`).
- **A truck delivers at most a full load per visit**, so a pair of stations moves at most capacity ÷ round-trip time.

## 3. Fuel

**What a vehicle burns** (Docs file, `FGWheeledVehicle.h`):

| Vehicle | `mManualFuelConsumption` (driven by hand) | `mAutopilotFuelConsumption` (self-driving) |
|---|---|---|
| Truck, Fluid Truck | 75 | 0.05 |
| Tractor | 55 | 0.05 |
| Explorer | 90 | 0.05 |

- Driven by hand, a vehicle burns its power over time: 75 MW for a truck (the wiki's fuel table: coal, 300 MJ, lasts "4.00s").
- **Self-driving, it burns per distance, not per time:** "Fuel consumption of the vehicle per unit of distance travelled in self-driving mode" (`mAutopilotFuelConsumption`), and the getter: "per centimeter of distance travelled with autopilot enabled". The unit is written "MW", which can't be right for energy per distance; read as **0.05 MJ per cm = 5 MJ per metre**, the same for every vehicle type. **The unit is not confirmed**; it is the one reading that makes a truck at highway speed burn near its 75 MW (5 MJ/m × 15 m/s = 75 MW).
- **Uphill counts extra.** Each segment stores a `VirtualPathLength`: "the length of the path with regards to the height difference. Moving uphill will contribute towards more 'distance' travelled than going straight or downhill for fuel consumption calculation" (`FGVehiclePathValidation.h`, `SaveGame` per segment and vehicle preset). The multiplier comes from a curve of climb angle (`VehicleClimbAngleDistanceScaleCurve`) that is in a game asset, not in the Docs file. The network caches it (`FVehiclePathNetworkSegmentData`: "Virtual length of the segment (length with additional multiplier applied based on the average climb angle) for fuel consumption calculation") and has `GetVehicleFuelConsumptionForSegment`: "Calculates fuel consumption in MW necessary for the vehicle of the given type to pass the given segment". So **a trip's fuel is fixed by the route**: 0.05 × the sum of the virtual lengths of the segments it drives, however long it waits. Legacy paths have validation disabled, so whether they carry a virtual length is **not confirmed**.
- **No fuel, no driving:** `mVehicleHasFuel`; the error `NoFuel`. 1.1 added "No fuel" as an Advanced Game Setting, under which vehicles need none (1.1.0.0 notes).

**What a station refuels:**
- "Always refuels vehicles if it has access to a matching fuel type" (Docs, Truck Station). The Fluid Truck Station's text says "Always refuels vehicles to maximum capacity if fuel is available. Fuel types can be prioritised." The wiki: "Vehicles only receive enough fuel to do a full roundtrip using the current automated vehicle route." These disagree on how much; the wiki's line may be from before 1.2 (an 0.x note says the same). **Not confirmed** which holds for a Truck Station in 1.2. It doesn't change the rate in the long run: over many trips a station hands out what the trucks it refuels burn.
- **Replace differing fuel:** a station can throw out a vehicle's fuel of another type and replace it (`mForceVehicleFuelType`, `SaveGame`; the "Replace Differing Fuel" toggle, wiki; added undocumented in 1.2.0.0).
- **The station screen shows the rate.** "The Truck Station UI will show the fuel consumption per minute used by all vehicles on a connected automated vehicle path" (wiki). In code: `GetVehicleFuelConsumptionRate`: "the combined fuel per second for all vehicles that dock to this station, in the fuel type last supplied by the station". It's derived (`Factory_RecalculateDerivedStatistics`, not saved), **from a per-vehicle tracking that is saved** (`mVehicleTracking`, `FDockingStationVehicleTracking`, every field `SaveGame`):

| Field | Meaning |
|---|---|
| `OwnerVehicle` | the vehicle tracked |
| `TimeSinceLastDocking` | seconds since it last docked here |
| `AverageTimeBetweenDocks` | its round-trip time, as seen from this station |
| `AverageItemsTransferredPerDock`, `bHasEverTransferredAnyItems` | items per visit |
| `AverageFuelConsumptionPerDock`, `bHasEverBeenRefueled` | fuel handed over per visit |
| `VehicleInventorySizeLinear`, `VehicleFluidSlotCapacity` | its capacity |

  The averages are running averages: "How much individual vehicle dock weights for vehicle throughput statistics, 0.5 means that a single dock determines 50% of throughput" (`mIndividualDockWeightForStatistics = 0.5`). A station "will stop tracking a particular vehicle if it has not docked again in" 1,800 s of game time (`mStationForgetVehicleTimeout`). The fuel handed over is counted in **items** (`Factory_LoadUnloadVehicleComplete( numItemsTransferred, numFuelItemsTransferred )`), so `AverageFuelConsumptionPerDock` is presumably items; the `.cpp` isn't public.

**The fuel rule this suggests**, to replace BR-A8's "what's left" for truck stations, as BR-A16 did for drones: a truck station burns, per minute, the sum over the vehicles it tracks that it has refuelled of `AverageFuelConsumptionPerDock` ÷ `AverageTimeBetweenDocks` × 60, in the fuel in its slot: the number the station screen shows, read from the save. A station that tracks no refuelled vehicle burns nothing (like BR-A16's port where no drone refuels). The cross-check, computable from the layout: a truck's fuel per round trip = 5 MJ/m × the virtual length of its route ÷ the fuel's energy, handed out by the stations on its route that hold its fuel. Which of those stations gives how much is what the tracking settles; the layout alone doesn't, since every station with a matching fuel refuels. Differences from drones: a drone's trip cost is a fixed formula from the Docs file and the station screen takes the *latest* trip; a truck's comes from the path's virtual lengths and the station keeps a *running average* per vehicle.

## 4. Roads in 1.2: blocks, yielding, deadlock

**Yes, roads now have blocks.** Nothing like it existed before 1.2; the old system had only "a queue system between self-driving vehicles ... so they don't run into each other at Truck Stations" (0.x note, wiki Truck).

- **Path blocks:** each segment is cut into blocks, "a unit of path reservation" (`FVehiclePathBlock`, saved as `mPathBlocks`). "Size of a single vehicle path block relative to the size of the largest vehicle on the path. This must be at least 2" (`mPathBlockRelativeSize = 2`): a block is twice the longest vehicle allowed on that path.
- **Junction blocks:** blocks that overlap blocks of another segment (`OverlappingBlocks`, `SaveGame`; overlap is checked along the splines every 50 cm with the largest vehicle's size plus 25 cm spacing, `mPathOverlapCheckGranularity`, `mPathOverlapVehicleSpacing`). A segment with any is a junction (`IsJunctionBlock`: "it has overlapping segments"). So a junction is wherever paths come close enough for vehicles to touch: a crossing, a merge, a split, or two paths side by side. Legacy paths skip this.
- **Reservations, like path signals:** a vehicle reserves "a sequence of path blocks that should be reserved as a single unit. Path block sequence is a collection of intersection path blocks ending with a single non-intersection path block" (`CalculatePathBlockSequence`). Reserving one block takes an **exclusive** reservation on it and **shared** reservations on the blocks overlapping it (`FVehiclePathBlockExclusiveReservation.SharedReservations`). So it is a train's path-signal chain up to a free block, built in: no signals to place, and the block after the junction must be free to enter it. "While intersections do act similar to Block Signals for Trains, there are differences, as they only care about if a vehicle will collide within the intersection" (wiki).
- **Between junctions there is no block rule:** a vehicle follows the one ahead, slowing to its speed or stopping, keeping 4 m (`CalculateVehicleAvoidanceTarget`, `mAutopilotVehicleAvoidanceSpacing = 400` cm). "Vehicles on vehicle paths don't care about the vehicle ahead of them in a line, but will simply slow and break to avoid a collision" (wiki).
- **Who goes first:** "In most cases the default priority is the vehicle which has been waiting the longest ... In some cases the type of vehicle will determine priority, with Trucks (and Fluid Trucks) having the highest priority, followed by Tractors and Explorers" (wiki). Not in the headers. 1.2.5.0 fixed vehicles "stealing path reservations from vehicles ahead in some situations".
- **Advice:** "build small intersections by placing shorter vehicle path sections" (wiki): a long segment crossing another makes a long junction sequence that one vehicle holds.
- **Deadlock:** a vehicle waiting on a reservation counts its wait (`mTimeSpentWaitingOnCurrentFreeBlock`, `SaveGame`) and is marked `Deadlocked` after 120 s ("The amount of time in seconds it takes waiting on a block reservation for the autopilot to mark the vehicle deadlocked", `mAutopilotWaitTimeToDeadlock = 120`). There is also `CreateExclusiveReservationUnchecked`: "Never fails, reserves even in cases where it is normally forbidden"; whether a deadlocked vehicle forces its way with it is **not confirmed**.
- **Speed:** autopilot speed follows physics in the header (mass, drag, rolling resistance, a tractive-effort curve, braking), limited by path curvature (`mCurvatureSpeedLimitCurve`) and slowing to 2.5 m/s to dock. "Vehicles go the fastest when on a level straight portion ... will slow down when approaching an intersection. The steeper the incline or decline, or sharper a path curve is, the slower the vehicle will go" (wiki). The curves are game assets, not in the Docs file.

## 5. Away from the player

The 1.2 autopilot doesn't drive with physics. It moves the vehicle **along the path spline** (`MoveVehicleAlongSplineOnServer`, position saved as `mCurrentServerPathSegment` + `mCurrentServerVehicleSplinePosition` + `mCurrentServerVehicleForwardSpeed`), all vehicles ticked in parallel. Far from players the vehicle is hidden and a **proxy** drawn in its place: "Vehicle proxy actors are used to represent vehicles moving along their automated path when no players are nearby to reduce the cost of fully simulating vehicle movement" (`FGWheeledVehicleProxyActor.h`; `mIsVehicleInProxyMode`). The movement and the fuel are the same near and far: fuel is taken per distance moved (`mLastTickVirtualMovementDelta`: "Distance that the vehicle travelled last tick for the purposes of fuel consumption calculation"). Only path validation needs the player near: a segment is re-validated only within 150 m, where terrain collision is loaded (`mNetSignificanceRange = 15000` cm). The old system's far-away teleporting between recorded points (0.x) is gone with it.

## 6. The game's own errors and warnings

**Vehicle** (`EVehicleAutopilotErrorStatus`, `FGWheeledVehicleIdentifier.h`; **saved**, `mCurrentAutopilotErrorStatus` is `SaveGame`, unlike a train's error):

| Enum | Meaning |
|---|---|
| `None` | |
| `StationUnreachable` | no path to the next stop for this vehicle type |
| `NotOnPath` | the vehicle isn't on a vehicle path (within 2 m and 10° of one: `mMaxDistanceFromPathToConsiderVehicleOnPath`, `mMaxAngleBetweenVehicleAndPathToConsiderVehicleOnPath`) |
| `TooFewStations` | fewer than two stops (wiki: "a minimum of two Truck Stations") |
| `NoFuel` | out of fuel |
| `Deadlocked` | 120 s waiting on a reservation (section 4); the wiki has a HUD message for it from an 0.x note |

**Station** (`EDockingStationStatus`, `FGDockingStationIdentifier.h`, `SaveGame`): `DSS_Operational`, `DSS_FuelTypeWarning` (presumably a fuel the docking vehicles can't use, or differing; only the name is in the header), `DSS_NoPowerWarning`.

**Path segment** (`EVehiclePathValidationResult`, `FGVehiclePathValidation.h`, saved per segment and vehicle preset with the distance where it fails): `Valid`, `TurnTooSharp` ("a turn that is too sharp for the vehicle to turn with the minimum speed possible"), `NoFloor` ("not close enough to the ground"), `TerrainTooSteep` (over 40° by default, `VehicleMaxClimbAngle`), `StaticObstacle`, `InvalidShape` (hologram only), `SubmergedInWater`. Drawn red in the build gun. Also shown, not saved: a segment that is a **dead end** ("should show as a warning", `bIsSegmentDeadEnd`) and one that is an **intersection** (green). Minimum turn radius is largest for the Truck and Fluid Truck (wiki).

## Not confirmed / disagreements

- **The unit of `mAutopilotFuelConsumption`.** The comments say "MW" per centimetre; 5 MJ per metre is a reading, checked only by the 75 MW sanity sum. Needs a test: drive a truck a measured route and count the fuel.
- **How much fuel a station hands over per visit:** "enough fuel to do a full roundtrip" (wiki) against "to maximum capacity" (Fluid Truck Station text). The long-run rate is the same either way.
- **The station's rate formula:** the tracking fields are saved, but the sum over vehicles of fuel per dock ÷ time between docks is inferred from their names and comments; and whether `AverageFuelConsumptionPerDock` is items or MJ. Checkable against the station screen in game.
- **The docking time:** 8 s (wiki) against the header default of 10 s.
- **The pathfinding cost** (length, per the wiki) and tie-breaks: not in the headers.
- **Vehicle priority at junctions** (longest wait, trucks first) is the wiki's; nothing in the headers.
- **What `Deadlocked` does** beyond the status: forced reservation or just waiting.
- **Legacy paths:** whether they carry a virtual length for fuel, and how converted vehicles queue (no intersections are calculated for them).
- **Round-trip time** isn't computable from the layout without the game's speed curves; it is in the save per station and vehicle (`AverageTimeBetweenDocks`).
- The wiki's Truck and Vehicles pages still quote 0.x notes (recording, "only the proper amount of fuel ... to complete a full trip"); taken as history.

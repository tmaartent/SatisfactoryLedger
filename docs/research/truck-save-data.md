# What a save holds of trucks and their paths

Research for [#380](https://github.com/tmaartent/SatisfactoryLedger/issues/380), under the map [#379](https://github.com/tmaartent/SatisfactoryLedger/issues/379). Researched 2026-12-18. The precedent is [#261](https://github.com/tmaartent/SatisfactoryLedger/issues/261), `docs/research/rail-save-data.md` on branch `research/rail-save-data`.

**The big change first.** Update 1.2 replaced recorded truck paths with **built vehicle paths**: one-way path segments joined at path nodes into path networks, like rails. A vehicle no longer carries its own recorded path of target points with speeds and waits; it has a **route**, a list of path nodes (its stations), and finds the shortest way between them over the shared network. Old recorded paths are converted to segments when a 1.1 save is loaded. So most of the question ("its target points… speeds and waits… whether a path is shared") has a 1.2 answer that's different in kind from 1.0's.

## Sources

Ranked by trust.

1. **The game's own headers**, as published by the modding project: `satisfactorymodding/SatisfactoryModLoader`, `master` at `0170e5feec` (the same commit #261 read), `Source/FactoryGame/Public/`. A `UPROPERTY( SaveGame )` field is written to the save; a field without it is not. Files read: `WheeledVehicles/FGWheeledVehicle.h`, `FGWheeledVehicleIdentifier.h`, `FGVehicleAutopilotComponent.h`, `FGVehiclePathSegment.h`, `FGVehiclePathNode.h`, `FGStandaloneVehiclePathNode.h`, `FGVehiclePathValidation.h`, `FGVehiclePathPreset.h`, `FGVehicleSubsystem.h`, `FGDockingStationIdentifier.h`, `FGTargetPoint.h`, `FGTargetPointLinkedList.h`; `FGVehicle.h`; `Buildables/FGBuildableDockingStation.h` (and its 1.0 version at `8e538e3c81`, for comparison); `Resources/FGVehicleDescriptor.h`. The `Private/*.cpp` files in that repo are empty stubs, so custom `Serialize` bodies aren't there. Asset names come from the repo's `Content/FactoryGame/` list.
2. **Real 1.2 saves, read with our parser fork** through a throwaway dump tool (not committed): the four fixtures in `tests/SatisfactoryLedger.World.SaveFile.Tests/Fixtures/` (save version 60; `Development.sav` and `Generators.sav` hold 2 truck stations, 2 fluid truck stations, their docking nodes, identifiers and path networks, but **no vehicle and no path segment**), and the owner's own world `Clean Stop.sav` (save version 60, build 523335), which holds **one Explorer, driven by hand**, and no truck station. No save read here holds a truck, a tractor, a path segment or a route.
3. **The game's Docs file**, `tests/SatisfactoryLedger.Catalog.Tests/Fixtures/en-US.json` (a 1.2 dump: it has the vehicle path classes): `FGVehiclePathSegment`, `FGVehicleDescriptor`, `FGBuildableDockingStation` entries.
4. **Our parser fork**, `external/SatisfactorySaveNet` at `b85249a` (branch `fix/v1.2`): `ExtraDataSerializer.cs`, `KnownConstants.cs`, `PropertySerializer.cs`, `TypedDataSerializer.cs`, `Abstracts/Extra/VehicleData.cs`.
5. **Other open-source save readers**, to compare: `etothepii4/satisfactory-file-parser` (`9574911981`, 2026-07-26): `SpecialProperties.ts`, `VehicleSpecialProperties.ts`, and its property type list.
6. **The wiki** (satisfactory.wiki.gg): [Vehicle Paths](https://satisfactory.wiki.gg/wiki/Vehicle_Paths), [Truck Station](https://satisfactory.wiki.gg/wiki/Truck_Station), [Vehicles](https://satisfactory.wiki.gg/wiki/Vehicles), [Patch 1.2.2.2 (Update 1.2)](https://satisfactory.wiki.gg/wiki/Update_1.2) (released 2 June 2026, build 491125).
7. **The repo**: `src/Modules/World/SatisfactoryLedger.World.SaveFile/SaveFileReader.cs`, `GameClasses.cs`, `RailClasses.cs`; `docs/domain/business-rules.md` (BR-A8, BR-A16).

## The short answer

- **The road network is all in the save**, as a graph like the rails: path segments (`Build_VehiclePath_*_C`) with their spline, start node and end node; path nodes with their GUID and the segments arriving and leaving; path networks listing their nodes; each truck station's docking node. Segments are **one-way** (start node to end node). Intersections are saved too, as each segment's path blocks and the blocks of other segments they overlap.
- **A vehicle's route is saved, not its path.** On the vehicle's identifier (`FGWheeledVehicleIdentifier`): `mVehicleRoute`, a list of path node GUIDs (its stops), `mIsAutopilotEnabled`, `mCurrentTargetWaypointIndex`. The way between stops isn't saved: the vehicle finds the shortest one. **Speeds and waits per point no longer exist** in 1.2.
- **Paths are shared.** A segment belongs to no vehicle; any vehicle whose type it allows may drive it. Which vehicles drive which segment (`mVehicles`) isn't saved.
- **Unlike rails, the game's verdicts are saved:** each vehicle's autopilot error (`StationUnreachable`, `NotOnPath`, `TooFewStations`, `NoFuel`, `Deadlocked`), and per segment, per vehicle type, whether it can be driven (`TurnTooSharp`, `NoFloor`, `TerrainTooSteep`, `StaticObstacle`, `SubmergedInWater`).
- **Fuel:** a station keeps, per vehicle that docks there, its average time between docks and average fuel per dock (`mVehicleTracking`). That is where a fuel rate can come from. The live rate the station screen shows isn't saved.
- **No road blocks in 1.2.** Nothing a player places blocks a road. Traffic is handled by intersections (path blocks reserved by vehicles, priority by type and waiting time), which have no counterpart to place.
- **The parser reads the generic objects, with one real risk:** `mVehicleTracking` holds a `TWeakObjectPtr`, new in 1.2. Neither our fork nor satisfactory-file-parser knows a `WeakObjectProperty` tag, and our fork **throws** on an unknown property type. If the game writes that tag, a 1.2 save where a truck has docked can't be read at all. Not confirmed either way: no save read here has a truck that docked.
- **Our reader** reads truck stations only as stations in the flow (stock, fuel slot). Vehicles, identifiers, routes, segments, nodes and networks aren't read.

## How the objects reference each other

```
BP_Truck_C (vehicle) --mVehicleIdentifier--> FGWheeledVehicleIdentifier --mOwnerVehicle--> back
   | mCurrentVehiclePathSegment                    | mVehicleRoute[] = path node GUIDs (stops, in order)
   | components FuelInventory, StorageInventory    | mIsAutopilotEnabled, mCurrentAutopilotErrorStatus, mCurrentTargetWaypointIndex
   v                                               v (GUID match on mPathNodeGUID)
Build_VehiclePath_*_C (segment) --mStartNode / mEndNode--> Build_VehiclePathNode_*_C (node)
   mSplinePoints, mValidationData[], mPathBlocks[]            mPathNodeGUID, mPathNetworkID,
   mPathBlocks[i].OverlappingBlocks[] --> other segment + block index    mArrivingConnections[], mLeavingConnections[] --> segments

Build_TruckStation_C --mDockingPathNode--> Build_VehiclePathNode_DockingStation_C
   | mStationIdentifier                                                   ^
   v                                                                      | same GUID
FGDockingStationIdentifier: mStation --> back, mStationName, mPathNodeGUID

BP_VehicleSubsystem_C: mPathNetworks[] --> FGVehiclePathNetwork (component of the subsystem): mNetworkID, mNetworkNodes[] --> nodes
```

A route names nodes by **GUID**, not by object path: a stop is resolved by finding the node whose `mPathNodeGUID` matches, and the station by that node being some station's `mDockingPathNode` (or the identifier whose `mPathNodeGUID` matches). In `Development.sav` each station's docking node stands at the station's own position, and each of the 4 unconnected stations is its own network (4 networks, `mCurrentNetworkID` 4).

**Default values are left out**, as for rails: in the dumps a station's `mIsInLoadMode` (default `true`) is absent, the subsystem has no `mPathNetworks` when there are none, and the Explorer has no `mCurrentVehiclePathSegment`. A missing property means its default.

## Per kind

### Vehicles that carry cargo

| Vehicle | Class (save) | Cargo (Docs file) | Path types it may use | Source |
|---|---|---|---|---|
| Truck | `BP_Truck_C` (`/Game/FactoryGame/Buildable/Vehicle/Truck/BP_Truck.BP_Truck_C`) | 48 slots | Truck, Universal | Docs; parser `KnownConstants` |
| Fluid Truck (new in 1.2) | `BP_FluidTruck_C`, path presumed `/Game/FactoryGame/Buildable/Vehicle/Truck/BP_FluidTruck.BP_FluidTruck_C` | 1 fluid slot, 3,200 m³ (`mIsFluidStorageInventory`) | Truck, Universal ("Vehicle: Truck/Fluid Truck") | Docs; asset list |
| Tractor | `BP_Tractor_C` | 25 slots | Tractor, Universal | Docs; parser |
| Explorer | `BP_Explorer_C` | 12 slots | Explorer, Universal | Docs; `Clean Stop.sav` |
| Cyber Wagon | `Testa_BP_WB_C` | 1 slot | none: no path type lists its preset, so presumably it can't self-drive | Docs (inferred) |
| Factory Cart | `BP_Golfcart_C`, `BP_GolfcartGold_C` | none (an equipment descriptor, no inventory) | Factory Cart | Docs |

All are `AFGWheeledVehicle`. Fluid Truck and Truck share one path preset (`VehiclePathPreset_Truck`), so a route check can treat them as one vehicle type. Inventory size, fluid-ness and fuel use are class defaults (`EditDefaultsOnly`, in the Docs file's `FGVehicleDescriptor`), **not in the save**.

| What | Where in the save | Source |
|---|---|---|
| Cargo and fuel | Components `StorageInventory` and `FuelInventory` (`FGInventoryComponent`, the same kind our reader already reads for stations). The vehicle's own `mStorageInventory` / `mFuelInventory` pointers aren't `SaveGame`; the components are found by name, as for stations. | header; `Clean Stop.sav` |
| Fuel being burned | `mCurrentFuelAmount` (MW·s left of the piece being burned; 2000 on the dumped Explorer). The identifier's `mFuelTypeDescriptor`: the last fuel it ran on, even when empty. | header; dump |
| Where it is | Actor position. `mCurrentVehiclePathSegment` (`SaveGame`): the segment it's on, if any. The autopilot component (`AutopilotComponent`, `FGVehicleAutopilotComponent`) saves `mCurrentServerPathSegment`, `mCurrentServerVehicleSplinePosition` (distance along it), `mCurrentServerVehicleForwardSpeed`, `mTimeSpentWaitingOnCurrentFreeBlock`. Moment-in-time; not needed for static checks. | header |
| Docked | `mCurrentlyDockingStation` on the vehicle; `mIsCurrentlyDocking` on the identifier; the station's `mDockedActor`. | header |
| Name | Identifier `mVehicleName` (Text). An unnamed vehicle has a string-table text (`Transport/RoadVehicles/Explorer`, table `Buildables_Data`), not a plain string. | header; dump |
| Extra blob | The fork reads `VehicleData` (a count, then physics elements). The 1.2 Explorer's is empty (`Count 0`, no elements). Not needed. | fork; dump |
| Legacy | `mTargetList` (`FGDrivingTargetList`), `mTargetNodeLinkedList`, `mIsLegacyAutopilotEnabled`: "Deprecated. Kept for compatibility with legacy saves". Pre-1.2 saves have `FGWheeledVehicleInfo` where 1.2 has `FGWheeledVehicleIdentifier` (seen in the owner's 2025 `Learning.sav`, save version 46). | header; dump |

### Automated, by hand, or parked

On the identifier: `mIsAutopilotEnabled` (`SaveGame`). On means self-driving its route; off means parked or driven by hand. Whether someone is driving it isn't saved as such. `mIsSimulated` (`AFGVehicle`, `SaveGame`) is true on the dumped hand-driven Explorer; its meaning (physics simulated vs proxy) is not confirmed, so it shouldn't be used to tell "parked" from "driven". The map's standing decision (only vehicles on a recorded path) maps to: **autopilot on and a route of two or more stops**.

### Routes

| What | Where in the save | Source |
|---|---|---|
| The stops | Identifier `mVehicleRoute`: array of `Guid`, in order; each is a path node's `mPathNodeGUID`. The game calls them **waypoints** (`AddWaypoint`, `RemoveWaypointAtIndex`). | header |
| Next stop | `mCurrentTargetWaypointIndex` (index into the route, autopilot only). | header |
| The game's verdict | `mCurrentAutopilotErrorStatus` (`EVehicleAutopilotErrorStatus`, `SaveGame`): `None`, `StationUnreachable`, `NotOnPath`, `TooFewStations`, `NoFuel`, `Deadlocked`. Omitted when `None`. **Unlike rails, this is saved.** | header |
| The way between stops | **Not saved.** "A vehicle on a vehicle path always tries to find the shortest path to the next stop" (wiki); `FindVehiclePath( fromNodeGuid, toNodeGuid, vehicleType )` on the network. To draw a route, it must be worked out over the node graph for the vehicle's type. | header; wiki |
| Speeds and waits | **Don't exist in 1.2.** Speed follows the path's curvature and slope from class curves (wiki: slower on inclines, declines, curves and near intersections). The wait at a station is its load cycle: 8 s for a truck station, 9 s for a fluid truck station (Docs `mLoadUnloadCycleLength`; wiki: "The entire bulk is simply placed in the vehicle at the end of the docking animation"). | header; Docs; wiki |

Whether a route may name a node that isn't a station's docking node (a plain path node as a waypoint) is **not confirmed**; the wiki speaks only of stations, and `TooFewStations` suggests stations are what count.

### Path segments

Classes (Docs file, all native class `FGVehiclePathSegment`): `Build_VehiclePath_Universal_C`, `Build_VehiclePath_Truck_C`, `Build_VehiclePath_Tractor_C`, `Build_VehiclePath_Explorer_C`, `Build_VehiclePath_FactoryCart_C`; asset paths `/Game/FactoryGame/Buildable/Vehicle/<Truck|Tractor|Explorer|Golfcart|VehiclePath>/Build_VehiclePath_*.Build_VehiclePath_*_C`.

| What | Where in the save | Source |
|---|---|---|
| Who may drive it | **By class**: `mAllowedVehicleTypes` is `EditDefaultsOnly`. Docs file: Universal allows the Tractor, Truck and Explorer presets; each other class its own one. Wiki: "Universal Path can have any vehicle on it except the Factory Cart". | header; Docs; wiki |
| Shape | `mSplinePoints` (`SplinePointData`: `Location`, `ArriveTangent`, `LeaveTangent`, local to the actor), the same layout as belts, pipes and tracks. The header notes the actor's rotation is moved into the spline for blueprint-placed segments (`UnrotateForBlueprintPlaced`). | header |
| Direction | **One-way**, from `mStartNode` to `mEndNode` (both `SaveGame`). Wiki: "All vehicle paths are unidirectional… bi-directional vehicle paths are not possible." | header; wiki |
| Can each type drive it | `mValidationData`: array of `VehiclePathSegmentValidationData` (`PathPreset` → `VehiclePathPreset_*`, `PathPresetVersionNumber`, `ValidationInfo`). `ValidationInfo` is `Result` (`EVehiclePathValidationResult`: `Valid`, `TurnTooSharp`, `NoFloor`, `TerrainTooSteep`, `StaticObstacle`, `InvalidShape` (hologram only), `SubmergedInWater`), `SplineValidationFailDistance` (where along the spline it fails), `VirtualPathLength` (length weighted by climb, "for fuel consumption calculation"). `mPathValidationDataDirty` says it's out of date. **The game's verdict, saved.** | header |
| Intersections | `mPathBlocks`: array of `VehiclePathBlock`, the segment cut into blocks twice the largest allowed vehicle's length (`mPathBlockRelativeSize` 2). Each block's `OverlappingBlocks` (`SaveGame`) lists `VehiclePathBlockReference` (`Segment`, `PathBlockIndex`): the blocks of other segments it crosses. Who has reserved a block isn't saved. `mHasOverlappingSegments` is replicated only, but follows from these lists. | header |
| Converted from 1.1 | `mIsLegacyPath` (`SaveGame`): "Path validation and overlapping segment check are disabled for legacy paths". Wiki: they show purple and can't be edited. | header; wiki |
| Not saved | `mVehicles` (vehicles on it now), `mStartPathNodeGuid` (replicated copy), visualisation (dead end, junction flags). | header |

### Path nodes and networks

| What | Where in the save | Source |
|---|---|---|
| Classes | `Build_VehiclePathNode_DockingStation_C` (`/Game/FactoryGame/Buildable/Vehicle/VehiclePath/…`, seen in the dumps) and `Build_VehiclePathNode_Default_C` (asset list only). Native classes `AFGVehiclePathNode` and `AFGStandaloneVehiclePathNode` (a persistent node with a mesh); which asset is which is **not confirmed**. Nodes are buildables (`Build_`), so our reader's loop sees them. | dumps; asset list; header |
| Identity | `mPathNodeGUID` (`Guid`, `SaveGame`): what routes and station identifiers name. | header; dump |
| Joins | `mArrivingConnections`, `mLeavingConnections` (arrays of segments, `SaveGame`). A node with more than one either way is a junction; one with no leaving segment is a dead end. | header |
| Network | `mPathNetworkID` on the node; `FGVehiclePathNetwork` objects (`/Script/FactoryGame.FGVehiclePathNetwork`, components of `Persistent_Level:PersistentLevel.VehicleSubsystem`) with `mNetworkID` and `mNetworkNodes`. The subsystem (`BP_VehicleSubsystem_C`) lists them in `mPathNetworks` and has `mCurrentNetworkID`. The header warns network IDs "are volatile and change with the network topology": fine within one save. | header; dumps |
| Legacy flag | Subsystem `mConvertedLegacyPaths` (1 in every 1.2 save dumped). | dumps |

### Truck stations

| What | Where in the save | Source |
|---|---|---|
| Classes | `Build_TruckStation_C`, `Build_FluidTruckStation_C` (new in 1.2), both `AFGBuildableDockingStation`. Our reader already knows both as stations (`GameClasses`). | Docs; dumps |
| Its docking node | `mDockingPathNode` (→ `Build_VehiclePathNode_DockingStation_C`), `mDockingPathNodeElevationOffset`. | header; dumps |
| Name | On a separate actor `FGDockingStationIdentifier` (`/Script/FactoryGame.FGDockingStationIdentifier`): `mStation` → the station, `mStationName` (Text), `mPathNodeGUID` (the docking node's GUID), `mDockingStationStatus` (`DSS_Operational`, `DSS_FuelTypeWarning`, `DSS_NoPowerWarning`). An unnamed station's name is the string-table text `Transport/RoadVehicles/Infrastructure/TruckStation`, so every unnamed station reads alike ("Truck Station", as the wiki warns). | header; dumps |
| Load or unload | `mIsInLoadMode` (`SaveGame`, default `true`, omitted when loading). Our reader infers it from which belts are linked instead. | header; dumps |
| Fuel per vehicle | `mVehicleTracking` (new in 1.2): array of `DockingStationVehicleTracking`, one per vehicle that docks here, with `OwnerVehicle` (a **weak** pointer), `VehicleInventorySizeLinear`, `VehicleFluidSlotCapacity`, `TimeSinceLastDocking`, `AverageTimeBetweenDocks`, `AverageItemsTransferredPerDock`, `bHasEverTransferredAnyItems`, `AverageFuelConsumptionPerDock`, `bHasEverBeenRefueled`. A vehicle is forgotten after 1,800 s without docking (`mStationForgetVehicleTimeout`). In 1.0 this was `mDockingVehicleStatistics`, a map keyed by vehicle. | header (1.2 and 1.0) |
| Fuel rate shown in game | `mVehicleFuelConsumptionRate`, `mItemTransferRate`: replicated only, **not saved**. The wiki: the screen shows "fuel consumption per minute used by all vehicles on a connected automated vehicle path", and a station gives a vehicle "only enough fuel to do a full roundtrip". | header; wiki |
| Moment-in-time | `mDockedActor`, `mHasDockedActor`, `mIsLoadUnloading`, `mLoadUnloadCycleProgress`. | header |

### Fuel in the flow

Two ways to a rate, neither confirmed against a save with trucks:

1. **From the station's tracking** (the drone ports' way, BR-A16): for each tracked vehicle refuelled here, `AverageFuelConsumptionPerDock ÷ AverageTimeBetweenDocks`, summed. The **unit** of `AverageFuelConsumptionPerDock` (items, MJ, or MW·s) is not known. This is probably what the game's own screen sums.
2. **From the route** (the game's model): self-driving fuel is per distance: `mAutopilotFuelConsumption` (0.05 for every vehicle in the Docs file; the header says "per centimeter of distance travelled… in MW", so presumably MJ per cm) × the route's **virtual** length, which each segment saves per vehicle type (`VirtualPathLength`). That needs the route worked out over the graph first. The manual rate (`mManualFuelConsumption`: truck 75, tractor 55, explorer 90, cyber wagon 150 MW) is for driving by hand.

Which station refuels a vehicle: every station on its route with fuel of a type the vehicle accepts (`mForceVehicleFuelType` replaces a differing fuel). How the game splits a round trip's fuel between several stations isn't stated.

## Traffic and what 1.2 added

- **No road blocks, no signals.** No buildable blocks a road. Gates block *building* a path (patch 1.2.4.0), nothing more.
- **Intersections** (where segments overlap) are reserved by one vehicle at a time; "the vehicle which has been waiting the longest will take priority", and trucks and fluid trucks beat tractors and explorers (wiki). Saved: which blocks overlap. Not saved: reservations.
- **Deadlock** is detected by the game and saved as a vehicle's `Deadlocked` error. Static checks could look for what leads to it (a junction two routes cross in opposite orders), but the game's own verdict is in the save.
- **Validation per vehicle type** is saved per segment (above): a route over a segment invalid for its vehicle is a risk the save states outright.
- **Dead ends**: a node with no leaving segment; derivable from the nodes, not saved as a flag.
- **Legacy paths**: `mIsLegacyPath`; the wiki "highly recommend[s]" removing them.

## Can a path no vehicle drives be told apart?

- **A network no vehicle uses: yes.** A network (`FGVehiclePathNetwork.mNetworkNodes`, or nodes' `mPathNetworkID`) holding no node on any automated vehicle's route, and no vehicle's `mCurrentVehiclePathSegment`, is unused. This matches the rails' "unused rail network", so the map's standing decision holds.
- **A segment inside a used network that no route passes**: only by working out each route's shortest way, as the game does (its cost is presumably `VirtualPathLength`; not confirmed). The save has no per-segment "used" mark (`mVehicles` isn't saved, and is only the vehicles on it now).

## What our parser fork reads

- **Generic objects: everything above**, as `ActorObject` / `ComponentObject` properties. `Guid` is decoded (`TypedDataSerializer`); unknown struct types (`VehiclePathSegmentValidationData`, `VehiclePathValidationInfo`, `VehiclePathBlock`, `VehiclePathBlockReference`, `DockingStationVehicleTracking`) fall back to the generic property list; `TextProperty` reads names, including string-table ones. Seen working on the fixtures' truck stations, docking nodes, identifiers, networks, subsystem, and the Explorer with its identifier.
- **Vehicle extra data**: `KnownConstants.Vehicles` lists the Tractor, Truck, Explorer, Cyber Wagon and both Factory Carts (`DeserializeVehicle`). **`BP_FluidTruck_C` isn't listed**: its extra data goes to `DeserializeUnknownData`, which keeps the bytes as hex and logs a warning. Harmless (the blob isn't needed), but noisy; one line in `KnownConstants` fixes it.
- **The risk: `WeakObjectProperty`.** `PropertySerializer` has no case for it and throws `ArgumentOutOfRangeException` on any unknown property type. `DockingStationVehicleTracking.OwnerVehicle` is a `TWeakObjectPtr`, which Unreal tags as `WeakObjectProperty`. satisfactory-file-parser has no such type either, and its last commit predates 1.2. If the game writes it so, **any 1.2 save with a truck that has docked fails to import**, not just its trucks. It would be read like an `ObjectProperty` (a level and a path). The first thing to check on the owner's truck test world.

## What our reader reads

`SaveFileReader.Translate` reads `Build_` actors. Truck and fluid truck stations are stations for the flow (BR-A9): their stock and, as `Burns`, the items in their `FuelInventory` (BR-A8: they take fuel only from what's left). Path segments and nodes start with `Build_` but have no factory ports, so they're skipped silently. **Not read:** vehicles (`BP_*`), `FGWheeledVehicleIdentifier`, `FGDockingStationIdentifier`, the stations' `mDockingPathNode`, `mVehicleTracking` and `mIsInLoadMode`, segments, nodes, networks, and the vehicles' inventories. The rails' reading (non-`Build_` actors by class, identifiers, references followed by path) is the pattern to deepen.

## What I could not confirm

- **Anything from a 1.2 save with trucks or paths.** No save read here has a truck, tractor, path segment, route or tracking entry. The owner's truck test world should hold: a truck, a fluid truck, a tractor and an explorer on routes; a universal and a type-specific path; an intersection; a dead end; a path no vehicle drives; a converted legacy path if one can be had (a 1.1 save with a recorded path); a route with an unreachable station; and a truck that has docked and refuelled.
- **Whether `OwnerVehicle` is tagged `WeakObjectProperty`**, and so whether the fork can read such a save at all (above).
- **The unit of `AverageFuelConsumptionPerDock`**, and of `mAutopilotFuelConsumption` (MJ per cm presumed).
- **Whether a route may include a node that isn't a station.**
- **Which node asset is the standalone node**, and whether a plain junction node is saved as `Build_VehiclePathNode_Default_C`.
- **`BP_FluidTruck_C`'s full type path** (from the asset list only).
- **Cyber Wagon and Factory Cart**: that the Cyber Wagon can't self-drive (no path type lists it) and that the Factory Cart carries nothing are inferred from the Docs file.
- **`mIsSimulated`'s meaning** on a vehicle, and so whether "parked" and "driven by hand" can be told apart (probably not; not needed).
- **That the route cost is `VirtualPathLength`**: the header says it's for fuel; the wiki says shortest path.
- **Legacy conversion details**: whether one recorded path becomes one segment or many, and whether a converted route keeps its stations. The pre-1.2 classes (`FGDrivingTargetList`, `FGTargetPoint` with `mTargetSpeed`, `mWaitTime`) are never written by 1.2 (`ShouldSave` returns false), so a 1.2 save holds no speeds or waits even from old paths.

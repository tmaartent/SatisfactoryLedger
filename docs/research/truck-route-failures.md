# Where truck routes go wrong

Research for [#382](https://github.com/tmaartent/SatisfactoryLedger/issues/382), under the map [#379](https://github.com/tmaartent/SatisfactoryLedger/issues/379). Researched 2026-12-18, for Satisfactory 1.0 to 1.2 (the live build is 1.2.5.3, 2026-12-15).

The question: what goes wrong with automated vehicle routes in 1.x, and which of those failures could be seen **statically** from a save (the paths, the stations, the vehicles' routes), as the rail design risks are (BR-A26, BR-A27), without simulating trucks over time.

## The short answer

**1.2 replaced the whole system.** Until 1.1 a vehicle replayed a route recorded by driving it; since 1.2 (experimental 2026-03-17, released 2026-06-02) vehicles drive on **vehicle paths** the player builds, like trains on rails. Coffee Stain: "Vehicle path automation has been completely remade from the ground up with an entirely new system, old automated Vehicle routes should continue to work as-is, but from now on you will be able to place down Vehicle Paths [...] and then placing the Vehicle on top of the Path itself, similar to how Trains currently work with Railways and Locomotives." Most of the folklore about trucks (drifting off the route, clipping terrain, head-on deadlocks, docking at a station they drove past) is about the old system.

**The 1.2 system has something like blocks.** A path is cut into **path blocks** of twice the length of the largest vehicle the path allows. Where paths overlap (a crossing, a merge, two lanes too close) the blocks overlap, and a vehicle must **reserve** a whole sequence of intersection blocks plus the one free block after them before it enters. That is a path signal chain ending at a block signal, with the "signals" placed by the game, not the player. A vehicle that waits 120 s on a reservation is marked **Deadlocked**. So the rail split carries over: risks in the paths themselves, and risks of one vehicle on its route.

**The game's own errors are an enum, and the save holds them.** A vehicle's autopilot status is one of `None`, `StationUnreachable`, `NotOnPath`, `TooFewStations`, `NoFuel`, `Deadlocked`, saved with the vehicle. Each path segment saves, per vehicle type, whether that type can drive it and, if not, why (`TurnTooSharp`, `NoFloor`, `TerrainTooSteep`, `StaticObstacle`, `SubmergedInWater`).

## Sources

Ranked by trust.

1. **The game's own C++ headers** (Coffee Stain's code, shipped to modders in the SML repo): [satisfactorymodding/SatisfactoryModLoader](https://github.com/satisfactorymodding/SatisfactoryModLoader/tree/0170e5feece4bebcb4baa2ec4806587300160285/Source/FactoryGame/Public) at commit `0170e5f` (2026-11-21, the same commit the rail research read). Read: `WheeledVehicles/FGVehicleAutopilotComponent.h`, `FGVehiclePathSegment.h`, `FGVehiclePathNode.h`, `FGVehiclePathValidation.h`, `FGVehiclePathfinding.h`, `FGVehiclePathPreset.h`, `FGVehicleSubsystem.h`, `FGWheeledVehicle.h`, `FGWheeledVehicleIdentifier.h`, `FGDockingStationIdentifier.h`, `FGTargetPointLinkedList.h`, and `Buildables/FGBuildableDockingStation.h`. Headers give types, enums, doc comments, tuning defaults and which fields are `SaveGame`. They don't give the `.cpp` bodies, so behaviour is known only from its comment, and an `EditDefaultsOnly` default (such as the 120 s deadlock wait) may be overridden in the vehicle's blueprint.
2. **Coffee Stain's patch notes**, read from the official Steam announcements through the Steam news API (`ISteamNews/GetNewsForApp`, app 526870): 1.0.0.0 to 1.2.5.3. The vehicle lines are in *Update 1.2 is out now on Experimental!* (2026-03-17), *V1.2.2.0* (2026-04-28), *Satisfactory 1.2 Update out now!* (2026-06-02), *v1.2.4.0* (2026-08-11) and *Crossplay is now available* (v1.2.5.0, 2026-11-04). 1.0 and 1.1 have no automated-vehicle lines; 1.1 added the "No Fuel" setting.
3. **The official wiki** (wiki.gg, community-written, the one Coffee Stain links): [Vehicle Paths](https://satisfactory.wiki.gg/wiki/Vehicle_Paths) (written for 1.2), [Truck Station](https://satisfactory.wiki.gg/wiki/Truck_Station), [Fluid Truck Station](https://satisfactory.wiki.gg/wiki/Fluid_Truck_Station), [Vehicles](https://satisfactory.wiki.gg/wiki/Vehicles) and [Truck](https://satisfactory.wiki.gg/wiki/Truck). wiki.gg blocks scripted downloads, so these were read through a page summariser: short quotes are its exact quotes, whole sections couldn't be read word for word. The Truck page's automation section still describes recorded routes, so it's out of date.
4. **Two 1.2 mods whose READMEs explain the vanilla autopilot**, moderate trust: their authors name the game functions they hook (from the same headers) and report what they measured, but they are one person's tests each, with no stars or reviews. [BetterJunctions](https://github.com/frostmx/BetterJunctions/tree/6deb8088c1d2bd1187bf14fe212a59ab6062b467) (frostmx, last pushed 2026-11-25, after 1.2.5.0) and [TruckPassThrough](https://github.com/nikgavalas/TruckPassThrough/tree/776af07dbe560771b2698ede6b820f2e1a259bf2) (nikgavalas, 2026-10, "tested in single player on Satisfactory 1.2 with about 40 trucks").
5. **Player reports**, low trust, used only for how common a failure is and what players see: Steam discussions ([1.2 vehicle path bug](https://steamcommunity.com/app/526870/discussions/1/797839165142318558/), [experimental: truck pathway cannot find station](https://steamcommunity.com/app/526870/discussions/0/797841122761174042/), [Truck system is broken](https://steamcommunity.com/app/526870/discussions/0/4690027546077295156/) (Oct 2024, so 1.0 and recorded routes), ["Unable to reach station"](https://steamcommunity.com/app/526870/discussions/0/567036355935232425/) (June 2024, pre-1.0)), and Q&A site posts known only from search snippets (below).

Tried and not read: the Coffee Stain Q&A site (questions.satisfactorygame.com: a script-only page, and a TLS error through the fetcher), so its posts [vehicles stuck at an intersection](https://questions.satisfactorygame.com/post/6a397f13bd223e5094c44587), [[BUG] Too few stations](https://questions.satisfactorygame.com/post/69c1a9a9f991d027c570de33) and [Vehicle spacing issues using multiple vehicles on the same path](https://questions.satisfactorygame.com/post/679ffba6db9d5c113971cdea) are known only by their titles and a search engine's summary, with no developer status; the full 1.2.0.0 bug-fix list (the Steam post links out for it); Reddit (not reachable through the search tool); the wiki's raw wikitext (blocked).

## How the 1.2 system works

What the catalogue below rests on.

- **Paths.** A path is **segments** between **nodes**, each segment one way (`mStartNode` to `mEndNode`), with its spline points saved (`mSplinePoints`). "All vehicle paths are unidirectional [...] bi-directional vehicle paths are not possible" (wiki). A node with more than one segment in or out is a junction; "Y-Split" and "Y-Merge" are allowed "provided vehicles only go in one direction and vehicle path type is the same" (wiki). A segment's network id is saved (`mPathNetworkID`).
- **Path types.** Five (wiki): Universal (Tractor, Truck, Fluid Truck, Explorer), Tractor, Truck (Truck and Fluid Truck), Explorer, Factory Cart. A segment class has `mAllowedVehicleTypes`; the subsystem builds a `VehicleTraversabilityMask` per segment.
- **Validation per vehicle type.** Each segment saves `mValidationData`: per vehicle type (path preset), a result, the distance along the spline where it fails, and a **virtual length** ("Moving uphill will contribute towards more 'distance' travelled [...] for fuel consumption"). Results: `Valid`, `TurnTooSharp`, `NoFloor`, `TerrainTooSteep`, `StaticObstacle`, `InvalidShape` (hologram only), `SubmergedInWater` (`FGVehiclePathValidation.h`). A Universal path can be valid for a Tractor and too sharp for a Truck: the wiki gives a 90° turn length of 4 m for a Tractor and 9 m for a Truck. Revalidation needs terrain collision loaded, so it happens only within 150 m of a player (`mNetSignificanceRange` 15000 cm, "will assume that terrain data (such as collision) is available"); `mPathValidationDataDirty` and `mOverlappingPathSegmentsDirty` are saved for checks still pending.
- **Route.** A vehicle's route is a list of station path-node GUIDs (`mVehicleRoute` on `AFGWheeledVehicleIdentifier`, saved), with the index it heads for. Each leg is found by **A\*** over the path graph, filtered by the vehicle's type (`FVehiclePathNavigationGraph::FindPath( From, To, VehicleTypeIndex, ...)`), cost per link `TraversalCost`. The wiki: "A vehicle on a vehicle path always tries to find the shortest path to the next stop." BetterJunctions' author: planned once per leg "with a static cost per segment [...] Nothing in that cost knows about a queue". So a route is predictable from the layout, as a train's is.
- **Stations.** A Truck Station or Fluid Truck Station owns a **docking path node** (`mDockingPathNode`, saved): "Build a vehicle path first, and then snap a Truck Station to it, which places a 'pause' point ❚❚" (wiki). Its load or unload mode is saved (`mIsInLoadMode`). Its status is `DSS_Operational`, `DSS_FuelTypeWarning` or `DSS_NoPowerWarning`. "In order for a vehicle to dock, the Truck Station has to be powered" (wiki). Docking takes 8 s; since 1.2 the whole load moves at once rather than in stacks per minute (wiki).
- **Blocks and reservations** (`FGVehiclePathSegment.h`, `FGVehicleAutopilotComponent.h`). Each segment is cut into `mPathBlocks`, "the size of the block being defined by the size of the largest vehicle on the path", `mPathBlockRelativeSize` 2 ("must be at least 2 to be able to accomodate the largest vehicle on path"). Each block saves its `OverlappingBlocks`. Overlap is found along the spline every 0.5 m with the vehicle's size plus 0.25 m spacing (`mPathOverlapCheckGranularity`, `mPathOverlapVehicleSpacing`). A vehicle reserves a **block sequence**: "a collection of intersection path blocks ending with a single non-intersection path block". It looks ahead over its braking distance and stops at the line when it can't book (`CalculatePathReservationStopTarget`). Separately it slows behind the vehicle ahead, keeping 4 m (`CalculateVehicleAvoidanceTarget`, `mAutopilotVehicleAvoidanceSpacing` 400 cm). Intersection priority (wiki): Trucks and Fluid Trucks first, otherwise the one that has waited longest.
- **Deadlock.** "The amount of time in seconds it takes waiting on a block reservation for the autopilot to mark the vehicle deadlocked": `mAutopilotWaitTimeToDeadlock` 120 s (header default). The time waited is saved (`mTimeSpentWaitingOnCurrentFreeBlock`).
- **Movement.** The autopilot moves the vehicle **along the path spline** (`MoveVehicleAlongSplineOnServer_Parallel`, position saved as `mCurrentServerPathSegment` + `mCurrentServerVehicleSplinePosition`), with a speed limit from curvature and slope. A vehicle on autopilot can't leave its path or clip terrain the way a recorded route could.
- **Fuel.** Autopilot fuel is burnt **per distance** (`mAutopilotFuelConsumption`, "per unit of distance travelled in self-driving mode") over the **virtual** length, so climbs cost more. A station gives "only [...] enough fuel to do a full roundtrip using the current automated vehicle route" (wiki). "Replace Differing Fuel" deletes a vehicle's other fuel with no refund (wiki). Each station tracks, per vehicle, its average fuel per dock and whether it has ever been refuelled (`FDockingStationVehicleTracking`, saved).
- **Legacy paths.** A 1.1 recorded route (`AFGDrivingTargetList`, "Deprecated. Kept for compatibility with legacy saves") is converted on load into segments marked `mIsLegacyPath` (saved): "Path validation and overlapping segment check are disabled for legacy paths". Legacy segments show purple and can't be edited, and the wiki: "it is highly recommended you manually remove all 'legacy converted vehicle paths'".

## Catalogue

Each pattern: what goes wrong, why, what the game shows, how common, and **static**: whether it can be seen from the save's paths, stations and routes alone. "Game error" marks the five the game itself reports, the counterparts of the trains' errors in BR-A27.

### A. The game's own errors

**A1. Too few stations.** *Static: yes.*
- **What:** autopilot won't run. **Why:** the route holds fewer than two stations (`TooFewStations`). Players hit it most when the station's pause node isn't on the path: a station placed before the path, or a path that runs through the station without snapping to its node. "Build a vehicle path first, and then snap a Truck Station to it" (wiki); "Path also needs to snap to the stations" (Steam, Apr 2026); a station built first, then a path, didn't appear in the vehicle menu (Steam, Mar 2026, experimental). Unconfirmed whether that last one is a bug since fixed: no patch note names it.
- **Shows:** the status "too few station(s)" in the vehicle menu (player wording; the in-game text wasn't read).
- **Common:** the most-reported 1.2 setup problem in the threads read.
- **From the save:** the route's length, and whether each station's docking node has path segments joined to it.

**A2. Station unreachable.** *Static: yes.*
- **What:** a leg has no way from one stop to the next. **Why:** A* finds no path for this vehicle type: the next station is on another network, only reachable against a one-way path, behind a segment of a type this vehicle can't use (a Truck Path for an Explorer, a Factory Cart Path for anything else), or behind a segment invalid for this vehicle (A3). TruckPassThrough's route check names the same three reasons: "separate road network, no road in that direction, or segments too steep or tight for this vehicle type". A path that doesn't loop back is the common case: a vehicle can't reverse, so a one-way path from A to B needs a way back to A.
- **Shows:** `StationUnreachable`; players quote "Unable to reach station" (that thread is pre-1.0 and the wording may have changed).
- **Common:** common.
- **From the save:** the path graph with directions, each segment's allowed types and validation per vehicle type, and the route. This is exactly BR-A27's *no path* / *station unreachable*.

**A3. A segment this vehicle can't drive.** *Static: yes.*
- **What:** a stretch of path is invalid for the vehicle's type: `TurnTooSharp`, `NoFloor`, `TerrainTooSteep` (over 40° by default), `StaticObstacle` (a rock, cliff, a building or foundation edge in the way), `SubmergedInWater`. **Why:** checked by simulating the vehicle along the spline in 0.5 m steps against its turn radius, suspension and wheel climb. A Universal or Truck path drawn for a Tractor's turns fails for a Truck.
- **Shows:** the segment red in the build gun and path view; it makes a route through it A2.
- **Common:** common when building; it blocks a route only if a red segment was left in place.
- **From the save:** each segment's saved result and fail distance per vehicle type. **Caveat:** something built over a path later (a foundation, a wall) is caught only when the segment is revalidated, near a player. A saved `Valid` may be stale, and `mPathValidationDataDirty` says a check is pending.

**A4. Not on path.** *Static: yes.*
- **What:** autopilot is on but the vehicle doesn't stand on a path (`NotOnPath`). **Why:** it was driven off by hand, or its path was dismantled under it. The vehicle "will detect Truck Stations and align themselves" only when driven onto a path (patch notes).
- **Shows:** `NotOnPath`.
- **Common:** rare.
- **From the save:** the vehicle's current segment and its saved status.

**A5. No fuel.** *Static: partly.*
- **What:** the vehicle stops with an empty tank (`NoFuel`). **Why:** no station on its route has fuel to give, the fuel there is of another type and *Replace Differing Fuel* is off (`DSS_FuelTypeWarning`), or the station has no power. Each station gives only a round trip's worth, so a route whose one fuel station runs dry strands its vehicles within a lap. Running out while stuck was fixed in 0.5.0.0 ("will not run out of fuel even when getting stuck or lost"); with *No Fuel* on (Creative Mode, since 1.1) this can't happen.
- **Shows:** `NoFuel`, and the station's fuel-type or no-power warning.
- **Common:** common enough to be the reason players feed fuel to every station.
- **From the save:** whether any station on the route has a fuel input or fuel in its fuel inventory, the fuel type, and power. Whether fuel actually **arrives** at the rate burnt is a flow question: the ledger's flow analysis can answer it, which is the map's "fuel in the flow". The burn per lap is the route's virtual length times the vehicle's per-distance consumption, and the station's saved per-vehicle average fuel per dock is a measured check on it. The per-distance figure for each vehicle isn't public (the header default is 0.05 MW per cm, but blueprints may override it): **unconfirmed**, needs a test world.

**A6. Deadlocked.** *Static: partly; see B1 to B4.*
- **What:** the vehicle has waited 120 s on a block reservation. **Why:** the blocks it needs are held by vehicles that are themselves waiting, which is a wait cycle (B1), a bug (C1, C2), or a vehicle stopped for another reason.
- **Shows:** `Deadlocked`. Since 0.5.1.11 "A HUD message is now displayed every time an automated vehicle gets completely stuck ('deadlock')", which players call "easy to miss". 1.2.4.0 fixed the autopilot status flickering "when vehicles are waiting in traffic".
- **Common:** the most-complained-about failure, before and after 1.2.
- **From the save:** the cycles that can lock are static (B1); whether a vehicle **is** deadlocked now is a reading of the saved status and wait time, so it's a finding of how the snapshot runs, not a design risk.

### B. Risks in the layout and the routes (the 1.2 system)

**B1. Wait cycle through overlapping blocks.** *Static: yes, from the routes, as BR-A27's wait cycle.*
- **What:** vehicles each hold a block another needs and wait for one another: two loops crossing twice, so each vehicle sits in the other's exit; a merge feeding a crossing that feeds back into the merge; a station queue (B3) backing up into a crossing that the queue's own vehicles need. **Why:** a vehicle may stop in its last, non-intersection block while waiting for the next sequence, and its tail holds that block. Where that block overlaps another route's path, the other route waits for it. The game breaks no cycle: it marks the vehicles Deadlocked.
- **Shows:** A6 after 120 s.
- **Common:** common on networks with crossings and several vehicles. "If truck paths ever intersect they will deadlock" (Steam, Oct 2024) is about recorded routes and too strong for 1.2, but crossing loops are the usual cause players describe in both systems.
- **From the save:** the segments, their blocks and `OverlappingBlocks` (saved), and each vehicle's predicted route. The same search as BR-A27's wait cycle: blocks where a route may stop, each waiting to enter the next, back to the first, each with a vehicle of its own.

**B2. No room after an intersection.** *Static: yes.*
- **What:** the free block after an intersection is too short for the vehicle, or the next intersection starts before the vehicle is clear, so a vehicle waiting there still stands in the crossing. **Why:** the block sequence ends with "a single non-intersection path block", and blocks are twice the largest allowed vehicle long. Between two crossings closer than that, the sequence runs on through both, and a long chain of junctions can only be entered as a whole. The wiki's advice is the mirror image: "Build smaller intersection sections while keeping non-crossing segments longer."
- **Shows:** nothing of its own: vehicles wait at a crossing that looks free, or end in A6.
- **Common:** unknown. The wiki's advice suggests it's seen.
- **From the save:** block lengths, overlaps and route order. The counterpart of BR-A27's *train doesn't fit after a path signal*. **Unconfirmed:** how a sequence is cut when two intersections share a block, and whether the game sizes blocks by the largest vehicle *allowed* on the path or the largest *on* it (the header says both: "largest vehicle on the path" and `GetLargestVehicleExtents` "of the largest vehicle allowed").

**B3. A station on a through path.** *Static: yes.*
- **What:** a vehicle docked at a station (8 s, longer while it waits to load) stops every vehicle behind it on that path, including vehicles whose route doesn't stop there. **Why:** a vehicle slows for, and waits behind, a standing vehicle ahead (`CalculateVehicleAvoidanceTarget`: "or waiting for them if they are completely still"). The station's node sits on the path itself, and there is no overtaking on a one-way path. TruckPassThrough leaves this queue in place on purpose ("only one truck docks at a time and the others queue behind it").
- **Shows:** a queue, no error (waiting behind a vehicle isn't waiting on a block, so it never reaches Deadlocked; see C1).
- **Common:** unknown in 1.2; it follows from the design. Players' standard advice is a side path per station.
- **From the save:** stations and the routes passing their node without stopping. BR-A27's *train station on a through line*. Its deadlock side is B1.

**B4. Lanes so close they count as one.** *Static: yes.*
- **What:** two paths built side by side (the two directions of a road, or two parallel roads) closer than a vehicle's width plus 0.25 m overlap along their whole length. **Why:** overlap is found geometrically, every 0.5 m, with the vehicle's size plus `mPathOverlapVehicleSpacing`, so the whole stretch becomes intersection blocks and only one vehicle at a time may use it, whichever direction. A truck is 6.5 m wide (wiki, Truck): "almost exactly as wide as one foundation", needing roads "at least one and a half foundations wide".
- **Shows:** the stretch green in the path view ("Valid but crossing another path", wiki); vehicles wait for each other along it.
- **Common:** unknown. Derived from the header; no first-party text describes it. The Q&A post on vehicle spacing with several vehicles on one path may be this or C1.
- **From the save:** saved `OverlappingBlocks` along a run of path that isn't a junction.

**B5. Dead-end path.** *Static: yes.*
- **What:** a path segment that leads nowhere. **Why:** a gap left while building, or a dismantled piece. A route that needs to pass it can't (A2); one that doesn't is unaffected.
- **Shows:** the game draws it as a warning (`bIsSegmentDeadEnd`, "should show as a warning").
- **Common:** common while building.
- **From the save:** a node with segments in and none out, or the reverse. BR-A26's *dead end*.

**B6. Path type or vehicle type mismatch.** *Static: yes.*
- **What:** a route crosses a segment of a type the vehicle can't use: an Explorer onto a Truck Path, anything onto a Factory Cart Path, a Factory Cart onto a Universal Path. Mixed types can't even merge ("Y-Split and Y-Merge [...] provided [...] vehicle path type is the same", wiki). **Why:** the type mask filters the A* search. The Cyber Wagon has no path at all: it "can only turn right" (wiki).
- **Shows:** A2; the wiki's grey hologram for a Factory Cart path crossing a Universal one.
- **Common:** occasional.
- **From the save:** segment classes and vehicle classes. It folds into A2 as a reason.

**B7. Loads that go nowhere.** *Static: yes.*
- **What:** cargo never moves: every station on the route loads, or every one unloads; a Fluid Truck routed to a solid station or a Truck to a fluid one; a fluid route whose stations hold different fluids. **Why:** a station does only one ("There is no option to have Truck Stations do both Loading and Unloading in one cycle", wiki). A vehicle docks only at a station of its own resource form (`CanDock`, `GetDockInventoryResourceForm`). A fluid station holds one fluid at a time (`mCurrentFluidDescriptor`).
- **Shows:** nothing: the vehicle drives its loop full or empty.
- **Common:** unknown; an easy mistake with stations all named "Truck Station" by default (the wiki's naming advice).
- **From the save:** station modes, station and vehicle classes, and the route. Which fluid each station holds needs the flow, so that part is partly static. **Not confirmed:** whether a Fluid Truck can dock at a solid station at all, or is refused (then it's A2 rather than this).

**B8. Legacy converted paths.** *Static: yes.*
- **What:** a 1.1 recorded route converted on load. **Why:** the game doesn't validate it and doesn't compute its overlaps with other paths, so its crossings reserve nothing. **Unconfirmed:** what that does in play (vehicles passing through each other, or colliding); no source describes it.
- **Shows:** purple, with icons flashing between the vehicle and a question mark (wiki); can't be edited.
- **Common:** in every save carried over from 1.1 and not cleaned up.
- **From the save:** `mIsLegacyPath`. Minor, like BR-A26's needless kinds, but worth saying: the wiki tells players to remove them.

### C. Known faults in 1.2 that need simulation

Not design risks: they depend on timing, so a static check can't see them. Listed so the spec can say why they're left out.

**C1. A queue that books junction blocks ahead of the vehicle in front.** *Static: no, but its place is (where a queue can reach a junction, B2 and B3).*
- **What:** BetterJunctions' author: the second vehicle in a queue books junction blocks the first is trying to enter, then stops behind the first on avoidance. The first can't take its block sequence, and the second never lets go: "it is waiting for a *vehicle*, not for a *block*, and the built-in 120-second deadlock timer only counts the latter." So no Deadlocked status, and the crossing gridlocks.
- **Status:** 1.2.5.0 (2026-11-04): "Several changes to the vehicle autopilot logic which should alleviate issues with vehicles trailing slowly behind other vehicles or stealing path reservations from vehicles ahead in some situations". The mod was still pushed after that (2026-11-25), so its author still saw it after 1.2.5.0. Whether it holds in 1.2.5.3: **not confirmed**.

**C2. Starvation at a busy crossing.** *Static: no.*
- **What:** a vehicle that needs a long block sequence waits as long as shorter ones keep taking parts of it. "Booking needs every block of the sequence free at the moment of the attempt"; the author saw a truck wait twelve minutes. Trucks' priority over Tractors and Explorers (wiki) makes the others wait first.
- **Status:** in 1.2, per the mod author; no patch note.

**C3. Vehicles stopping at an intersection for no visible reason.** *Static: no.*
- **What:** the Q&A post: vehicles work for hours, then stop at a simple intersection with no alert. The player's guess is a missed "intersection clear" signal, fixed by dismantling and rebuilding the path in front.
- **Status:** **not confirmed** whether this is C1, fixed by 1.2.5.0, or something else. There's no developer reply that could be read.

**C4. Fixed in 1.2.x.** No longer to check for:
- "automated Vehicles getting stuck in Truck Stations" (1.2.5.0, and also 0.1 and 0.5.0.9 for the old system);
- vehicles "treated on two paths at once [...] teleporting across them unintentionally, especially when loading/unloading items in a Truck Station" (1.2.5.0);
- Truck Stations nudged while snapping to a path, "which could lead to many other issues after placed" (1.2.5.0). Stations placed before 1.2.5.0 may still be off their node: **unconfirmed** whether loading repairs them;
- gates stopping paths from being built (1.2.4.0);
- blueprinted paths' auto-connect markers misaligned (1.2.4.0);
- a crash on paths with invalid node connections "either from save editing or invalid blueprints" (1.2.2.0).

## Before 1.2: the recorded routes

For saves from 1.0 and 1.1, which the ledger may still import. All of this is the old system; none of it applies to paths built in 1.2, and a 1.1 save loaded in 1.2 turns its routes into legacy paths (B8).

- **Drift and clipping.** The vehicle drove from recorded point to recorded point under physics and could leave the road, flip, or hit things. "Ghosting" was added (0.5.x) so it clipped through terrain back to its route: "Fixed issue where vehicles would get stuck ghosting" (0.5.1.11). Far from the player the game didn't simulate the physics (Steam). Gone in 1.2: the vehicle moves along the spline.
- **Head-on deadlock.** Two routes sharing a road in opposite directions met head-on and waited forever (Steam, Oct 2024: "deadlock only occurs with opposite-direction traffic"). Gone in 1.2: paths are one-way.
- **Crossing routes.** The 0.5.0.0 queue system ("so they don't run into each other at Truck Stations and on their routes") made vehicles on crossing recorded routes wait for each other, and they could deadlock. "Use only 1 truck per route" was standard advice. In 1.2 this became B1 and C1.
- **Docking by passing near a station.** The docking was by area: a vehicle cutting across a station's box docked there (Steam). In 1.2 a vehicle docks only at the node of a station on its route. The station keeps a "docking area box used for resolving legacy paths" for legacy paths only.
- **Route not closed.** "Vehicle recording is now completed by driving back to the first created node" (wiki, Vehicles); a route had to loop. In 1.2 it's A2.
- **Fuel when stuck.** Fixed in 0.5.0.0, as A5 says.
- **Can it be read statically?** Partly: the save holds the recorded points (`AFGDrivingTargetList`, `AFGTargetPoint`) but nothing about the road under them, so only the route's shape and stations could be checked. Out of scope for 1.2 work.

## What this means for the truck risks

- **Two families fit**, as for rails: risks in the **paths** (A3, B4, B5, B6 where a path type changes mid-road, B8, and the blocks of B2), and risks of **one vehicle on its route** (A1, A2, A4, A5, B1, B3, B7, and B2 for a given vehicle). Roads have no signals, but the game's blocks and reservations play their part, so B1 and B2 are the rails' wait cycle and *doesn't fit after a path signal* nearly unchanged.
- **The game's errors are saved.** Unlike signal errors, which the rails work out, a vehicle's `mCurrentAutopilotErrorStatus` and each segment's validation are in the save. So the game's own errors can be **read** as well as worked out. The open question for the owner is whether to read them, work them out, or both: a saved validation can be stale (A3), and a saved `Deadlocked` is how the snapshot runs, not a design risk.
- **A route is predictable**: shortest by A* over a static cost, filtered by vehicle type, no rerouting for traffic. **Unconfirmed:** the cost itself (length, or virtual length?), and tie-breaks. These need the truck test world, as #270 settled the rails' ties.
- **Unused paths:** a path no vehicle's route uses can be told apart (no route passes it), so the map's standing decision holds.

## Open questions for the test world

1. The in-game wording of the five autopilot errors (the enum names are known, the texts aren't).
2. A* cost: plain length or virtual length, and what breaks a tie.
3. Block length: twice the largest vehicle allowed on the path, or on it now; and how a sequence is cut between two close intersections (B2).
4. Whether two lanes a foundation apart overlap (B4), and from what gap they don't.
5. Whether a Fluid Truck can dock at a solid station (B7).
6. What happens at a crossing with a legacy path (B8).
7. Each vehicle's per-distance fuel use on autopilot (A5).
8. Whether C1 still happens on 1.2.5.3.

The save side, for the routes spec: the fields named above are `SaveGame` in the headers, but whether `external/SatisfactorySaveNet` reads the nested structs (`FVehiclePathBlock`, `FVehiclePathSegmentValidationData`) wasn't checked here.

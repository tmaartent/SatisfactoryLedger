# What a save holds of rails and trains

Research for [#261](https://github.com/tmaartent/SatisfactoryLedger/issues/261), under the map [#260](https://github.com/tmaartent/SatisfactoryLedger/issues/260). Researched 2026-12-09. No `.sav` file was opened for this; every claim below rests on the sources listed here.

## Sources

Ranked by trust.

1. **The game's own headers**, as published by the modding project: `satisfactorymodding/SatisfactoryModLoader`, `master` at `0170e5feec` (headers "Update headers to CL502094", 2026-08-11), `Source/FactoryGame/Public/`. A `UPROPERTY( SaveGame )` field is written to the save; a field without `SaveGame` is not (it is rebuilt at load). This is the strongest evidence for *what* is saved. Files read: `Buildables/FGBuildableRailroadTrack.h`, `FGBuildableRailroadSignal.h`, `FGBuildableRailroadSwitchControl.h`, `FGBuildableRailroadAttachment.h`, `FGBuildableRailroadStation.h`, `FGBuildableTrainPlatform.h`, `FGBuildableTrainPlatformCargo.h`, `FGBuildableTrainPlatformEmpty.h`, and `FGRailroadTrackConnectionComponent.h`, `FGTrainPlatformConnection.h`, `FGRailroadSignalBlock.h`, `FGRailroadSubsystem.h`, `FGTrain.h`, `FGRailroadVehicle.h`, `FGLocomotive.h`, `FGFreightWagon.h`, `FGRailroadTimeTable.h`, `FGTrainStationIdentifier.h`, `FGTrainDockingRules.h`. The headers carry no `.cpp` bodies, so component *names* and custom `Serialize` layouts are not in them.
2. **Our parser fork**, `external/SatisfactorySaveNet` at `b85249a` (branch `fix/v1.2`): `SatisfactorySaveNet/ExtraDataSerializer.cs`, `TypedDataSerializer.cs`, `KnownConstants.cs`, `Abstracts/Extra/LocomotiveData.cs`, `Abstracts/Model/Typed/RailroadTrackPosition.cs`.
3. **Real save objects dumped to JSON** by `lordralinc/sat-save-tools` (`notes/objects_json/`, commit `cc9c395740`, save version 52): one object each of `Build_RailroadTrack_C`, `Build_RailroadTrackIntegrated_C`, `Build_RailroadBlockSignal_C`, `Build_RailroadPathSignal_C`, `Build_RailroadEndStop_C`, `Build_TrainStation_C`, `Build_TrainDockingStation_C`, `Build_TrainPlatformEmpty_C`, `FGRailroadTrackConnectionComponent`, `FGTrainPlatformConnection`, `FGTrainStationIdentifier`, `BP_RailroadSubsystem_C`. These show what a save really holds, including that default values are left out. The dump has **no trains**: no `BP_Train_C`, locomotive, wagon or timetable.
4. **Other open-source save readers**, used to confirm names and layouts the headers can't show:
   - `etothepii4/satisfactory-file-parser` (`9574911981`): `VehicleSpecialProperties.ts` (the coupled-vehicle references), `StructProperty.ts` (`RailroadTrackPosition`).
   - SCIM, `AnthorNet/SC-InteractiveMap` (`38e7777456`): `src/SubSystem/Railroad.js`, `src/Modal/Trains.js`, `src/Building/Locomotive.js`, `src/Building/RailroadSwitchControl.js`, `src/SaveParser/Read.js`.
   - `dvduardo/sinaleiro` (`3391e07b7e`), a signal-advice tool: `src/parse_save.py`.
5. **The wiki** (satisfactory.wiki.gg): [Electric Locomotive](https://satisfactory.wiki.gg/wiki/Electric_Locomotive) ("Length: 16 m"), [Freight Car](https://satisfactory.wiki.gg/wiki/Freight_Car) ("16 m"), [Train Signals](https://satisfactory.wiki.gg/wiki/Train_Signals) (blocks, the one-way rule, the in-game signal errors).
6. **The repo**: `src/Modules/World/SatisfactoryLedger.World.SaveFile/SaveFileReader.cs`, `GameClasses.cs`.

## The short answer

- **The topology is all in the save.** Tracks, their two end components, what each end joins (`mConnectedComponents`), switch positions, which connections each signal guards and observes, which integrated track each station or platform sits on, how platforms join each other, the trains (first and last vehicle, timetable) and the timetable stops. Everything is ordinary tagged properties plus one custom blob per rail vehicle, and **our fork parses all of it today**: the generic property reader covers the unknown struct types, and the vehicle blob is already decoded.
- **The game's verdicts are not saved.** A signal's error (`mBlockValidation`), its aspect, a track's signal block id (`mSignalBlockID`) and the signal blocks themselves are runtime state, rebuilt at load. A train's self-driving error (`mSelfDrivingError`) isn't saved either. So "show the game's own verdict next to our checks" (map #260) **can't be done from the save**: blocks and their faults have to be worked out from the signals.
- **Not in the save at all:** a vehicle's length (a class default; the wiki gives 16 m for both the locomotive and the freight car), a track's one-way-ness (it follows from the signals), and the link from a buffer stop to the track (not confirmed; see below).
- **The gap is in our reader, not the parser.** `SaveFileReader.Translate` only looks at actors whose class starts with `Build_`, and only reads `FGFactoryConnectionComponent` and the pipe connection components. Trains (`BP_Train_C`, `BP_Locomotive_C`, `BP_FreightWagon_C`), timetables (`FGRailroadTimeTable`) and station names (`FGTrainStationIdentifier`) don't start with `Build_`, and `FGRailroadTrackConnectionComponent` / `FGTrainPlatformConnection` aren't read.

## How the objects reference each other

```
FGTrainStationIdentifier --mStation--> Build_TrainStation_C --mRailroadTrack--> Build_RailroadTrackIntegrated_C
          ^                                  | PlatformConnection0/1 (FGTrainPlatformConnection)            | TrackConnection0/1
          | TimeTableStop.Station            |   mConnectedTo --> next platform's PlatformConnectionN        |   mConnectedComponents --> other tracks' TrackConnectionN
FGRailroadTimeTable.mStops[]                 |   mRailroadTrackConnection --> integrated track's TrackConnectionN
          ^ TimeTable
BP_Train_C --FirstVehicle / LastVehicle--> BP_Locomotive_C / BP_FreightWagon_C  (vehicle in front / behind: in the extra blob)

Build_RailroadBlockSignal_C / Build_RailroadPathSignal_C --mGuardedConnections[] / mObservedConnections[]--> TrackConnectionN
Build_RailroadSwitchControl_C --mControlledConnections[]--> TrackConnectionN;  mSwitchData.Position = index into that connection's mConnectedComponents
BP_RailroadSubsystem_C: mTrains[] --> BP_Train_C,  mTrainStationIdentifiers[] --> FGTrainStationIdentifier
```

References are object paths, e.g. `Persistent_Level:PersistentLevel.Build_RailroadTrack_C_2146995375.TrackConnection0` (dumps). A component's path is its actor's path plus `.ComponentName`, as for belts and pipes today.

**Default values are left out of the save.** In the dumps, `mIsBiDirectional`, `mIsLeftHanded`, `mIsOrientationReversed` and `mTrackGraphID` appear nowhere, though all are `SaveGame`; a free track end's `FGRailroadTrackConnectionComponent` has no properties at all. So a missing property means its default (`false`, `0`, empty), as it already does for pipes.

## Per kind

Type paths are from the dumps and from the `Content/FactoryGame/Buildable/Factory/Train/` asset list in the SML repo, unless marked.

### Tracks

| What | Where in the save | Source |
|---|---|---|
| Classes | `Build_RailroadTrack_C` (`/Game/FactoryGame/Buildable/Factory/Train/Track/Build_RailroadTrack.Build_RailroadTrack_C`); `Build_RailroadTrackIntegrated_C` for the track built into a station or platform. Both are `AFGBuildableRailroadTrack`. | dumps; header |
| Shape | `mSplineData`: array of `SplinePointData` structs with `Location`, `ArriveTangent`, `LeaveTangent` (vectors local to the actor; actor position and rotation in the object header). Same layout as belts and pipes, so `SaveFileReader.CurveOf` reads it as is. | header (`SaveGame`); dump |
| Two ends | Components `TrackConnection0` and `TrackConnection1`, class `/Script/FactoryGame.FGRailroadTrackConnectionComponent`. The track's `mConnections` array is **not** saved; the components are found through the actor's component list. Which end is the spline start is not stated; sinaleiro assumes 0 = start, 1 = end (unconfirmed). | dump; header |
| What joins them | On each connection: `mConnectedComponents`, an array of references to other tracks' `TrackConnectionN`. **More than one entry makes it a switch** (header comment: "If >1 this is a switch"). The game sorts them "from left to right when facing the track in the forward direction" (`SortConnections`). | header (`SaveGame`); SCIM, sinaleiro |
| Track graph | `mTrackGraphID` (`int32`, `SaveGame`): which connected network the track is in. Omitted in the dump (so 0 there). Not a signal block. | header; dump |
| Signal block | `mSignalBlockID` exists but is **not** `SaveGame`. | header |
| One-way / two-way | **No property.** A track is one-way when it is behind a signal that has no partner facing the other way (wiki: "If only one signal is present, it will prevent trains in the opposite direction from passing through"; header on `mTrailingSignal`: "If this is set but the facing signal is null, traversing is disallowed based on the one-way rule"). The connection's `mFacingSignal` / `mTrailingSignal` aren't saved; they follow from the signals' guarded/observed lists. | wiki; header |
| Legacy | `mSwitchPosition_DEPRECATED` on the connection, for saves before 1.1. | header |

**Switches.** `Build_RailroadSwitchControl_C` (`AFGBuildableRailroadSwitchControl`): `mControlledConnections` (array, `SaveGame`) names the switch connection(s) it controls, and `mSwitchData` (struct `SwitchData`, `SaveGame`) holds `Position` (`uint8`), an index into the controlled connection's `mConnectedComponents`. `NumPositions` isn't saved. Legacy: `mControlledConnection_DEPRECATED` (pre-1.1). SCIM reads it the same way (`RailroadSwitchControl.js`: `mConnectedComponents.values[switchPosition.value]`). Position 0 is omitted when it's the default. Not seen in a dump.

### Signals

| What | Where in the save | Source |
|---|---|---|
| Classes | `Build_RailroadBlockSignal_C`, `Build_RailroadPathSignal_C` (`/Game/FactoryGame/Buildable/Factory/Train/Signal/...`). Both `AFGBuildableRailroadSignal`. There is no `Build_RailroadSignal_C` in 1.x. | dumps; asset list |
| Block or path | By class. `mIsPathSignal` is `SaveGame` but `EditDefaultsOnly`, so it equals the class default and is not written (absent from both dumps). | header; dumps |
| What it guards | `mGuardedConnections`: connections **outside** the block, where an approaching train reads the signal. Several when tracks merge into the block. | header (diagram); dumps |
| What it observes | `mObservedConnections`: connections **inside** the block it protects. Several when the track splits after the signal. | header; dumps |
| Which way it faces | Follows from the two lists: a train passes from a guarded connection's track onto an observed connection's track (dump: guarded `Build_RailroadTrack_C_2146995375.TrackConnection0`, observed `Build_RailroadTrack_C_2146994113.TrackConnection1`, two different tracks meeting at the signal). The actor rotation is also saved. | header; dumps |
| Bi-directional | `mIsBiDirectional` (`bool`, `SaveGame`): "paired with another one facing the opposite direction". Omitted when false. | header |
| Left / right handed | `mIsLeftHanded` (`bool`, `SaveGame`): which side of the track the mast stands. Drawing only. | header |
| Legacy | `mOwningConnection` (pre-1.0 single connection, "REMOVE BEFORE U5"). | header |
| **The game's verdict** | `mBlockValidation` (`ERailroadBlockValidation`: `RBV_Unvalidated`, `RBV_Valid`, `RBV_NoExitSignals`, `RBV_ContainsLoop`, `RBV_ContainsMixedEntrySignals`, `RBV_ContainsStation`) and `mAspect` (`ERailroadSignalAspect`: None, Clear, Stop, Dock) are `Replicated` but **not** `SaveGame`. **Not in the save.** | header |

The wiki's in-game error texts map onto that enum: "Block has no exit signal", "Block has conflicting entry signal types", "Path block cannot contain stations", "Signal loops into itself"; plus "Invalid Signal" and "Signal has missing connections", which have no enum value in the header (probably the hologram's placement errors; unconfirmed). Our checks can reproduce the four block verdicts, using the enum's names as the target.

**Signal blocks are not saved.** `FTrackGraph.SignalBlocks` is a plain `TArray<TSharedPtr<FFGRailroadSignalBlock>>`, not a `UPROPERTY`; `FFGRailroadSignalBlock` has no saved field; the track's `mSignalBlockID` isn't `SaveGame`. The subsystem's `mTrackGraphs` map is `SaveGame`, but of `FTrackGraph` only `ThirdRail` (a power connection) is saved; its `Tracks` list says "Not marked with SaveGame, these will be registered during BeginPlay". So blocks must be worked out from the signals: flood the track graph from each signal's observed connections, stopping at any connection that is some signal's guarded or observed connection. (The wiki: "A block is the area between two signals.")

### Stations, freight and fluid platforms, empty platforms

| What | Where in the save | Source |
|---|---|---|
| Classes | `Build_TrainStation_C` (`AFGBuildableRailroadStation`); `Build_TrainDockingStation_C` (freight platform) and `Build_TrainDockingStationLiquid_C` (fluid freight platform), both `AFGBuildableTrainPlatformCargo`; `Build_TrainPlatformEmpty_C` and `Build_TrainPlatformEmpty_02_C` (empty platform; the `_02` is assumed to be the one with a catwalk, from the asset name only), `AFGBuildableTrainPlatformEmpty`. All derive from `AFGBuildableTrainPlatform`. | dumps; asset list; header |
| On which track | `mRailroadTrack` (`SaveGame`): the platform's own `Build_RailroadTrackIntegrated_C`. That track's two `TrackConnectionN` join the network through `mConnectedComponents` like any track. | header; dumps |
| Joined to the next platform | Components `PlatformConnection0`, `PlatformConnection1` (`/Script/FactoryGame.FGTrainPlatformConnection`). Each has `mConnectedTo` (the neighbour's `PlatformConnectionN`) and `mRailroadTrackConnection` (the integrated track's `TrackConnectionN` at that end). The dump shows a station's `PlatformConnection0` joined to a freight platform's `PlatformConnection1`. `mComponentDirection` (`SaveGame`, 1 bit) is "an arbitrary direction… used for stepping through platforms". `platformOwner` is also `SaveGame`. | header; dumps |
| Which way it faces | No facing property on the station. Facing follows from the actor rotation (sinaleiro uses the actor's local +X) and from the integrated track's spline. A platform has `mIsOrientationReversed` (`SaveGame`): "Is this platform reversed from its attached station?" Omitted when false. | header; sinaleiro |
| Station name | On a separate actor `FGTrainStationIdentifier` (`/Script/FactoryGame.FGTrainStationIdentifier`): `mStation` → the station, `mStationName` (TextProperty, e.g. "Skövde" in the dump). The subsystem lists them in `mTrainStationIdentifiers`. Timetable stops point at the **identifier**, not the station. | header; dumps; SCIM |
| Run-time only (skip) | `mDockedPlatformList`, `mDockingLocomotive`, `mCurrentDockForDuration`, `mDockedRailroadVehicle`, `mSavedDockingStatus`, load/unload rates: saved, but about the train docked now. | header |

**Buffer stops.** `Build_RailroadEndStop_C` (`AFGBuildableRailroadAttachment`, `mIsEndStop`). Its actor has its own `TrackConnection0` component (dump), but the actor's properties name no track, and `mConnection` is `EditDefaultsOnly`. Whether that component's `mConnectedComponents` points at the track end it sits on is **not confirmed** (the one connection dump is a free track end, with no properties). If it doesn't, the stop must be matched to a free track end by position.

### Trains

| What | Where in the save | Source |
|---|---|---|
| The train | `BP_Train_C` (`/Game/FactoryGame/Buildable/Vehicle/Train/-Shared/BP_Train.BP_Train_C`, `AFGTrain`; SCIM also accepts `/Script/FactoryGame.FGTrain`). Listed in the subsystem's `mTrains`. | sinaleiro; SCIM; header |
| Its fields | `mTrainName` (Text), `FirstVehicle`, `LastVehicle` (references to vehicles), `TimeTable` (reference), `mIsSelfDrivingEnabled`, `mIsDerailed`, `mSimulationData` (struct `TrainSimulationData`, with `Velocity`), `mLastEditedBy`. All `SaveGame`. | header; SCIM |
| Vehicles | `BP_Locomotive_C` (`/Game/FactoryGame/Buildable/Vehicle/Train/Locomotive/...`), `BP_FreightWagon_C` (`.../Train/Wagon/...`). One wagon class carries solids or fluids. | parser `KnownConstants`; asset list |
| Order in the consist | A train is "a doubly linked list of AFGRailroadVehicles". `mCoupledVehicleFront` / `mCoupledVehicleBack` are not `UPROPERTY( SaveGame )` but "Saved in serialize": they are the two object references at the end of the vehicle's extra blob. satisfactory-file-parser names them `vehicleInFront`, `vehicleBehind`; our fork names them `LocomotiveData.Previous`, `LocomotiveData.Next`; SCIM `extra.previous`, `extra.next`. Walk from `FirstVehicle`. | header; parsers |
| Which way each faces | `mIsOrientationReversed` on the vehicle (`SaveGame`): "If this vehicle is reversed in the train formation." Omitted when false. | header |
| Length of each | **Not saved.** `mLength` is `EditDefaultsOnly`, a class default. Wiki: locomotive 16 m, freight car 16 m. | header; wiki |
| Where it stands | `mTrackPosition` (`RailroadTrackPosition`: track reference, `Offset` along the spline, `Forward` ±1). Out of scope (#260), but it tells which track graph a train is on. | header; parsers |
| Not saved | `mSelfDrivingError` (`ESelfDrivingLocomotiveError`, including `SDLE_StationUnreachable`, `SDLE_NoPath`): replicated only. The train-to-vehicle back-reference `mTrain` isn't saved either. | header |

**Timetable.** `AFGRailroadTimeTable` (an `AInfo`). Type path presumed `/Script/FactoryGame.FGRailroadTimeTable` by the naming the identifier follows; **not confirmed** by a dump or another parser. `mStops`: array of `TimeTableStop` structs, in order, each with `Station` (→ `FGTrainStationIdentifier`) and `DockingRuleSet` (`TrainDockingRuleSet`: `DockingDefinition`, `DockForDuration`, `IsDurationAndRule`, `IgnoreFullLoadUnloadIfTransferBlockedByFilters`, `LoadFilterDescriptors`, `UnloadFilterDescriptors`). `mCurrentStop` (`int32`). SCIM reads `mStops[i].Station` the same way (`Locomotive.js`, `getNextStop`). Stop rules are out of scope (#260); the stop order is what's needed.

## What our parser fork reads

- **Generic objects: all of the above.** Every actor and component comes out as an `ActorObject` / `ComponentObject` with its properties. Unknown struct types (`SwitchData`, `TimeTableStop`, `TrainDockingRuleSet`, `TrainSimulationData`, `SplinePointData`) fall back to `DeserializeArrayProperties` (a property list), and several are named explicitly in `TypedDataSerializer.cs`. `TextProperty` exists for names.
- **`RailroadTrackPosition`**: decoded (`TypedDataSerializer.DeserializeRailroadTrackPosition`) into `LevelName`, `PathName`, `Offset`, `Forward`, matching satisfactory-file-parser's `root`, `instanceName`, `offset`, `forward`.
- **Vehicle extra data**: `ExtraDataSerializer.DeserializeLocomotiveData` for `BP_Locomotive_C` and `BP_FreightWagon_C` (and three mods' classes): a count, then per physics element a name and a 105-byte blob kept as hex (53 before save version 41), then `Previous` and `Next`. SCIM's reader (`Read.js`) uses the same 105-byte size. The physics bytes aren't needed. It is exposed as `ActorObject.ExtraData` (`ComponentObject.ExtraData`).
- **Not handled specially, and not needed:** `FGRailroadSubsystem.mTrackGraphs` (a map; generic map reader). `FINRailroadSignalBlock` is skipped inside FicsIt-Networks state only.

**Nothing we need is missing from the parser.** The work is in `World.SaveFile`: read non-`Build_` actors (`BP_Train_C`, vehicles, `FGRailroadTimeTable`, `FGTrainStationIdentifier`), read `FGRailroadTrackConnectionComponent` and `FGTrainPlatformConnection` components, and read `LocomotiveData` from `ExtraData`. Today `GameClasses` already sorts `Build_TrainDockingStation_C` and `Build_TrainDockingStationLiquid_C` as stations for the flow (BR-A9); `Build_TrainStation_C`, empty platforms, tracks, signals, switch controls and end stops fall through as other buildables.

## What I could not confirm

- **Anything from a 1.2 save with trains.** The only real dumps are save version 52 and hold no trains or timetables. The vehicle blob's 105-byte element size is shared by our fork and SCIM, but not checked against a 1.2 save here.
- **The timetable's type path** (`/Script/FactoryGame.FGRailroadTimeTable` presumed).
- **Which end is which:** whether `TrackConnection0` is the spline start and `TrackConnection1` the end (sinaleiro assumes so).
- **Buffer stop to track:** whether the end stop's `TrackConnection0` stores `mConnectedComponents`.
- **The order of the coupled-vehicle references** relative to the vehicle's own facing: satisfactory-file-parser calls them "in front" and "behind" without saying whether that is in the vehicle's frame (flipped by `mIsOrientationReversed`) or the train's. Walking from `FirstVehicle` and following whichever reference isn't the previous vehicle avoids the question (SCIM does that).
- **`Build_TrainPlatformEmpty_02_C`** being the catwalk variant (asset name only).
- **The wiki's "Invalid Signal" and "Signal has missing connections"** have no value in `ERailroadBlockValidation`; where they come from wasn't found.
- **Signal blocks being absent** is read from the headers (no `SaveGame` on any block field). `AFGRailroadSubsystem` does override `Serialize( FArchive& )`, whose body isn't published; but the dumped subsystem object has no trailing bytes after its properties (`"trailing": ""`), and the parsers read no extra data for it. That dump's world had signals, so a hidden block list there is unlikely, though not ruled out for every save.

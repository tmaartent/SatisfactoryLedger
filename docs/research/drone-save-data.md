# What a save holds of drones and drone ports

Research for [#464](https://github.com/tmaartent/SatisfactoryLedger/issues/464), under the map [#463](https://github.com/tmaartent/SatisfactoryLedger/issues/463). Researched 2026-12-25. The precedent is [#380](https://github.com/tmaartent/SatisfactoryLedger/issues/380), `docs/research/truck-save-data.md` on branch `research/truck-save-data`.

**The main finding.** The status a drone port's screen shows (`NOT_ENOUGH_FUEL`, `CANNOT_UNLOAD`, …) is **not saved**. What the save does keep is what the status is worked out from: the pairing, the three inventories, the drone's fuel, its docking state and current action, and the port's docking queue.

## How sure each statement is

- **Header**: read in the game's published headers. `UPROPERTY( SaveGame )` means the field is written.
- **Fixture**: seen in a dump of our own test saves. They hold a drone port, but **no drone and no pairing**.
- **Big world**: seen in the owner's world `Clean Stop.sav` by earlier steps, as their step logs and ADR-0022 record it. I didn't open that save: it's outside the repo.
- **Wiki**: the community wiki, not checked in the game.
- **Inferred**: my reasoning. Not verified.

## Sources

1. **The game's headers**, as published by the modding project: `satisfactorymodding/SatisfactoryModLoader`, `master` at `0170e5feec`, `Source/FactoryGame/Public/`: `Buildables/FGBuildableDroneStation.h`, `FGDroneStationInfo.h`, `FGDroneVehicle.h`, `FGDroneMovementComponent.h`, `FGDroneSubsystem.h`, `FGDockableInterface.h`. The `Private/*.cpp` files are stubs, so the game's logic and custom `Serialize` bodies can't be read there.
2. **Real saves, read with our parser fork** through a throwaway dump tool (not committed): the five fixtures in `tests/SatisfactoryLedger.World.SaveFile.Tests/Fixtures/`, all save version 60. `Development.sav` and `Generators.sav` hold the same drone port ("Arlanda"). The pipe, rail and truck worlds hold nothing of drones.
3. **The big world, second-hand:** [step 14](../guide/log/14-flow-stations-and-stock.md), [step 24](../guide/log/24-drone-fuel.md), [ADR-0022](../adr/0022-drone-fuel-from-the-latest-trip.md).
4. **The game's Docs file**, `tests/SatisfactoryLedger.Catalog.Tests/Fixtures/en-US.json`, for class defaults.
5. **Our parser fork**, `external/SatisfactorySaveNet` at `6904cbe`: `ExtraDataSerializer.cs`, `TypedDataSerializer.cs`, `PropertySerializer.cs`.
6. **Another save reader**, to compare: `etothepii4/satisfactory-file-parser` at `9574911981`, `SpecialDroneActionProperties.ts`.
7. **Our reader:** `src/Modules/World/SatisfactoryLedger.World.SaveFile/`: `SaveFileReader.cs`, `DroneRoutes.cs`, `GameClasses.cs`.
8. **The wiki:** [Drone](https://satisfactory.wiki.gg/wiki/Drone), [Drone Port](https://satisfactory.wiki.gg/wiki/Drone_Port).

## The short answer

| Asked | Saved? | Where | Our reader reads it? |
|---|---|---|---|
| The status on the port's screen | **No** | `mDroneStatus` on the port's info is only replicated | – |
| What the drone is doing | Yes | the drone's `mCurrentDockingState`, and its actions in the actor's extra data | No |
| Waiting for fuel, waiting for cargo | **No such state** | at most inferred: docked, no action, and what the ports hold | No |
| Queued, circling | Yes | the port's `mDroneDockingQueue`; the drone's `FDroneAction_RequestDocking` with queue position and time queued | No |
| The drone's fuel | Yes | the drone's `mFuelData`, `mActiveFuelName`, `mCurrentTripPowerCost` | No |
| The home drone of a port | Yes | the port's `mStationDrone` | Only whether there is one |
| The paired port | Yes | the port's info: `mPairedStation` | Yes, but only when the port has a drone |
| The port's inventories | Yes | `InputInventory` (to send), `OutputInventory` (received), `FuelInventory` | Partly, see [below](#what-our-reader-reads) |
| Trips before the latest | **No** | `mLatestDroneTrips` is a list, but the game keeps 1 | The latest trip's duration only |
| The trip in progress | Yes | the drone's `mCurrentTripInformation`, `mHasBegunTrip` | No |

## What each risk can rest on

For [#467](https://github.com/tmaartent/SatisfactoryLedger/issues/467), which writes the rules.

| Risk | Saved fields that support it | Limits |
|---|---|---|
| **A crowded port** | *Static:* the drones per port, by inverting `mPairedStation` over the ports that have a `mStationDrone`, plus the port's own drone; each drone's latest `TripDuration`. *At the moment of saving:* `mDroneDockingQueue`, and per drone `mQueuePosition` and `mTotalQueueTime` | An empty queue at one moment doesn't prove a port isn't crowded. How long a drone occupies the port isn't saved. `TripDuration` probably includes the time spent queueing (inferred), so a crowded port makes its own drones look less frequent |
| **Nothing to load** | The home port's `InputInventory`; the latest trip's `OutgoingItemCount` and `OutgoingItemStacks`; the current trip's, on the drone; whether belts are linked to the port's inputs | An empty `InputInventory` may just mean the drone has only now loaded. Whether a drone without cargo waits or flies empty is unknown. It may be meant: a drone can fly only to fetch |
| **No fuel at either port** | Both ports' `FuelInventory`; the fuel left in the drone (`mFuelData[].EnergyLevel`) against a trip's cost (24,000 + 6 per metre of round trip, ADR-0022) | The game's own verdict (`NOT_ENOUGH_FUEL`) isn't saved. Fuel only at the paired port is normal: 10 of 16 home ports in the big world. By the wiki, a drone that never flew does need its first fuel at home |
| **A drone, no pairing** | The port has `mStationDrone`, its info has no `mPairedStation` | Our reader returns the same `null` for this as for "no drone" |
| **A pairing, no drone** | The info has `mPairedStation`, the port has no `mStationDrone` | The format can hold it. Whether the game ever leaves it like that is unknown |
| **The game's own status** | None | Partly rebuilt below |

### Rebuilding the status

`EDroneStatus` has `NO_DRONE`, `DOCKED`, `LOADING`, `TAKEOFF`, `EN_ROUTE`, `DOCKING`, `UNLOADING`, `NOT_ENOUGH_FUEL`, `CANNOT_UNLOAD` (header). It has **no value for "no destination" and none for "queued"**, so even the game's screen has no status for those two risks. All of this mapping is inferred:

| Status | From |
|---|---|
| `NO_DRONE` | no `mStationDrone` |
| `DOCKING`, `DOCKED`, `TAKEOFF` | the drone's `mCurrentDockingState.State` |
| `LOADING`, `UNLOADING` | the port's `mItemTransferringStage` |
| `EN_ROUTE` | the drone undocked, with a trip under way |
| `NOT_ENOUGH_FUEL` | docked at home, idle, and too little fuel in the drone and the port |
| `CANNOT_UNLOAD` | docked, cargo in the drone, and no room in the port's `OutputInventory` |

## How the objects reference each other

```
Build_DroneStation_C (port) --mStationDrone--> BP_DroneTransport_C (its own drone)
   | mDockedDrone, mRecentlyDockedDrone,            | mHomeStation, mDockedStation, mCurrentDestinationStation --> ports
   | mDroneDockingQueue[] --> any drones            | component StorageInventory (cargo)
   | components InputInventory,                     | component DroneMovement (path, speed)
   |   OutputInventory, FuelInventory               | extra data: active action, action queue
   | mInfo
   v
FGDroneStationInfo --mStation--> back to the port
   | mBuildingTag (the name), mLatestDroneTrips[]
   | mPairedStation --> the other port's FGDroneStationInfo   (one, or none; needn't point back)
```

The drone and the pairing hang on **different objects**: the drone on the port, the pairing on the port's info. Nothing in the format ties one to the other.

**A missing property means its default.** The fixture's port has no drone, and its dump has no `mStationDrone`, `mDockedDrone`, `mDroneDockingQueue`, `mItemTransferringStage`, `mPairedStation` or `mLatestDroneTrips` at all.

## Per object

Everything here is a `SaveGame` field in the headers. *Seen* says where it was also found in a real save.

### The port: `Build_DroneStation_C`

| Field | What | Seen |
|---|---|---|
| `mStationDrone` | The drone that lives here | Big world: 16 of 28 ports |
| `mDockedDrone` | The drone docked now, its own or a visitor | No |
| `mDroneDockingQueue` | "Drones waiting to dock" | No |
| `mRecentlyDockedDrone` | The last to dock, "cleared after traveling a certain distance away" | No |
| `mItemTransferringStage` | None, unload or load | No |
| `mInputInventory` → component `InputInventory` | **What it has to send**, 18 slots | Fixture |
| `mOutputInventory` → component `OutputInventory` | **What drones brought**, 18 slots | Fixture |
| `mFuelInventory` → component `FuelInventory` | Fuel, 1 slot | Fixture: 100 packaged rocket fuel |
| `mInfo` | Its `FGDroneStationInfo` | Fixture |

The header's comments contradict each other on which inventory is which. The fixture is consistent with the table: the port has no drone, belts on its inputs, and an `InputInventory` with reinforced iron plates.

**Not saved:** `mStationHasDronesInQueue` (the queue itself is), `mTransferProgress`.

Class defaults from the Docs file, the same for every port: `mDroneQueueRadius` 20 m, `mDroneQueueVerticalSeparation` 8 m, `mTripPowerCost` 24,000, `mTripPowerPerMeterCost` 6, `mTripInformationSampleCount` 1.

### The port's info: `FGDroneStationInfo`

| Field | What | Seen |
|---|---|---|
| `mStation` | Its port | Fixture |
| `mPairedStation` | The info of the port its drone flies to | Big world |
| `mBuildingTag` | The port's name | Fixture: "Arlanda" |
| `mLastInsertedFuelType` | The last fuel put in | Fixture |
| `mLatestDroneTrips` | The latest trip | Big world: one on each of the 16 home ports (step 24; step 14 counted 5, never explained) |

**Not saved:** `mDroneStatus`; `mConnectedStations` (the ports paired to this one: invert `mPairedStation`); `mDroneFuelInformation`, `mActiveDroneFuelType`, `mDroneTripStatistics` (the figures on the screen).

**A trip** (`FDroneTripInformation`): `TripDuration` (seconds, there and back), `IncomingItemCount` and `IncomingItemStacks` (received from the paired port), `OutgoingItemCount` and `OutgoingItemStacks` (sent to it). There's no time of day, no fuel used and no time spent queueing. One trip in the big world took 22,145 s, probably waiting while docked.

### The drone: `BP_DroneTransport_C`

| Field | What | Seen |
|---|---|---|
| `mHomeStation` | The port it belongs to | Big world |
| `mDockedStation`, `mCurrentDestinationStation` | Where it is docked, where it's going | No |
| `mCurrentDockingState` | `State`: undocked, docking, docked or taking off. When that began isn't saved | No |
| `mStorageInventory` → component `StorageInventory` | Its cargo, 9 slots | No |
| `mFuelData` | Per fuel type, the energy left in the drone (`FuelTypeName`, `EnergyLevel`) | No |
| `mActiveFuelName` | The fuel it burns | Big world: 15 of 16 drones |
| `mCurrentTripPowerCost` | The energy of the current trip | Big world: 11 of 16 drones |
| `mCurrentTripInformation`, `mHasBegunTrip` | The trip in progress, same shape as above | No |
| `mCurrentAction`, `mActionsToExecute` | Old saves only, "for backwards compatibility" | – |
| component `DroneMovement` | `mFlyingMode`, `mCurrentPath`, `mCurrentDestination`, `mVelocity` | No |

The actor's own position is saved, as for every actor.

**Its actions** aren't ordinary properties: the class writes them itself, and they end up in the actor's **extra data**, as the active action and a queue. Idle means neither (`IsDroneIdle`).

| Action | Saved fields that matter here |
|---|---|
| `FDroneAction_TravelStartSequence` | `mDestination` |
| `FDroneAction_TraversePath`, `FDroneAction_MoveToLocation` | path or location, flying mode |
| **`FDroneAction_RequestDocking`** | `mStation`, `mCurrentState` (travelling to the queue, in the queue, to the docking spot, descending), **`mQueuePosition`**, **`mTotalQueueTime`** |
| `FDroneAction_DockingSequence` | `mStation`, `mShouldTransferItems` |
| `FDroneAction_TakeoffSequence` | `mStation`, `mNewTravelDestination`, `mHasNewPairedStation` |

A `mQueuePosition` of 0 probably means it was let in straight away (inferred): the port's `RequestDocking` "returns 0 if docking is approved right away, otherwise returns position in queue".

## Can a port have a pairing without a drone, or a drone without a pairing?

- **A port pairs with at most one other**, which needn't pair back (header; wiki). Any number of ports can pair with the same one.
- **A port can have neither:** the fixture's port has no drone and no pairing. In the big world 12 of 28 ports have no drone; they can be the far end for others.
- **A drone without a pairing** must exist at least between building the drone and choosing its destination (inferred).
- **A pairing without a drone** is possible in the format. Whether the screen lets you choose a destination without a drone, and whether dismantling the drone clears it, isn't known.

## What our parser fork reads

- **Ordinary properties:** the port, its info and its inventories read correctly (fixture). It knows the drone structs `DroneTripInformation`, `DroneDockingStateInfo` and `FGDroneFuelRuntimeData`.
- **The drone's extra data:** `DroneStationData` with `ActiveActions` and `ActionQueue`, each a name with properties, from save version 41 up. Despite its name it belongs to the drone, not the port. It has the same layout as satisfactory-file-parser's, one leading integer apart: ours reads two before the first count, theirs reads one there. That may only be a difference in where each starts counting.
- **It gets through real drones:** the big world, with 16 drones, imports. That the actions come out with the right values hasn't been checked.
- **No `WeakObjectProperty` problem** as with trucks: the drone's saved references are all ordinary ones.

## What our reader reads

- **The drone itself isn't read.** `SaveFileReader` handles `Build_*` actors; `BP_DroneTransport_C` isn't one. Everything known today comes from the port and its info.
- **The route** (`DroneRouteOf`): the paired port's id, the flat distance and the latest trip's seconds. It's `null` for a port without a drone, and also for a drone without a pairing or with a pairing that can't be resolved. **The snapshot can't tell these apart.**
- **Inventories, by belts:**
  - *a belt on an output:* `OutputInventory` is its stock. Its `InputInventory`, what it has to send, **isn't kept**, also when it has belts on both sides (8 of 28 ports in the big world);
  - *belts on inputs only:* `InputInventory` is its stock;
  - *no linked belts:* **the port is left out of the snapshot**, with its drone and pairing, and it isn't listed as unsupported. Another port's route can then name a port the snapshot doesn't have (inferred from the code; no test shows it).
- **Fuel:** which items are in the slot, not how many.
- **Not read:** the port's name, queue, docked drone, transfer stage, and the item counts of a trip.

So most risks need the reader to be extended, and snapshots taken before that won't have the data.

## What the wiki adds

Not verified here.

- Only one drone can unload at a port at a time; the others circle above it, at a radius of 20 m and 8 m apart in height, and burn nothing extra while they wait.
- **An unpowered port also makes drones queue**, without limit. A queue in a save is therefore not proof of too many drones.
- Landing and taking off take 51 s each.
- The fuel for a round trip is taken at take-off from home. Fuel at the paired port alone is enough, except for the first trip.
- Dismantling a port also removes its drone.
- A bug can leave more than one drone on a port.

## What I could not confirm

**Checking `Clean Stop.sav` could settle** (the next step; it has 16 drones):

1. Whether the actions in the extra data come out right, `mQueuePosition` and `mTotalQueueTime` included.
2. Whether `mDroneDockingQueue`, `mDockedDrone` and `mCurrentDockingState` are filled as the headers suggest.
3. What `mFuelData` holds for a docked drone, and for the one drone without an active fuel.
4. Whether any port there has a drone without a pairing, or the reverse, or is left out for having no belts.

**Only a test world could settle:**

1. **Nothing to load:** does a drone with nothing to load wait at home, or fly empty? And what does the save look like then?
2. **No fuel:** what's saved for a drone the screen calls *Insufficient Fuel*, and does it stand at home, or can it be stuck at the paired port?
3. **A pairing without a drone:** can you choose a destination first? Does the pairing survive dismantling the drone, or the paired port?
4. **How long a drone occupies a port**, landing to take-off, with and without cargo to move. A crowded-port rule needs this number, and the save doesn't have it.
5. **Whether `TripDuration` includes queueing and waiting while docked.** The 22,145 s trip suggests it includes waiting.
6. **When a drone leaves the queue list:** on being let in, or only once docked?
7. **An unpowered or switched-off port:** whether its queue looks any different from a crowded one's.

A small world for this: a hub with three or four drones flying to it, a drone with no destination, one with no cargo, one with no fuel at either end, and one dismantled after pairing. Saved while drones circle.

# How drones fly, dock, queue and refuel

Research for [#465](https://github.com/tmaartent/SatisfactoryLedger/issues/465), under the map [#463](https://github.com/tmaartent/SatisfactoryLedger/issues/463). Researched 2026-12-25, for Satisfactory 1.0 and later, checked against the installed 1.2.5.3 (build 588266). It feeds the drone risk rules (#467).

**The headline**

- **A port docks one drone at a time, and one visit takes at least 51 seconds**: 28 s to dock, 23 s to take off, and about nothing to load or unload. So a port takes **at most 1.18 visits a minute**, in practice somewhat fewer. The two times are confirmed; the ceiling is worked out from them.
- **Every drone that uses a port makes one visit there per round trip, the port's own drone included.** The others wait in the air above, in a queue that the save keeps.
- **A drone that can't leave keeps the dock.** That makes a full output, an empty fuel supply and a drone without a pairing causes of a queue, not only separate problems. Players report the first two; the third is inferred (see 3).
- **A drone with nothing to load flies anyway, empty** (community-reported).
- **The game's drone status isn't in the save**, but most of it can be worked out from fields that are.

Each fact is marked:

- **Confirmed**: read in the game's own headers, blueprint values or Docs file.
- **Community-reported**: the wiki or players say so.
- **Inferred**: reasoned from confirmed facts; nobody has watched it happen.

## Sources, most trusted first

1. **The game's headers.** `FGBuildableDroneStation.h`, `FGDroneVehicle.h` and `FGDroneStationInfo.h`, in the [Satisfactory Mod Loader repo at `0170e5f`](https://github.com/satisfactorymodding/SatisfactoryModLoader/tree/0170e5feece4bebcb4baa2ec4806587300160285/Source/FactoryGame/Public). They match the headers that ship with 1.2.5.3 (`CommunityResources/Headers.zip`) apart from one `#include` line and whitespace. They show which fields exist, which are saved, and the developers' comments. The function bodies aren't public, so behaviour is often inferred.
2. **The Docs file** of 1.2.5.3 (`CommunityResources/Docs/en-US.json`), classes `Build_DroneStation_C` and `Desc_DroneTransport_C`.
3. **The drone's blueprint**, `BP_DroneTransport.uasset`, in the [same repo](https://github.com/satisfactorymodding/SatisfactoryModLoader/tree/0170e5feece4bebcb4baa2ec4806587300160285/Content/FactoryGame/Buildable/Factory/DroneStation). Its values were read with a script. The same script on the port's blueprint gives the Docs file's numbers, which supports the method.
4. **The wiki**: [Drone](https://satisfactory.wiki.gg/wiki/Drone) and [Drone Port](https://satisfactory.wiki.gg/wiki/Drone_Port). The patch notes below come from its history lists.
5. **Steam forum threads**, for what players report.

## 1. One visit to a port

| Part of the visit | Time | Mark |
|---|---|---|
| Fly from the queue to the point above the port, then descend | not known | the steps are confirmed (`RequestDocking` states), their time isn't |
| Docking sequence | **28 s** (`mDockingSequenceDuration`) | confirmed |
| Unload, then load | **about 0 s**: `mTransferSpeed` is 0 seconds per stack | the value is confirmed, the total is inferred |
| Take-off sequence | **23 s** (`mTakeoffSequenceDuration`) | confirmed |

28 + 23 = **51 s**. The wiki says that landing and take-off take "51 seconds each". The blueprint shows that 51 s is the two together.

A visit without delay therefore keeps the port busy for at least 51 s. The approach comes on top, because the port approves a docking before the drone flies in (`RequestDocking` returns 0 "if docking is approved right away"). Whether the port is free the moment a take-off ends isn't known: it also remembers `mRecentlyDockedDrone` until that drone is "a certain distance away".

## 2. The crowded port

**One drone at a time.** Confirmed: the port has a single `mDockedDrone`. The wiki agrees: "only one can unload at a time. Waiting Drones will circle above the Drone Port."

**What the others do.** They circle at a 20 m radius, stacked 8 m apart (confirmed: `mDroneQueueRadius`, `mDroneQueueVerticalSeparation`; the wiki says the same). They burn no fuel while they wait (wiki). No limit to the queue was found.

**In what order.** First come, first served (inferred). `mDroneDockingQueue` is an ordered list, `RequestDocking` returns a "position in queue", and waiting drones get their position updated.

**The port's own drone** gets no dock of its own. The port knows it as `mStationDrone`, separately from `mDockedDrone`, but it lands in the same single dock (inferred). While it sits at home it's the docked drone, and nobody else can land.

### How many visits a port can take

- **Ceiling: 60 ÷ 51 = 1.18 visits a minute** (inferred). With the approach added, about one a minute is a fair working figure, but that's an estimate.
- **Demand:** the sum over every drone that uses the port, its own included, of 1 ÷ that drone's round trip.
- **The port can't keep up when the sum of `51 s ÷ round trip` over those drones is above 1.** Queues already form below 1, because drones arrive in bunches.

An uncongested round trip is about **102 s + 2 × flat distance ÷ speed**: one visit at each end plus the flight. It's a lower bound, since it leaves out the climb, the descent, detours around terrain, and any waiting.

| Fuel | Speed |
|---|---|
| Packaged fuel | 50 m/s |
| Packaged turbofuel | 60 m/s |
| Battery, packaged rocket fuel | 75 m/s |
| Uranium fuel rod | 90 m/s |
| Packaged ionized fuel, plutonium fuel rod | 100 m/s |

The speeds are in the blueprint and match the wiki.

So a port is full, on paper, at this many drones that all fly the same distance:

| Flat distance | 50 m/s | 75 m/s | 100 m/s |
|---|---|---|---|
| 500 m | 2.4 | 2.3 | 2.2 |
| 1 km | 2.8 | 2.5 | 2.4 |
| 2 km | 3.6 | 3.0 | 2.8 |
| 4 km | 5.1 | 4.1 | 3.6 |

**Don't use the latest trip as the round trip here.** It already contains the time spent queueing. At an overloaded port the trips stretch until the sum comes back to about 1, so the measure would hide the very thing it looks for (inferred). A computed trip doesn't have that problem.

## 3. What keeps a drone in the dock

A drone in any of these states holds the port's only dock. The visitors keep circling for as long as it lasts.

| Cause | Where it blocks | Mark |
|---|---|---|
| **Its cargo doesn't fit** (full output) | where it's unloading | A status "Cannot Unload" is confirmed. That it waits in the dock is community-reported, with one report against it (below). |
| **Not enough fuel for a trip** | its home port | A status "Not Enough Fuel" is confirmed. That it blocks visitors is community-reported (below). |
| **No pairing** | its home port | Inferred: a new drone is "set to be docked to the station" (header comment), and without a destination it has nowhere to go. |

**A full output does cause queues.** The map rules it out as a risk of its own, but a port can be crowded because of it with only two drones. The unloading step is allowed to demand that everything is transferred (`ItemTransferTick` takes `MustTransferEverything`), and players report it:

- "Make sure that the outputs dont fill up or the drone will get stuck waiting to unload" ([thread](https://steamcommunity.com/app/526870/discussions/0/4625854789815682623/)).
- "If it cannot unload everything in its Cargo, it'll not take off" ([thread, Oct 2024](https://steamcommunity.com/app/526870/discussions/0/4843149226482581847/)).
- A drone "stays there forever", stopping other drones from landing; the replies explain that a drone sits at a full port until its cargo fits ([thread, Sep 2024](https://steamcommunity.com/app/526870/discussions/0/4843148394000999981/)).
- **Against it:** one player saw a drone leave a full destination with 7 stacks still aboard, unload them at home, and stop only once home was full too ([thread, Sep 2024](https://steamcommunity.com/app/526870/discussions/0/4845399560308860279/)). In the same thread another player's drone did wait at the destination.

**So does a drone without fuel.** One player found a port showing "Not enough fuel" with "one drone sitting waiting, and another 2 circling overhead waiting to land", although there was fuel in the port. With the landed drone deleted, the next one landed and got stuck the same way ([thread, Nov 2026](https://steamcommunity.com/app/526870/discussions/1/6679490359788645412/)). That port had several drones built on it, which the game shouldn't allow, so it may be a bug and not the normal case.

**An unpowered port, or one on standby**, doesn't dock anyone, so it collects a queue as well. The wiki says so for an unpowered port; standby is inferred.

## 4. Nothing to load

The drone **leaves empty** rather than waiting: "If there is nothing to load, the Drone will just leave with empty cargo" ([thread, Oct 2024](https://steamcommunity.com/app/526870/discussions/0/4843149226482581847/)). An older thread describes "a mostly empty drone flying around" when a line runs short ([2021](https://steamcommunity.com/app/526870/discussions/0/3135044721713420289/)). The headers fit: there is no status for waiting on cargo.

So nothing to load wastes fuel and uses up visits at the paired port, but blocks nobody.

An empty home input can also be on purpose. A drone loads and unloads at both ends, so one built at the receiving port flies out empty and comes back full.

## 5. Fuel

- **A round trip's energy is taken in one go at the start** (wiki; the header's `SelectAndConsume…Fuel( fuelAmount )` fits). The cost is 24,000 MJ + 6 MJ per metre (Docs file).
- **A drone doesn't run out in the air** (inferred from that). With too little fuel it stays at its home port, with the status "Not Enough Fuel".
- **Either port will do.** With fuel only at the paired port, the drone picks up a round trip's worth there and uses it when it next leaves home (wiki).
- **The first trip needs fuel at home.** With fuel only at the paired port, somebody has to put fuel in the home port by hand once (wiki). The same goes for a drone that ran dry at home.
- **Two empty slots don't prove that a drone is stuck.** It can still carry energy for the next trip (`mFuelData`, `EnergyLevel`, saved).
- **Only seven fuels are accepted** according to the wiki: the ones in the speed table. The blueprint has speeds for the same seven. The game's own text says "any fuel type".

## 6. The status on the port screen

The game has nine: No Drone, Docked, Loading, Takeoff, En Route, Docking, Unloading, Not Enough Fuel, Cannot Unload (`EDroneStatus`, confirmed). **None of them says that a drone is queueing, has nothing to load, or has no destination.**

**`mDroneStatus` isn't marked as saved** (confirmed in the header). These fields are, and they give most of it back:

| Saved field | What it tells |
|---|---|
| Port: `mDroneDockingQueue` | which drones are waiting, in order |
| Port: `mDockedDrone`, `mStationDrone` | who holds the dock, and whose port it is |
| Port: `mItemTransferringStage` | not transferring, unloading or loading |
| Port info: `mPairedStation`, `mLatestDroneTrips` | the pairing, the latest trip |
| Drone: `mCurrentDockingState` | undocked, docking, docked or taking off |
| Drone: `mDockedStation`, `mHomeStation`, `mCurrentDestinationStation` | where it is and where it's going |
| Drone: `mFuelData`, `mStorageInventory` | energy aboard, cargo |

So *Cannot Unload* is a docked drone in the unloading stage with cargo left, and *Not Enough Fuel* is a drone docked at home with too little energy aboard and no fuel in the slot (both inferred). The queue is a **snapshot of one moment**: an empty one doesn't prove that a port has room.

## 7. What players report going wrong

All community-reported.

- **The output fills up** and the drone stops. The most common one; the usual advice is an overflow to a sink.
- **The port has no power**, and its screen doesn't say so ([2022](https://steamcommunity.com/app/526870/discussions/0/3177855553075102251/)).
- **"Not enough fuel" with several drones on one port**, although the supply looked fine; only rebuilding helped ([2024 and 2026](https://steamcommunity.com/app/526870/discussions/1/6679490359788645412/)).
- **Drones that hang in the air until the player comes near** ([2024](https://steamcommunity.com/app/526870/discussions/0/4843148394000999981/)). 1.2.0.0 fixed drones "randomly stalling and stopping" (wiki), which may be the same bug.
- **A fuel hub**: many remote ports each send a drone to one fuel port. It's common advice, and it's exactly the shape that crowds a port.

Patches that matter: 1.0 brought the other fuels and a speed per fuel, 1.1 "many improvements to drone movement and pathing", 1.2.0.0 the stalling fix. No patch note mentions a change to docking times.

## 8. Against what the repo says

- **ADR-0022, rejected alternative:** it puts a non-stop round trip at "4 × 51 s of take-off and landing". It should be **2 × 51 s = 102 s**. The decision doesn't depend on it.
- **BR-A16, which fuels:** it lets a drone burn every solid item with energy. The wiki and the blueprint say seven fuels. It only matters if another fuel sits in a port's slot.
- **BR-A16, where a drone refuels:** the "home first, otherwise the paired port" order fits the wiki, except for the hand-fuelled first trip.
- **The map's candidate "the game's own drone status, if the save keeps one":** it doesn't keep one. See 6.
- **The map's candidate "a pairing without a drone":** a port that another drone flies to needs no drone and no pairing of its own. A pairing there does no harm, so the rule shouldn't flag a port that a drone already serves (inferred).
- **The map's "full output is out of scope":** it can stay out as a risk, but it does cause queues. See 3.

## Not confirmed: what a test world could settle

In order of how much the risk rules need them:

1. The time between two dockings at a port with a constant queue. 51 s is the lower bound.
2. Whether a parked drone blocks visitors at its home port, once without a pairing and once without fuel.
3. Whether a drone waits at a full destination or leaves with what's left. Players disagree.
4. Whether a drone with nothing to load leaves at once.
5. Whether the queue is first come, first served.
6. Whether a port without power, or on standby, docks anyone.
7. Whether a port refuses fuels other than the seven.

**Tried and not found:** the [Ultimate Drone Guide](https://www.reddit.com/r/SatisfactoryGame/comments/mbqex4/the_ultimate_drone_guide/) on Reddit refused the request, and the official Q&A site needs JavaScript. Search results quote the guide with the same 28 s and 23 s, and with a drone out of fuel blocking its port. Neither was read at the source, so nothing here rests on them.

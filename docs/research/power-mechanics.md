# How power works in 1.2: trips, batteries and switches

Research for [#563](https://github.com/tmaartent/SatisfactoryLedger/issues/563), under the map [#561](https://github.com/tmaartent/SatisfactoryLedger/issues/561). Researched 2026-12-30 against the installed game: version 1.2.5.3, build 588266, branch `rel-main-1.2.6`.

**The headline**

- **A grid trips when what its machines draw at that moment is more than what it makes, and its batteries are empty.** The "max consumption" figure trips nothing; it only says how bad it can get. Everything on the grid then stops, generators included, until someone pulls the lever.
- **Only biomass burners follow the demand.** Coal, fuel and nuclear always run in full, whatever the load. ADR-0021 and `possible-enhancements.md` say otherwise; that was true before Update 4 (2021).
- **There are two kinds of dead grid.** After an *overload* the plants still hold fuel and water, so shedding load and pulling the lever can be enough. After *starvation* (the water or fuel ran out) the lever does nothing lasting: something from outside has to run the extractors first.
- **Batteries on a tripped grid are empty**, or it wouldn't have tripped. Only batteries kept apart from it, behind a switch that is off, can restart it.
- **Priority switches turn off from group 8 down to group 1, never turn back on by themselves, and a switch without a group is never turned off.**
- **A tripped part trips the healthy grid it's joined to.** A restart plan has to reset each part *before* its switch is turned on.

Each fact is marked:

- **Confirmed**: in the game's own files, or in two independent sources.
- **Uncertain**: one source, or sources that disagree.
- **Inferred**: reasoned from confirmed facts; nobody was found who watched it happen. Treat it as uncertain.

## Sources, most trusted first

1. **The game's headers for 1.2.5.3** (`CommunityResources/Headers.zip`). The 11 power headers used here are the same as the public copies in the [Satisfactory Mod Loader repo at `43b9c2e`](https://github.com/satisfactorymodding/SatisfactoryModLoader/tree/43b9c2ebc2ebd6355c28d405cd41e64e88058e05/Source/FactoryGame/Public), apart from one `#include` line and blank space. They hold fields and the developers' comments. **The function bodies aren't public**, so a header shows what exists, and rarely the exact behaviour.
2. **The Docs file for 1.2.5.3** (`CommunityResources/Docs/en-US.json`): numbers and in-game descriptions.
3. **Patch notes**, as copied on the wiki: [0.4.0.0](https://satisfactory.wiki.gg/wiki/Patch_0.4.0.0), [0.7.0.0](https://satisfactory.wiki.gg/wiki/Patch_0.7.0.0), [0.8.0.0](https://satisfactory.wiki.gg/wiki/Patch_0.8.0.0), [1.2.0.0](https://satisfactory.wiki.gg/wiki/Patch_1.2.0.0), [1.2.5.0](https://satisfactory.wiki.gg/wiki/Patch_1.2.5.0).
4. **The official wiki**: [Power](https://satisfactory.wiki.gg/wiki/Power), [Power Storage](https://satisfactory.wiki.gg/wiki/Power_Storage), [Power Switch](https://satisfactory.wiki.gg/wiki/Power_Switch), [Priority Power Switch](https://satisfactory.wiki.gg/wiki/Priority_Power_Switch) and the building pages. Kept up to 1.2, but a sentence rarely says which version it was checked in.
5. **Forum threads**, marked *(players, year)*. 1.0 came out in September 2024, so anything older is about Early Access. Two posts on the game's Q&A site could only be read through search excerpts, and are marked *(excerpt)*.

The [modding documentation](https://docs.ficsit.app/satisfactory-modding/latest/Development/Satisfactory/PowerNetwork.html) adds little: "We currently don't really know how the power network works".

## 1. Tripping

| Fact | Mark | Source |
|---|---|---|
| A grid trips when consumption exceeds production and no battery on it has charge left. | Confirmed | Wiki; Docs description of Power Storage; players, many |
| What counts is the draw **now**. The maximum is "an informative value [...] not used in any of the power calculations". | Confirmed | `FGPowerInfoComponent.h`, `SetMaximumTargetConsumption` |
| Machines never slow down for lack of power. It's all or nothing. | Uncertain | Wiki |
| Every generator and consumer on the grid stops. | Confirmed | Wiki; players 2024 |
| Belts, lifts, splitters and pipes need no power, so stock on them stays and keeps moving where it can. | Confirmed for "need no power" (no power field in the Docs file); players 2020, 2024 for the rest | Docs |
| Any pole or generator of the grid can reset it: one lever for the whole grid. | Confirmed | Wiki; [players 2022](https://steamcommunity.com/app/526870/discussions/0/3183487594856664376/) |
| **Reset with demand still too high: it trips again at once.** Nothing blocks the attempt, and nothing suggests it does harm. | Confirmed | Wiki; [players 2021](https://steamcommunity.com/app/526870/discussions/0/4652759797624313478/) |
| **After a reset the draw is higher than before the trip**, because machines that were idle all start together. "Your maximum power drain will always be equal to everything powering on at once." | Confirmed as experience, not as a mechanism; no number | Players [2020](https://steamcommunity.com/app/526870/discussions/0/2527030866877132729/), 2021, [2024](https://steamcommunity.com/app/526870/discussions/0/591756872987496044/) |
| A grid with **no generators and no batteries** doesn't trip. It's just without power, and comes back by itself when power does. | Uncertain | Wiki |
| A grid with **batteries but no generators does trip** when they run empty, and stays tripped until reset at a pole. | Confirmed for 1.0 | Players [Sep-Nov 2024](https://steamcommunity.com/app/526870/discussions/1/4845399746425459057/), [Oct 2024](https://steamcommunity.com/app/526870/discussions/0/4843149419125331495/) |
| **Joining a tripped grid to a healthy one trips both.** | Confirmed up to 1.0 | Wiki, Power Switch; the 2024 threads above |

**The hidden 100 MW.** A worn Hoverpack draws 100 MW (confirmed: Docs, `Equip_HoverPack_C`). The wiki and players say it isn't in the power graph, and that it trips small grids during a restart. A restart plan should say: take it off.

**In a save.** `mIsFuseTriggered`, on both the circuit and the power info, isn't marked `SaveGame`, so a save probably doesn't say that a grid has tripped. The circuit subsystem writes some data of its own (`Serialize`), so #562 has to settle it on a real save.

## 2. Generators

| Generator | Follows demand? | Needs | Power |
|---|---|---|---|
| Biomass Burner | **Yes** (`mIsFullBlast` False) | solid biofuel and the like | 30 MW; the HUB's own two 20 MW each (wiki) |
| Coal | No (True) | fuel + 45 m³ water/min | 75 MW |
| Fuel | No (True) | liquid or gas fuel | 250 MW |
| Nuclear | No (True) | rods + 240 m³ water/min | 2,500 MW |
| Geothermal | No | nothing | swings over 60 s: 50-150, 100-300 or 200-600 MW by geyser purity |
| Alien Power Augmenter | No | nothing; Alien Power Matrix is optional | 500 MW, plus 10% of the grid, 30% with the matrix |

All confirmed from the Docs file, unless marked. The in-game text agrees: "Always generates power at the set clock speed. Shuts down if fuel requirements are not met." The header comment on `mIsFullBlast`: "If true, the generator always produces at full capacity; if false, it only produces on-demand."

- **When it changed:** patch 0.4.0.0 says "All conveyor fed Generators now always produce at full capacity instead of regulating their power output to factory consumption."
- **Fuel burn.** A full-power generator burns at its clock speed whatever the load. A biomass burner burns in proportion to its load (confirmed: Docs description, wiki). It covers only what the others don't (wiki example, uncertain).
- **Clock speed is linear for generators**: 250% makes 2.5 times the power from 2.5 times the fuel (confirmed: patch 0.7.0.0, wiki).
- **To start, a generator needs fuel and water inside it, no power.** Its own power use is 0 (confirmed: Docs). It loads a minimum portion first, and "any quantity less than this will fail to load": 1 fuel item and 1 m³ of water for coal, 1 m³ of fuel for a fuel generator, 1 rod and 10 m³ of water for nuclear (confirmed: Docs `mFuelLoadAmount`, `mSupplementalLoadAmount`, with the header comment). A player's claim that generators use a little power themselves (2021) is contradicted by this.
- **It has to be on a grid with something on it.** One player checklist (2020) says a generator without a load makes nothing and burns nothing. That predates Update 4. Uncertain.
- **Whether a full-power generator burns on during a trip** isn't settled. The wiki says generators stop working; that they also stop burning is inferred. A player saw full belts and pipes after a trip ([Feb 2024](https://steamcommunity.com/app/526870/discussions/0/4202490424036466566/)). It decides how much stock is left at a restart: see T3.
- **The augmenter** counts its own 500 MW in the boost, and boosts add up, not multiply: `(other production + 500 × n) × (1 + 0.1 or 0.3 for each)`. Alone it makes 550 MW. The adding-up is confirmed (header: "accumulated linearly"), the formula is from the wiki. 0.1 and the extra 0.2 are in the Docs file. It boosts what the grid makes, so geothermal swings grow with it (wiki).

## 3. Self-dependence

### What a plant's supply needs

Everything here is confirmed from the Docs file (`mPowerConsumption`, at 100% clock) unless marked.

| Part of the supply | Needs power? |
|---|---|
| Water Extractor | **Yes**, 20 MW |
| Miner Mk.1 / 2 / 3 | **Yes**, 5 / 15 / 45 MW |
| Oil Extractor | **Yes**, 40 MW |
| Resource Well Pressurizer | **Yes**, 150 MW; its Resource Well Extractors none ("Does not require power") |
| Pipeline Pump Mk.1 / 2 | **Yes**, 4 / 8 MW. Without power it lifts 0 m and works as a one-way valve (wiki) |
| Refinery, Blender, Packager, Assembler, Manufacturer | **Yes**, 30 / 75 / 10 / 15 / 55 MW |
| Truck, train and drone supply | **Yes** at the stations: truck station 20, train station and platform 50 each, drone port 100. A locomotive takes 25 to 110. Trucks need fuel, not power |
| Belts, lifts, splitters, mergers, containers, pipes, valves, fluid buffers | No |

So per plant:

| Plant | What stops it when its own grid is dead |
|---|---|
| **Geothermal, Alien Power Augmenter** | nothing. They come back with the lever alone |
| **Biomass Burner** | nothing, as long as it's loaded: by hand, or by a belt from a container. A constructor making its biofuel does need power |
| **Coal** | water (extractors, pumps) and coal (miners, transport). Compacted coal adds assemblers and sulfur; petroleum coke adds oil and refineries |
| **Fuel** | oil extractors or a pressurizer, refineries, and blenders or more for the better fuels; pumps |
| **Nuclear** | water, at 10 m³ before it starts; the whole rod chain, but rods last long, so stock covers it |

### Two kinds of dead

This split is inferred from the facts above. The restart plan depends on it.

1. **Overload.** Demand passed production. The plants still hold fuel and water. Cut the load, pull the lever, and they run on what they hold while their own extractors and miners start. No outside power is needed, if the plant's supply fits within what the plant makes.
2. **Starvation.** The plant ran short of water or fuel, so production fell until the grid tripped. The lever then gives nothing that lasts. The spiral is known: with too little water "they'll provide less water, resulting in electric production plummeting until the grid turns off" ([players, Oct 2024](https://steamcommunity.com/app/526870/discussions/0/4843149028233736686/)).

An overload turns into starvation when the lever is pulled again and again, or when the plant can't be separated from the factories: it burns its stock while its supply doesn't run (inferred).

So "can this grid restart itself?" comes to: *is there, on this grid, a source that needs nothing powered, big enough to run the supply of the next plant?* Those sources are geothermal, an augmenter, loaded biomass burners, and a plant whose stock lasts until its supply runs.

### Known ways out

| Way out | Mark |
|---|---|
| **Separate first**: disconnect the plant from the factories, restart it alone, then join the factories in steps | Confirmed; the most common advice (wiki; players 2020-2024) |
| **Biomass burners** on the water extractors, pumps and miners only, until the plant runs | Confirmed (players 2020-2024, many). One 30 MW burner runs one Water Extractor plus a Mk.1 miner and a Mk.1 pump (29 MW) |
| **Coal first**, then use coal to start oil, fuel and nuclear | Players 2022, 2024 |
| **One generator at a time**, so a small stock starts one instead of half-filling eight | Players 2020 |
| **Feeding by hand**: coal into the generator, biofuel into the burner. Water can't be put in by hand | Players 2020 for the coal; the water part is inferred |
| **Charged batteries on a grid of their own**, joined when needed | Uncertain: players plan it ([Nov 2024](https://steamcommunity.com/app/526870/discussions/0/4625853880055419853/)); nobody was found reporting a restart done with it |
| **A supply grid of its own** for extractors and pumps, run by a small plant or geothermal, so a trip elsewhere never reaches it | Players 2024, several; it prevents starvation |
| **Batteries charged by biomass burners** | **Doesn't work**: see 4 |

## 4. Batteries (Power Storage)

| Fact | Mark | Source |
|---|---|---|
| Holds 100 MWh, charges at 100 MW at most, discharges without limit | Confirmed | Docs: "Maximum Discharge Rate: Unlimited"; header: "there is no cap on output power" |
| Charges only from surplus, and isn't a consumer: charging never trips a grid | Confirmed | Wiki; `TickBatteries` takes the net production |
| Batteries that aren't full split the surplus evenly; they don't charge each other | Uncertain | Wiki |
| Discharges as soon as consumption is above production, for exactly the shortfall | Confirmed | Wiki, header |
| **Biomass burners never charge them**: they make no surplus | Confirmed | Wiki; [players Dec 2024](https://steamcommunity.com/app/526870/discussions/0/4625855867810571227/) |
| The grid trips only when they're empty, so **after a trip the batteries of that grid are empty** | Inferred, from the trip rule | |
| Warns when they've lost a share of their charge, at most once every 10 minutes | Confirmed that it exists. The header's default is 25% lost, the wiki says below 80% | `FGCircuitSubsystem.h` |
| Whether they charge or discharge during a trip | **Not settled.** The game does run its battery step then (`TickBatteries` has an `isFuseTriggered` argument), but what it does isn't public | |
| The charge is in the save (`mPowerStore`) | Confirmed | `FGBuildablePowerStorage.h` |

How long a grid lasts on batteries: `stored MWh ÷ shortfall in MW` hours, whatever the number of batteries. How long they take to fill: at least an hour.

## 5. Switches

### Every switch

- **On, it makes two circuits act as one; off, they're separate** (confirmed: `FGBuildableCircuitSwitch.h`, "allowing them to act as one single circuit when the switch is turned on").
- The game keeps the two levels apart. A **circuit** is what wires join, and a switch always ends it, on or off. A **circuit group** is the circuits joined by switches that are on. Power is added up, and a trip decided, per group (confirmed: `FGPowerCircuit.h`, `FGCircuitSubsystem.h`).
- It's only a bridge: a second connection around it, and turning it off separates nothing (wiki; inferred from the header too).
- New switches start off (wiki).
- **On/off, name and priority are in the save** (`mIsSwitchOn`, `mBuildingTag`, `mPriority`, confirmed).

### Priority switches

| Question | Answer | Mark |
|---|---|---|
| **In what order?** | Highest number first: group 8, then 7, down to 1. "A higher number will be turned off before a lower number" | Confirmed: header, Docs description |
| **No group ("Undefined")?** | Never turned off by the game. "0 (or less) means this switch will never be turned off automatically" | Confirmed: header, wiki |
| **When?** | When production is too low, in place of a trip | Confirmed: Docs, patch 0.8.0.0 |
| **Before or after the batteries are used?** | After they're empty, says the wiki. The game's own text speaks only of production | Uncertain: T5 |
| **How many at a time?** | As many groups as needed. The game turns off, regroups and checks again. Whether it takes a whole group at once or one switch at a time isn't settled: the wiki says the whole group | Uncertain: T4 |
| **If it's still short after all of them?** | It trips like any grid | Inferred |
| **Do they come back by themselves?** | **No.** "It never ever turns them back on"; "Priority switches will only sever connections, they don't reset them". The header has a function to turn them off automatically and none to turn them on | Confirmed for Update 8 ([Feb 2024](https://steamcommunity.com/app/526870/discussions/0/4337600100424198061/)) and 1.0 ([Oct 2024](https://steamcommunity.com/app/526870/discussions/0/4691154661545114935/)). No later patch note read here says otherwise |
| **Working them from afar?** | Any priority switch can turn any other on or off, also on another grid, and a whole group at once | Confirmed: patches 0.8.0.0 and 0.8.2.0, wiki |
| **Do the group buttons work?** | They were broken, and fixed in 1.2.5.0 | Confirmed: patch note |

**What follows for the rules** (inferred, all of it):

- **A switch has no direction.** The game doesn't know which side holds the factory. A priority switch between plant and factories cuts the plant off if its turn comes.
- **What it sheds is what's cut off once it's off.** If another path goes round it, it sheds nothing, and still ends up off.
- **It can shed supply.** If generators sit behind it, turning it off can make the shortage worse.
- **A power plant and its supply are safest behind a switch without a group, or no switch.** The wiki's advice is group 1. Group 1 goes last, but it does go.
- **After a shed, the owner has to turn switches back on by hand.** A save with a priority switch that is off can't tell a shed from a choice.

### Turning a switch back on can trip the main grid

Several 1.0 reports: a part cut off by a switch had its own batteries or generators, and turning the switch on took down a main grid with plenty to spare.

- The parts were batteries that had run empty ([Sep 2024](https://steamcommunity.com/app/526870/discussions/0/4845399746428470831/)), and a factory with four fuel generators ([Q&A](https://questions.satisfactorygame.com/post/66e52690772a987f4a8afe0c), *excerpt*).
- The explanation that fits every report: the part had tripped by itself while cut off, and brought that state along. **Resetting the part first avoids it** (player, Nov 2024; [Q&A](https://questions.satisfactorygame.com/post/66e0a360772a987f4a8aa076), *excerpt*).
- One player couldn't reproduce it (Mar 2025). No patch note read here mentions a fix. So for 1.2: uncertain, T6.

Resetting before joining costs nothing, so a restart plan can say it anyway.

## 6. Consumption

- **Full use** is the Docs file's `mPowerConsumption`. `power × clock ^ 1.321929` for production machines and extractors (confirmed: Docs, header, patch 0.7.0.0). Buildings whose clock can't change carry an exponent of 1.6 that has no effect.
- **Somersloops**: `× (1 + filled slots ÷ all slots)²`, multiplied with the clock's effect. The exponent 2 is confirmed (Docs `mProductionBoostPowerConsumptionExponent`), the formula is the wiki's. Full slots mean 4 times the power. The Docs file gives the Smelter 0 slots although it can be boosted, so that number can't be used as it stands.
- **Idle and standby: 0.1 MW**, for a machine turned off by hand and for one waiting for input or room (wiki; players 2023). An underclocked machine that would use less still takes 0.1 when idle. The number isn't in the Docs file: uncertain as an exact value.
- **Miners start slowly**, and use power while they do, before the first ore (wiki: 10 s).

**Machines whose use varies**

| Building | Use | Source |
|---|---|---|
| Particle Accelerator | 250-750 or 500-1,500 MW, by recipe; rises through the cycle | Docs, per recipe |
| Converter | 100-400 MW; average 250 | Docs; average from the wiki |
| Quantum Encoder | 0-2,000 MW, jumps every 10% of the cycle; average 1,000 | Docs; pattern from the wiki |
| Electric Locomotive | 25 standing still, up to 110; gives some back when braking (wiki) | Docs |
| Train Station | always 50 | wiki |
| Freight platforms | 50 while loading, else 0.1 | wiki |
| Truck Station | 20 while a vehicle is in range, else 0.1 | wiki |
| Drone Port | always 100 | wiki; players 2022 |
| Pipeline pumps | full use, even without flow; 0.1 only with an empty pipe | one player, Update 8, *excerpt*: uncertain |
| Hypertube Entrance | always 10 | wiki |
| Personnel Elevator | 20 while moving, else 0.1 | wiki |
| Portals | up to 1,000 each while starting, then 250 each | wiki; Docs has 250 |
| AWESOME Sink | 30, idle 0.1 | Docs; players 2023 |
| Lights | street light 1, ceiling light 2, floodlight 6 | Docs. What they use while off or by day: not settled |
| Hoverpack | 100 while worn | Docs |

The numbers from the Docs file are confirmed. Those from the wiki alone are uncertain. Signs, the lights control panel and the blueprint designers have no power number in the Docs file.

**New in 1.2**

- **A "Power Consumption Multiplier" game mode**: 0.25, 0.5, 0.75, 1, 2 or 5 (confirmed: patch 1.2.0.0). The headers have the multiplier on factory buildings, lights, locomotives and the Hoverpack. Every number above has to be multiplied by it, so the app has to know the world's setting.
- **Daisy chaining**: buildings can be wired to each other, without a pole (confirmed: patch 1.2.0.0; priority switches and radar towers since 1.2.5.0). A grid can't be read from poles alone.

## 7. What a restart plan could say

A sketch from the facts above, for #567 to decide on. The order is inferred.

1. Take off the Hoverpack.
2. Turn off every switch that separates factories from plants. If there is none, that's the sentence to say: no way to separate without removing wires.
3. Start with the source that needs nothing: geothermal, augmenter, loaded burners, or a charged battery bank on its own grid.
4. Join only the first plant's supply to it: water, then fuel. Wait until the generators are full. Coal before oil, oil before nuclear.
5. Reset, and wait until production is steady and the plant carries its own supply.
6. For each next part: **reset it first, then turn its switch on**. Go on only if the spare power covers that part's *maximum* use, because everything in it starts together.
7. Turn priority switches back on by hand, group 1 first.

A step is safe when `production − current use ≥ maximum use of the part being joined`. It's a cautious test: the game itself only trips on real use.

## 8. Not settled: candidates for the Power Test World

| | Question | Build | Look at |
|---|---|---|---|
| **T1** | Does a save show a trip? | One coal generator, too many constructors, let it trip. Save, load | The lever after loading; what the save holds next to a save from before the trip |
| **T2** | Does equal count as enough? | One 30 MW burner; 30 MW of machines (a Water Extractor and a Packager, both working) | Whether it trips |
| **T3** | **Do full-power generators burn during a trip?** | A coal generator with full stock and its supply cut off, tripped | Coal and water in it, after 1 and after 5 minutes |
| **T4** | One switch or a whole group? | Two priority switches in group 8, each with 20 MW; a shortage of 10 MW | How many turn off |
| **T5** | Batteries first, or switches first? | The same, plus one charged battery | Whether anything is shed while the battery has charge |
| **T6** | **Does a tripped part still take down a healthy grid in 1.2?** | A healthy grid with 200 MW spare; behind a switch, a battery with a few machines, run until empty. Turn the switch on: once as it is, once after a reset | Whether the main grid trips |
| **T7** | What do batteries do during a trip? | A tripped grid joined to a charged battery bank; and one tripped with generators running | The charge, over a few minutes; whether the lever then holds |
| **T8** | Does a restart from separate batteries work? | A starved coal plant; a charged battery behind a switch | Whether the plant ends up carrying itself |
| **T9** | Does a sub-grid without generators or batteries come back by itself? | Machines behind a switch, off then on | Whether the lever is needed |
| **T10** | How big is the restart peak, and is it ever above "max consumption"? | Ten constructors, half of them idle; one clocked to 200%. Trip, reset | The graph's peak against its maximum; whether the maximum counts the clock speed (the header says "no potential set") |
| **T11** | Do priority switches work without power? | A tripped grid with a priority switch; another one far away | Whether it turns on and off from afar |
| **T12** | What do lights, signs, pumps without flow and an idle radar tower use? | One of each on a grid with a burner | The consumption figure, by day and by night, on and off |
| **T13** | Does a priority switch turn off when it's no use? | A group 8 switch with a second wire round it, and one with generators behind it | Whether they turn off |

T3 and T6 weigh most: they decide whether a grid that overloaded can restart on its stock, and whether "reset first" is a rule or only a precaution.

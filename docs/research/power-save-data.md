# What a save holds of power

Research for [#562](https://github.com/tmaartent/SatisfactoryLedger/issues/562), under the map [#561](https://github.com/tmaartent/SatisfactoryLedger/issues/561). Researched 2026-12-30, on `main` at `c52dd562`.

**The main findings.**

1. **The circuits are saved**, with an id and every member. Worked out again from the wires, they come out the same in all 30 saves read.
2. **Demand is saved too**, per building: `mTargetConsumption`, in MW, at the moment of saving. Neither ADR-0021 nor the enhancements page has it right ([below](#adr-0021-against-the-enhancements-page)).
3. **Coal, fuel and nuclear generators don't throttle.** They burn at full power whatever the grid asks. Only biomass burners follow the load.
4. **A trip is not saved**, nor is a battery's flow, a generator's load, or whether a building has power.

## How sure each statement is

- **Save**: counted in a real save, with a throwaway probe on our own library.
- **Header**: read in the game's headers. `UPROPERTY( SaveGame )` means the field is written. The headers hold no function bodies.
- **Docs**: the game's `en-US.json`.
- **Wiki**: the community wiki, not checked in the game.
- **Inferred**: my reasoning. Not verified.

## Sources

1. **Real saves**, read from copies: the owner's big world `Clean Stop.sav` (save version 60, build 523335), 24 other saves of theirs (versions 46 to 60) and the 5 fixtures. 30 were read. Two more, both exported by a web calculator (`Clean Stop_CALCULATOR.sav` and `… (2).sav`), can't be read by our library (`EndOfStreamException`); not looked into.
2. **The game's headers**: `CommunityResources/Headers.zip` of the installed game, `Source/FactoryGame/Public/`: `FGCircuit.h`, `FGPowerCircuit.h`, `FGCircuitSubsystem.h`, `FGCircuitConnectionComponent.h`, `FGPowerInfoComponent.h`, `FGBuildablePowerBooster.h`, `FGGameState.h`, and in `Buildables/`: `FGBuildableCircuitBridge.h`, `FGBuildableCircuitSwitch.h`, `FGBuildablePriorityPowerSwitch.h`, `FGBuildableControlPanelHost.h`, `FGBuildablePowerStorage.h`, `FGBuildableGenerator*.h`, `FGBuildableFactory.h`, `FGBuildableLightSource.h`.
3. **The Docs file**: `CommunityResources/Docs/en-US.json`. Its power fields equal those in our test fixture (0 differences).
4. **Our library**, `external/SatisfactorySaveNet` at `6904cbe`, and our reader, `src/Modules/World/SatisfactoryLedger.World.SaveFile/`.
5. **The wiki**: [Power](https://satisfactory.wiki.gg/wiki/Power), [Priority Power Switch](https://satisfactory.wiki.gg/wiki/Priority_Power_Switch), [Geothermal Generator](https://satisfactory.wiki.gg/wiki/Geothermal_Generator), [Alien Power Augmenter](https://satisfactory.wiki.gg/wiki/Alien_Power_Augmenter), [Lights Control Panel](https://satisfactory.wiki.gg/wiki/Lights_Control_Panel).

## The short answer

"Library" is SatisfactorySaveNet; "reader" is our `SaveFileReader`.

| Asked | Saved? | Where | Library | Reader |
|---|---|---|---|---|
| Circuits, ids, members | **Yes** | `FGPowerCircuit`: `mCircuitID`, `mComponents` | Yes | No |
| Which circuits a closed switch joins | **No** | work out from the switches | – | No |
| Wires | Yes | `Build_PowerLine_C`: two ends (extra data), `mWireInstances`, `mCachedLength` | Yes | Only "has a wire", for pumps |
| Joins without a wire | Yes | `mHiddenConnections` on the connection | Yes | No |
| Switch on or off, name, priority | Yes | `mIsSwitchOn`, `mBuildingTag`, `mPriority` | Yes | No |
| Battery charge | Yes | `mPowerStore`, in MWh | Yes | No |
| Battery charging or discharging | **No** | | – | – |
| A tripped grid | **No** | `mIsFuseTriggered` isn't a saved field | – | – |
| What a consumer asks for | **Yes** | `FGPowerInfoComponent.mTargetConsumption` | Yes | No |
| What it gets, whether it has power | **No** | `mActualConsumption`, `mHasPower` aren't saved (portals cache one) | – | – |
| What a generator can make now | Yes | `mDynamicProductionCapacity`; `mBaseProduction` for geothermal and augmenter | Yes | No |
| A generator's load | **No** | `mLoadPercentage`, `mDynamicProductionDemandFactor` aren't saved | – | – |
| The grid's graph and totals | **No** | none of `FPowerCircuitStats` is saved | – | – |
| Clock speed, somersloop boost | Yes | `mCurrentPotential`, `mCurrentProductionBoost` | Yes | Yes |
| Standby, producing | Yes | `mIsProductionPaused`, `mIsProducing` | Yes | No |
| The "No Power" game rule | Yes | `mCheatNoPower` on the game state | Yes | No |
| The world's power use setting | Yes (Header) | `mEnergyCostMultiplier` on the game state, 1 by default; not in any save looked at | Not seen | No |

**A missing property means its default**: no `mIsSwitchOn` is off, no `mPriority` is 0, no `mTargetConsumption` is 0. No switch holds an explicit "off" (inferred from the absence, and it fits: in the big world, each circuit fed only through such a switch has no generator).

**Does the library read it right? Yes, for everything above** (Save). No power object left unread bytes, every wire's two ends exist, and the ids in the circuit subsystem equal the ids on the circuits.

## Grids

The game has two levels (Header):

- **A circuit** is what wires and hidden joins connect. This is saved.
- **A circuit group** is the circuits joined by closed switches: "circuits logically working as a single circuit". Production, load, batteries and the fuse are reckoned per group. **This is what a player calls a grid, and it isn't saved.**

### The big world, counted

| | Count |
|---|---|
| Wires | 10,623 |
| Power connections | 11,012 |
| Circuits from wires and hidden joins | 90, with 10,884 members |
| Circuits saved | 70, with 10,793 members |
| Saved circuits found again, member for member | **70 of 70** |
| Worked out but not saved | 20 (91 members), **all of them only poles and wall outlets** |
| Groups, through closed switches | 6 |
| Groups, through control panels too | **3** |

- **The 20** are poles wired to nothing that makes or uses power. The game drops such a circuit as "trivial" (`IsTrivial`, Header). In the other saves the only extra members are power towers, also poles.
- **All 30 saves agree**: every saved circuit is found again exactly, and nothing is left over but poles.
- **Wires alone aren't enough**: they give 132 parts instead of 90.
- **Two outlets list a wire that isn't theirs**: `mWires` names an existing wire whose ends are two other outlets. Taking the wire's own ends is right; it gives the game's circuits.

**The 3 groups**: the main grid; 125 members of lights and outlets behind a power switch that is off; and 2 floodlights wired only to each other.

**The main grid at the moment of saving**: 164,393 MW asked, 377,795 MW from fuel, coal and nuclear, 502 MW base (the augmenter's 500; 2 from a locomotive), 14 batteries full. The augmenter's boost comes on top.

### Joins without a wire

All from `mHiddenConnections`, each noted on both sides (824 references, 0 one-sided):

- **Powered rails**: a `ThirdRail<n>` component on the railroad subsystem, joined to 63 stations, 252 freight platforms and 31 locomotives. A rail network is a member of a circuit like any other.
- **Power towers** (31 with their platforms) and **double wall outlets** (18): their own two connections.
- **Elevators**: with each of their floor stops (16).
- **A worn hover pack**: joined to what it hangs on, drawing 100 MW. It's a consumer that walks away.

### Lightweight buildables

None holds power: of 86 lightweight classes (136,607 pieces) in the big world, none is a pole, outlet, light or wire. Those are all ordinary objects.

### Ids

"This ID may change at any time … Do not save copies of it!" (Header). A circuit id identifies a grid within one save, not from one save to the next.

## Switches

- **What it is**: a *circuit bridge* with two connections, each on its own circuit. On, it joins the two into one group; off, it doesn't.
- **Big world**: 69 switches: 61 priority (all on), 8 plain (4 on, 4 off). One has both ends on the same circuit, so it switches nothing.
- **Name**: `mBuildingTag`, in 59 of the 61 priority switches; none of the plain ones has one, though all have `mHasBuildingTag`.
- **Priority**: 1 to 8 (Wiki), higher off first; "0 (or less) means this switch will never be turned off automatically" (Header). Big world: 32 at 0, then 3, 8, 7, 7 and 4 at 1 to 5.
- **Whether a player or the game turned it off isn't saved.**
- **The lights control panel is a bridge too** (Header: it extends `AFGBuildableCircuitBridge`), with an `UpstreamConnection` and a `DownstreamConnection`. It has no switch of its own, so it always joins (inferred). Leave it out, and lights behind it look like a dead grid: 3 false grids in the big world, 3 in each of the four `Do-over`/`Stop` saves that have panels and were checked.

## Batteries

Only `mPowerStore`, in MWh, 0 to 100. All 14 in the big world and all 30 in five other saves are full, so **no half-full battery was seen**. The Docs file has the rest: capacity 100 MWh, charging at 100 MW at most. No limit on discharging is given.

## Trips

**Not saved.** `mIsFuseTriggered` is a plain replicated field on the circuit and on the power info, without `SaveGame`. None of the 20 saves examined for this has a grid that asks for more than it can make, other than grids with no production at all, so none is likely to be of a tripped grid.

What a tripped save would look like is unknown. A machine on a grid without any production stops and asks for only 0.1 MW (Save: 66 machines on 4 such grids in two worlds), so after a trip **the saved demand probably understates what comes back at the restart** (inferred). Clues to look for: every machine on the grid idle, though it has its inputs.

By the wiki, a grid with no generators just goes dark; it doesn't trip.

## Consumers

### The saved demand is exactly the Docs formula

    MW = mPowerConsumption × clock ^ mPowerConsumptionExponent × boost ^ 2     (never under 0.1)

Checked on all 3,713 machines, pumps, stations, lights and so on in the big world, and the same in the other 7 saves where it was tried: **every one** asks for exactly this when it's producing, or 0.1 MW when it isn't. No other value occurs. For the three variable machines it lies within the recipe's range.

- **The world's power use setting** (`mEnergyCostMultiplier`) is 1 in these worlds, so how it enters the formula is unverified; presumably it multiplies the result.
- **The exponent** is 1.321929 for machines and extractors, 1.6 for the rest. The somersloop exponent is 2 everywhere.
- **0.1 MW** is what everything idle asks for: out of inputs, blocked or on standby. The save doesn't say which, but `mIsProductionPaused` marks standby. The number itself isn't in the Docs file.
- **So the save gives demand now, and the Docs file gives demand with everything running.** Main grid: 164,393 MW now; 200,714 MW with everything running, variable machines at their mean; 259,289 MW with every variable machine and train at its peak.
- **Lights ask for their full power even without any** (48 street lights on 4 dead grids in `Stop.sav`). Lights set to go out by day (`IsTimeOfDayAware`): none in these saves; by the wiki they use nothing then.
- **With the "No Power" rule**, machines run without a wire and still save their demand. **All five fixtures have `mCheatNoPower` on**: they can't show a shortage or a trip.

### Which use varies

| Building | Docs | In the save |
|---|---|---|
| Particle Accelerator, Converter, Quantum Encoder | per recipe: `mVariablePowerConsumptionConstant` to constant + factor (43 recipes). 250–750 or 500–1,500; 100–400; 0–2,000 MW | the value of that instant, somewhere on its curve. The curve isn't in the Docs file |
| Train | 25–110 MW per locomotive | that instant; 25 to 88 MW seen |
| Freight platform, truck station | 50, 20 MW | 0.1 unless transferring: 8 of 252 platforms at 50 |
| Elevator | 20 MW | 0.1 when standing still |
| Portal | 250 MW | 250; teleporting costs extra, not in the Docs file (0). The save has `mTeleportPowerConsumption` |

### What has no known number

- **Drop pods** (52 in the big world): not in the Docs file. The save gives it: 12 ask for 40 to 300 MW, the rest for nothing. They're part of the map, not built.
- **Lights control panel**: no number in the Docs file, and no power info in the save. The wiki says 2 MW; nothing in the save supports that.
- **Resource well extractors, dimensional depot uploaders, valves, storage**: 0 in the Docs file and never on a circuit. They use none.

Everything else on a circuit in the big world has a number.

## Generators

- **Capacity now** (`mDynamicProductionCapacity`) is there exactly when the generator is running, and is then its Docs power × its clock speed (0 exceptions in 8 saves). Big world: 362 of 429 running; the 67 others are 60 fuel and 7 coal generators, 66 of them without fuel.
- **`mIsFullBlast`**: "true if the generator should always produce at full capacity; false if it should only produce on-demand" (Header). Docs: true for coal, fuel and nuclear; **false for the biomass burner**. Save: true on all 429.
- **They do burn at full power** (Save): two saves of the big world lie 281 played seconds apart, on a grid asking for 43% of what it can make. All 27 nuclear plants burning uranium or plutonium lost the fuel of 278 to 283 seconds at **full** power. At 43% it would have been about 121. The wiki says the same.
- **Biomass burners**: 19, 18 and 18 in three early saves, each with capacity 30 MW; their load isn't saved, but follows from the grid's demand.
- **Geothermal**: `mBaseProduction` is that instant's power (18 seen, 80 to 590 MW). The Docs file has a factor of 200 and a 60 s cycle but **no purity**; the wiki has 50–150, 100–300 and 200–600 MW for impure, normal and pure. The save names the geyser; our `resource-nodes.json` has no geysers.
- **Alien Power Augmenter**: 500 MW base is saved. The boost isn't, but follows: 10% (Docs), and 20% more while `mCurrentFuelClass` is the Alien Power Matrix (Docs). By the wiki it counts over all production on the grid, augmenters included.

## Numbers from the Docs file

**Present**: power use, exponents, variable recipes, generator power, battery capacity and charging speed, augmenter, lights, trains, hover pack.

**Missing**: geyser purity's effect, the variable machines' curve, teleporting, idle use (0.1), how many wires a connection takes, drop pods.

**Our Catalog imports only** the power of burning generators. `BuildingDto` and `ExtractorDto` skip `mPowerConsumption` and its exponent, recipes' variable power isn't read, and these groups aren't mapped at all: `FGBuildablePowerStorage`, `FGBuildableGeneratorGeoThermal`, `FGBuildablePowerBooster`, `FGBuildableLightSource`, `FGBuildableFloodlight`, `FGBuildableResourceSink`, `FGPipeHyperStart`, `FGBuildableRailroadStation`, `FGBuildableFrackingActivator`, `FGBuildableRadarTower`, `FGBuildablePortal`, `FGBuildablePortalSatellite`, `FGBuildableElevator`, `FGBuildableFactory` and `FGBuildableJumppad` (jump pads), `FGVehicleDescriptor` (trains).

## ADR-0021 against the enhancements page

| Claim | Verdict |
|---|---|
| ADR-0021: a grid's demand isn't in the save | **Wrong.** There's no total per grid, but every consumer's demand is saved, and so is its circuit. Adding them up gives it |
| Enhancements page: the save has the power circuits | **Right** |
| Both: generators throttle down to the demand | **Wrong** for coal, fuel and nuclear; right only for biomass burners |
| ADR-0021's decision: count generators at full power | **Right**, and as a fact rather than an assumption. Its consequence "a generator at 40% load burns 40% of its fuel" is wrong, except for biomass burners |

The card "What a generator really burns" is then only about biomass burners. ADR-0021 and the card weren't changed here.

## Still unknown

For the Power Test World:

1. What a save of a tripped grid holds: demand, generators, and whether it's still tripped after loading.
2. Whether a generator on a tripped grid keeps burning fuel, and keeps its saved capacity.
3. A half-full battery, and how fast one can discharge.
4. A priority switch the game itself turned off, and whether anything in the save tells it from one turned off by hand.
5. Whether a control panel with its lights turned off still joins its two sides, and whether it uses power.
6. A light that's switched off or out by day: is its saved demand 0?
7. A jump pad's use, and the biomass burner's fuel at part load: neither checked in a save.
8. The world's power use setting at another value: where it shows in the save, and whether the saved demand includes it.

That world must have the "No Power" rule **off**.

# Each Pipeline Manual rule's trigger in a save

Research for [#103](https://github.com/tmaartent/SatisfactoryLedger/issues/103), under the map [#102](https://github.com/tmaartent/SatisfactoryLedger/issues/102). Researched 2026-11-29.

**Sources:**
- *The FICSIT Inc. Plumbing Manual: A Guide to Pipelines*, McGalleon, v1.4, 21.08.2022, Update 5 + 6 ([PDF](https://static.wikia.nocookie.net/satisfactory_gamepedia_en/images/3/39/Pipeline_Manual.pdf), 18 pages). All 18 pages were read as extracted text. The diagrams couldn't be rendered, so only their labels were read. Quotes below are the manual's own words, with its spelling.
- The repo at `origin/main`:
  - `src/Modules/World/SatisfactoryLedger.World.SaveFile/GameClasses.cs`, `SaveFileReader.cs`, `ConnectionBuilder.cs` and `SavedLogistics.cs`
  - `src/Modules/World/SatisfactoryLedger.World.Domain/Pipes/` (`HeadLift`, `PipePiece`, `PumpLift`, `FluidOutput`)
  - `src/Modules/World/SatisfactoryLedger.World/Map/PipeHeadLifts.cs`
  - ADR-0023, ADR-0034, BR-A6 and BR-A22 in `docs/domain/business-rules.md`, and `GLOSSARY.md`

## What the ledger has of a pipe network today

This is the baseline every row below refers to.

- **Pieces:** every pipe, junction, pump, valve and fluid buffer, as `SavedLogistics`, with:
  - its class, so its tier is known: Mk.1 is 300 m³/min and Mk.2 is 600 m³/min, from the Docs file's `mFlowLimit`;
  - its position, and a pipe's curve points (`mSplineData`), which give heights;
  - its contents at save time: `mFluidBox` in m³, for pipes, pumps and junctions;
  - a buffer's stock;
  - `LooseEnds`.
- **Pumps:** `PumpsInto` is the piece on `Connection1`, its outlet (`GameClasses.PumpOutletPort`). The head lift is the Docs file's `mDesignPressure`, at 20 or 50 m.
- **Valves:** a valve is read as a plain pipe (`LogisticsKind.Pipe`). `IsPump` excludes it. Neither its direction nor its `mUserFlowLimit` is read.
- **Links:** `PipeLinks` records which pieces touch, without direction (`ConnectionBuilder`, kept since snapshot version 13). Each network is **one hub** in the flow (ADR-0023, BR-A6): it takes evenly from its feeders and shares evenly over the inputs it feeds. Only the pipes at the network's edge carry their own flow. The pieces inside carry nothing of their own.
- **Fluid:** each network's fluid comes from `FGPipeNetwork.mFluidDescriptor`. Gases are known from `RF_GAS`.
- **Machines:**
  - the recipe and clock speed;
  - `InputContents` and `OutputContents`, in litres;
  - each pipe connection's direction, from the port name.
  - Recipe outputs come in the Docs file's `mProduct` order. Nothing yet marks a **secondary output**: neither the code nor the glossary has the term.
- **Head lift** (BR-A22, `HeadLift.Reaches`) is estimated per piece, beside the hub, from heights and pump outlets:
  - each fluid output gives 10 m;
  - each pump gives its `mDesignPressure`, and pumps don't stack;
  - gas needs none;
  - a fluid buffer gives no head lift;
  - valves pass fluid both ways.
- **Not read:**
  - a pump's power state;
  - a valve's direction and limit;
  - a pipe's volume, so not how full it is;
  - a buffer's capacity and height;
  - the Docs file's `mMaxPressure`, which `PumpDto` mentions only in a comment.

**Column key:**
- **Hub?** *beside* means the check works on the pieces, heights and `PipeLinks`, next to the even hub. *needs order* means the rule depends on which branch fills first or on flow per inner piece, which the hub erases.
- **Kind:**
  - *risk* is a design risk, checkable from one save;
  - *evidence* is a state at save time that hints at a problem, but one moment proves nothing;
  - *over time* is behaviour that one save can't show;
  - *advice* is not a check at all.

## The rules

| # | Page | The manual's advice | Trigger in a save | What the ledger reads today | Hub? | Kind |
|---|---|---|---|---|---|---|
| 1 | 3 | "Full Pipes are happy Pipes". "A pipe can only flow at maximum speed if it is full. At 50% full it can only flow half as fast." | A piece whose `mFluidBox` is well below its volume while the model sends flow through it (or through its network). | Contents in m³: yes. The pipe's volume: no. Flow: edge pipes only. Inner pieces show only the network's total. | beside (contents); needs order for an inner piece's own flow | evidence |
| 2 | 3, 6 | "Mk. 1 Pipes can handle 300 m³/min maximum, Mk. 2 Pipes … 600". "Junctions have no Flow Rate limit". | An edge pipe whose flow is at or above its tier's capacity. An inner pipe carrying more than 300 or 600 m³/min. | Edge pipes: yes, as a bottleneck (BR-A6). Inner pipes: no (ADR-0023, Consequences). | beside for edge pipes; needs order for inner ones | risk |
| 3 | 3, 4 | "Gravity-Bound: Pipes will always flow down first". Pipes fill "A, then B, then C… because of gravity". | Branches at different heights off one network: the lowest fills and is served first. | Heights: yes. The even hub shares evenly instead (BR-A6). | **needs order/height** (a solver change, not a check) | over time, plus a steady-state priority the hub can't express |
| 4 | 4 | A machine "tries to empty at maximum speed"; "flow rate fluctuates… on average… the target flow rate". | none | none | none | over time |
| 5 | 5 | "Head Lift… is transmitted through full pipes and does not decline in them." | A piece above its reach. | Yes: BR-A22's "short of head lift", shown as a warning. | beside | risk (already found) |
| 6 | 5, 7 | "unpowered Pumps: they block Head Lift. Valves do not". "Pumps that are not powered set the Head Lift on the exit side to 0 m!" | A pump with no power, or on a circuit that's off, with pieces past it above the reach the pump's inlet side gives. | No power state. BR-A22 treats every pump as lifting. | beside (BR-A22, run with that pump lifting 0) | risk, once power is read. Blackouts are over time. |
| 7 | 5 | "gas does not have Head Lift… Pipeline Pumps do not work. Buffers also cannot compensate the Flow Rate". | A pump, or a fluid buffer used to steady flow, in a network carrying a gas. | Gas: yes (`RF_GAS` and contents). Pumps and buffers: yes. | beside | risk: a pump that does nothing, a buffer that can't output |
| 8 | 5 | A pump in the "valleys" of a horizontal line speeds filling. | none | none | none | advice, over time |
| 9 | 5 | Machines and freight platforms give 10 m, Mk.1 pumps 20 m, Mk.2 50 m, buffers 8 or 12 m "based on fill height". | The inputs of the reach estimate. | 10 / 20 / 50 m: yes (BR-A22). A buffer's head lift: no (ADR-0034, Simplifications). Buffer stock: yes. | beside | input to rules 5, 6 and 17 to 19 |
| 10 | 5 | "All Machines have a tolerance of ca. 12%: If you go above the maximum Head Lift, the Flow Rate will be reduced to 0". "Build your Factories so you aren't near the limit." | A piece above the design reach (10, 20 or 50 m) is *at the limit*. One above the max reach (12, 22 or 55 m) has *no flow*. | The design reach: yes. `mMaxPressure`: not imported (comment in `PumpDto`). 12 m for machines: not in the Docs file. | beside | risk |
| 11 | 6 | Splitting: "Pipes try to have equal pressure everywhere", so work pressure divides over the outputs (800/3 = 266.66). | Where the even share would push one inner pipe past its capacity. | The even share: yes (BR-A6 agrees with the manual). Per inner pipe: no. | **needs order** (per-piece flow) | risk |
| 12 | 7 | Pumps "don't increase Flow Rate and are not needed on pipelines that do not move up vertically." | A pump whose removal leaves every piece past it within reach: it adds nothing. | Yes: run `HeadLift.Reaches` without that pump and compare. | beside | risk (wasted power), not a failure |
| 13 | 7 | "Head Lift from Pumps does not stack… Leave vertical distance between them!" | A pump whose top plus head lift is no higher than the reach coming in, usually a pump just past another. | Yes: BR-A22 already doesn't stack, so the check is rule 12 for that pump. | beside | risk (wasted power) |
| 14 | 7 | Pumps "prevent backflow - they are one-directional". | A pump built backwards: its `Connection1` faces the side the fluid outputs are on, and its `Connection0` only consumers. | `PumpsInto` and `PipeLinks`: yes. ADR-0034 counted 16 the other way round in the owner's save, some "reached through a loop". | beside (a walk over `PipeLinks` from each side) | risk |
| 15 | 7, 8 | "Pipes that dip and then rise back to the same height do not need pumps". Pump and gravity head lift "stack (only after the pump)". "Head Lift gets measured from the center of a Pipe or Pump." | The reach estimate itself. | Yes: BR-A22's reach doesn't decline along pipes. A pump's height is the actor's `Position.Z`, not certainly its centre. | beside | input, plus a calibration note |
| 16 | 7 | "A Pump will show about 1.5 m Head Lift on a flat horizontal pipe. This is the default Pressure." "They have no Flow Rate limit". | none | none | none | advice |
| 17 | 9 | "To fill a Buffer, the Pipe connected to it needs to be able to supply a Head Lift equal to the Buffer's height" (8 or 12 m). | A buffer whose position plus 8 m (`Build_PipeStorageTank_C`) or 12 m (`Build_IndustrialTank_C`) is above the reach at its port. | The buffer's position and class: yes. BR-A22 takes a buffer's top as its position, without its height. | beside | risk |
| 18 | 9 | "Buffer Head Lift is proportional to the amount of fluid inside them": half full gives 6 m (industrial) or 4 m (small). | A buffer that should lift, as in a water tower (p. 17), gives fill ÷ capacity × 8 or 12 m. | Stock: yes. Capacity (400 / 2400 m³): not read. Today a water-tower build would show as "short of head lift": a false positive. | beside | input to the estimate; evidence (fill is one moment) |
| 19 | 9 | "Unless it has a Head Lift of 1.5 m, it won't output the fluid as fast as it flows into it": 75 m³ in the small, 300 m³ in the industrial. | A buffer holding less than 75 or 300 m³ while the model counts on it to pass or supply fluid (BR-A9). | Stock: yes. | beside | evidence |
| 20 | 9 | "Buffers connected with each other try to balance themselves. Connected in series, this leads to heavy sloshing. Connected in parallel… mostly resolved." | Two buffers on one path, where fluid from a source must pass through one buffer (both its ports linked) to reach the other. | Buffers and `PipeLinks`: yes. Which buffer port is which: read as an undirected `Connection`. | beside (topology) | risk; the sloshing itself is over time |
| 21 | 10 | Valves "don't allow backflow and make it possible to limit Pipe Flow Rate". | A valve built backwards, the same way as rule 14. A valve whose limit is below what the model sends through it. | Neither the valve's direction nor `mUserFlowLimit` is read. ADR-0034: "valves pass fluid both ways". | beside | risk, once read |
| 22 | 10 | "When the Pressure inside a Pipe isn't big enough (… the Pipe isn't full), Valves output less than the Limit". "Valves in series… add unnecessary delays… do not reduce the possible Flow Rate". | none | none | none | over time |
| 23 | 10 | "No unlimited Pipes!… Sum of Flow Limits = Input Flow"; otherwise "Most of the fluid goes to the Pipe without a Valve!" | A junction where some branches have valves and others don't, or where the valve limits don't add up to what comes in. | No valve limits. The junctions and branches are in `PipeLinks`. | beside (topology); the misrouting itself needs order | risk, once limits are read |
| 24 | 11, 13 | At 600 m³/min in one pipeline, backflow "happens at the very first junction and is the reason they suddenly lose flow rate… can only be avoided by not using full pipe capacity." | A Mk.2 pipe carrying about 600 m³/min into a junction. Seen from the hub: a network whose intake is 600 or more through a single feeding pipe. | Edge pipes' flow and the network's intake: yes. Inner pipes: no. | beside for single-feed networks; needs order inside | risk |
| 25 | 12 | "1) Connection Issues… Pipe full, Input ok, Somehow empty… resolved by rebuilding the pipes." | Two pieces touching end to end (by position), where one is full and the other empty but they aren't linked. Also loose ends. | `LooseEnds`: yes. Contents: yes. A near-but-unlinked check from curve end positions: no. | beside | evidence |
| 26 | 12 | "2) Head Lift Issues: usually caused by overestimating the 10 m Head Lift from machines or by bad pump placement." | Rule 5. | Yes (BR-A22). | beside | risk (already found) |
| 27 | 12 | "Snapping a pump to a pipeline leaves a bit of pipeline inside the pump - rebuild the pipe". | none | none | none | advice |
| 28 | 12 | "Pipes have volume. It takes time for them to fill." "Use short pipe networks… process fluids near their sources." | Perhaps a long network as a metric. The manual draws no line. | Curves give length. | beside | advice, over time |
| 29 | 12 | "If one of the outputs of a machine with multiple outputs gets full, it will stop producing." | A machine whose fluid output is full in `OutputContents`, or whose fluid output pipe takes less than it makes: typically a secondary output. | `OutputContents`: yes. The model's output-blocked utilisation (BR-A1): yes. | beside (already in the model as a finding) | evidence; the model's version is a finding, not a design risk |
| 30 | 13 | "1. Always build your Feed Pipeline level to or above the machine inputs. Avoid building it below them!" "No machine gets fed until the entire pipe network has the same fluid levels." | A network feeding machine inputs where the pieces between its feeders and an input run below that input's height. Simplest form: an input's edge pipe whose curve rises into the machine, its lowest point below the end at the machine. | Curves, heights and which end is beside the machine (`PipeHeadLifts.EndBeside`): yes. | beside (geometry only) | risk |
| 31 | 13 | "2. Make sure to prefill the machines - A machine input can hold 50 m³ of fluid." | A machine whose fluid input in `InputContents` is well below 50 000 L. | `InputContents` in litres: yes. | beside | evidence, over time |
| 32 | 13 | "3. If you still have problems, turn the Pipe Network into a Loop… This resolves the backflow issue". "Mostly… needed for… maximum flow rate (600m³/min)". | A network with an intake near 600 m³/min whose `PipeLinks` form a tree, with no cycle. | `PipeLinks`: yes (cycle detection). Intake: yes (the hub). | beside | risk (pairs with rule 24) |
| 33 | 14 | Feeding a by-product (Water) "back to the first Refinery… the second Refinery would get clogged if its output pipe is simply connected to the first refinery's input pipe." The fixes: underclock and valve-limit the extractors; dedicate refineries to the by-product; feed it to other machines; package and sink it (worst). | A network fed by a machine's **secondary fluid output** and by another source of the same fluid (an extractor), whose feeders can supply more than its inputs take. In the game the secondary output backs up, and its machine stops (rule 29). | Feeders, inputs and rates: yes (hub). Recipe outputs: yes, in `mProduct` order. "Secondary output" isn't modelled yet: the first `mProduct` is presumably the main one, to confirm. The even hub takes evenly from every feeder, so the model sees a shortfall spread, not a clog. | beside | risk (the map's "medium" check) |
| 34 | 15 | Flow Equalizer and Flow Compensator (buffer and valve circuits) are "really just for neatness". | none | none | none | advice |
| 35 | 16 | VIP junction "prioritizes the lowest input"; VOP "prioritizes the lowest output… basically just an expanded Overflow Junction". "Remember to power the Pumps!" | A priority built from height. | Heights: yes. The even hub can't express priority. | **needs order/height** | not a risk; a source of false positives for rules 12 and 13 (its pumps) and of misread flows |
| 36 | 17 | Overflow Junction: a pump plus a heap about 8 m tall. Flow goes over only "once the bottom exit backs up". | As 35. | As 35. | **needs order/height** | not a risk |
| 37 | 17 | Water Tower: a buffer high up, valve set to 0. "As long as the pipes run below the buffer, no pumps will be needed." | A buffer above the pipes it feeds, with no pumps. | BR-A22 gives buffers no head lift, so these show "short of head lift": a false positive, fixed by rule 18. | beside | not a risk; a false-positive source |
| 38 | 17 | Two-way pump: "gives… Head Lift to rise, but does not prevent backflow". | A build that lets fluid pass a pump both ways. | BR-A22: "fluid doesn't go back through a pump". Rule 14 would flag such a build. | beside | not a risk; a false-positive source for rule 14 |
| 39 | 18 | Sample solutions (VIP for aluminium water backup, generator priority, flooding pipes with 600 valve limits, a water tower raising many pipes). | none new | none | none | examples of rules 33 and 35 to 37 |

## What it adds up to

**Checkable beside the hub, with what the ledger reads today:**
- rule 2 (edge pipes) and rules 5 and 26, which are found already;
- **7**, a pump or buffer on gas;
- **12 and 13**, a pump that adds nothing;
- **14**, a pump built backwards;
- **17**, a buffer too high to fill;
- **20**, buffers in series;
- **24 and 32**, 600 m³/min through one pipe in a tree network;
- **30**, a feed line below the inputs;
- **33**, a secondary output fed back beside another source, once "secondary output" is defined.

**Checkable beside the hub once the save reader reads more:**

| Rule | Needs |
|---|---|
| 6, an unpowered pump | the pump's power state |
| 10, the 12% tolerance | `mMaxPressure`, plus the 12 m for machines, which comes from the manual, not the Docs file |
| 18, buffer head lift | buffer capacity |
| 21 and 23, valves | a valve's direction and `mUserFlowLimit` |
| 1, how full a pipe is | pipe volume |

**Evidence only** (a moment in the save, not a design): rules 1, 19, 25, 29 and 31.

**Needs order or height that the hub erases:**
- rule 3, the lowest fills first;
- rule 11, and rule 2 inside a network: flow per inner pipe;
- rules 35 and 36, priority circuits.

These belong to the steady-state solver in #102's "Not yet specified", not to checks.

**Behaviour over time** (can't be checked): rules 4, 8, 22, 28, and the sloshing and filling behind 20 and 31.

**False-positive sources** to handle in any probe:
- water towers (rule 37), until rule 18 is in;
- two-way pumps (rule 38) against rule 14;
- VIP, VOP and overflow circuits (rules 35 and 36) against rules 12 and 13;
- pumps "reached through a loop" (ADR-0034) against rule 14.

The manual is a community guide from before 1.0 ("Not yet officially approved by Jace!", p. 2). Its numbers match the current Docs file where both have them, but every rule taken from it is the owner's call (`docs/domain/possible-enhancements.md`).

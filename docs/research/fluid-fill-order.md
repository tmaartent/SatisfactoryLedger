# Can a fluid model predict a pipe's fill order and overflow?

Research for [#107](https://github.com/tmaartent/SatisfactoryLedger/issues/107), under the map [#102](https://github.com/tmaartent/SatisfactoryLedger/issues/102). Researched 2026-11-29. Follows `docs/research/pipe-manual-rules.md` on branch `research/pipe-manual-rules` ([#103](https://github.com/tmaartent/SatisfactoryLedger/issues/103)), whose rules 3, 11, 23, 24, 35 and 36 were left for "the solver".

## Sources

Ranked by trust. Coffee Stain has never published how its fluid simulation works, so no source below is the algorithm itself.

1. **Coffee Stain, first-party:**
   - The Fluid Update notes (Update 3, v0.3.6, October 2020, posted by BirkTKirk, [devtrackers copy](https://devtrackers.gg/satisfactory/p/f78ab2dc-fluid-update-patch-notes-early-access-experimental-v0-3-6-build-134641)): Mk.2 pipes at 600 m³/min, Mk.2 pump with 50 m head lift, head-lift feedback, the valve. Nothing on how flow is shared.
   - Developer statements quoted by the wiki ([Pipelines](https://satisfactory.wiki.gg/wiki/Pipelines), "Sloshing and fluid fluctuations"): sloshing "is by design and normal"; "Fluid fluctuations are by design in order to differentiate pipelines from Conveyor Belts."
   - The game's Docs file (`tests/SatisfactoryLedger.Catalog.Tests/Fixtures/en-US.json`, read for this research). It holds `mFlowLimit` (5 and 10 m³/s, so 300 and 600 m³/min), the pumps' `mDesignPressure` (20, 50) and `mMaxPressure` (22, 55), and `mForm` (`RF_LIQUID`, `RF_GAS`). It holds **no** density, viscosity or friction for any fluid.
   - The save, as the repo reads it (below).
2. **The Satisfactory wiki** (wiki.gg, community, cites the developers):
   - [Pipelines](https://satisfactory.wiki.gg/wiki/Pipelines), "Head lift" and "Fill order": "Pipes nearer to the fluid source (such as Extractors, Refineries) will be filled first - therefore buildings connected to such pipes will be prioritized. Pipes will obey the laws of gravity - pipes at a lower height will fill up before pipes at a taller height." "A perfectly horizontal Pipeline requires around 1.3m of head lift to be filled." Its priority design: higher-priority consumers straight off the source, lower-priority ones "in series at the end of the line with a section of 10 meter high pipes in-between".
   - [Pipeline Junction](https://satisfactory.wiki.gg/wiki/Pipeline_Junction): "a junction with multiple outgoing pipes will attempt to split the outgoing fluid equally between the outputs", "assuming the junction is built on a flat surface, as pipes on lower elevation always fill preferrentially." A junction has no flow limit. No patch has changed how a junction shares.
3. **The community Pipeline Manual** (McGalleon, v1.4, 2022, Update 5 + 6; [PDF](https://static.wikia.nocookie.net/satisfactory_gamepedia_en/images/3/39/Pipeline_Manual.pdf)), as read for #103: its quotes below come from `pipe-manual-rules.md`, which read all 18 pages. The PDF couldn't be extracted again here.
4. **Pipe Tuner** (a mod by SirDigby, "credit to McGalleon for the idea and testing"; [ficsit.app](https://ficsit.app/mod/PipeTuner)). A mod exposes the game's own tunables, so its setting names are evidence of what the simulation has inside: *Density* ("pipe pressure gained from height and fluid velocity"), *Friction* ("reduces the total pressure slightly"), *Gravity*, *Viscosity* ("reduces the rate of change for flowrate"), *Overfill Percentage* ("the amount that pipes are allowed to overfill. Used to generate pressure") and *Pressure Loss Percent* (damping "pressure from pipeline pumps"). Second-hand, but it's the closest to the code anyone outside Coffee Stain has published.
5. **The repo** at `origin/main`: ADR-0023, ADR-0026, ADR-0034; BR-A5, BR-A6, BR-A10 and BR-A22 in `docs/domain/business-rules.md`; `World.Domain/Flow/` (`WorldFlow.cs`, `Solver.cs`, `README.md`), `World.Domain/Pipes/` (`HeadLift`, `PipePiece`, `PumpLift`, `FluidOutput`), `World.Simulation/` (`RunningStart`, `LinearProgramme`, `SortRules`), and `World.SaveFile/SaveFileReader.cs`.

Seen but not used: Reddit threads ("Slosh 101", "Visualization of fluids from game's perspective") couldn't be fetched; forum guides that only restate the wiki.

## 1. How the game decides flow order

**Not per network, and not by a rule at the junction.** Every source agrees on the shape, though none gives the code:

- **Per piece, over time.** Each pipe, junction, pump and machine port holds its own fluid (`mFluidBox` in the save, per piece; repo: `SaveFileReader.cs`, around line 241). Pressure comes from how full a piece is and from height (Pipe Tuner's *Density*, *Gravity*, *Overfill*); fluid moves from higher to lower pressure, and *Viscosity* slows how fast a flow changes. That's a time-stepped simulation of neighbouring boxes, not a solved network. The `FGPipeNetwork` the save keeps (`mPipeNetworkID`, `mFluidDescriptor`) is a grouping: which pieces share one fluid. ADR-0023's "the game treats each connected network as one unit" holds for the fluid type, not for the flow.
- **A junction is just a piece with several neighbours.** On the flat it splits evenly, because the pressures are equal ("Pipes try to have equal pressure everywhere", manual p. 6; the 800 / 3 = 266.66 example). BR-A6's even share is right **there**.
- **By height:** a lower neighbour has the larger pressure difference, so it fills first: "pipes on lower elevation always fill preferrentially" (wiki, Junction), "Pipes will always flow down first", "A, then B, then C… because of gravity" (manual pp. 3–4).
- **By distance:** "Pipes nearer to the fluid source… will be filled first" (wiki). This follows from friction and from filling taking time; it's graded, not a cut-off.
- **By fill:** a piece flows at full rate only when full ("At 50% full it can only flow half as fast", manual p. 3); a full side-line or dead end pushes fluid back (sloshing, by design).
- **Pumps** set a pressure on their outlet side (head lift) and don't pass fluid back. **Valves** cap a pipe's flow and are one-way, and a junction where only some branches have one sends "most of the fluid… to the Pipe without a Valve" (manual p. 10).

So "fill order" is the way the transient plays out. In steady state, with enough fluid, every branch is full and every input gets what it asks: order doesn't matter. **Order only shows when a network is short**, and then the game's answer is: the lower and nearer branches keep theirs, the higher and farther ones go short. The even hub (BR-A6) instead spreads the shortfall over every input.

## 2. Can a steady-state model predict it?

**Which branch fills first: no.** It's a question about time (filling, sloshing), and a save is one moment. The developers say the fluctuation is deliberate.

**Which branch is served in the end, when the network is short: in part.** Two effects decide it:
- **Height** can be modelled. Give each of the hub's inputs (machine inputs it feeds) a **height rank** and serve them in tiers: the lowest tier first, evenly within a tier, and what's left to the next tier up. The rank needs no pipe direction, so it keeps ADR-0023: an input's rank is the lowest "highest point" any path from a feeder to it has to cross (a minimax path over `PipeLinks` and the pieces' tops, the same walk `HeadLift.Reaches` already does). Small differences can't count as strict tiers, since the game's preference is graded: a threshold is needed, an owner's choice. The sources give 8 m (the manual's heap) and 10 m (the wiki's priority design).
- **Distance** can't, beyond a guess: friction and fill time grade it, and nothing gives the numbers (the Docs file has no friction or viscosity).

**The priority circuits** are where the height effect is designed on purpose, with a clear gap, so they're the cases a height-tier model would get right:
- **Overflow junction** (manual p. 17): a pump and a heap about 8 m tall; flow goes over "once the bottom exit backs up". As tiers: the bottom exit is tier 1, the branch over the heap tier 2.
- **VOP** "prioritizes the lowest output… basically just an expanded Overflow Junction" (p. 16): several output tiers.
- **VIP** "prioritizes the lowest input" (p. 16): the same on the feeding side, which BR-A6 also takes evenly from.

**Whether such a circuit works** needs no solver at all. It works when (a) the overflow branch's crossing is clearly higher than the main exit, by the threshold, and (b) the reach gives enough head lift to get over it (else "pipes well beyond the generated head lift will never fill up", wiki). Both are checks on heights, `PipeLinks` and BR-A22's reach, **beside** the hub: design risks of the kind #102 wants (an overflow branch that never overflows, or one that isn't lower than its main exit, so it doesn't prioritise).

## 3. What the save gives for this

| Needed | In the save, read today | Notes |
|---|---|---|
| Which pieces touch | yes: `PipeLinks`, undirected (`ConnectionBuilder`) | enough for the minimax rank |
| Heights | yes: positions and pipe curve points (`mSplineData`) | a pump's height is its actor's `Position.Z`, not certainly its centre (manual p. 8) |
| Pumps and which way they push | yes: `PumpsInto` (`Connection1`) | pump power state: no (#103, rule 6) |
| Reach (head lift) | estimated: BR-A22, `HeadLift.Reaches` | buffers give none yet; `mMaxPressure` not imported |
| Fill per piece at save time | yes: `mFluidBox`, m³ | evidence: in a short network, full low branches and empty high ones confirm the order. Without a pipe's volume (not read) "full" is a guess |
| Flow, pressure, per-piece flow | **no** (ADR-0034) | the game works them out as it runs |
| Valve direction and limit | **no** (`mUserFlowLimit` not read) | needed for the manual's valve misrouting (rule 23) |
| Friction, viscosity, density | **no**, not in the Docs file either | so distance can't be modelled |

## 4. The cost to ADR-0023 and the flow simulation

**The circuit checks (section 2, last part):** nothing. They run beside the hub, as the 9 rules of #103 do.

**A height-tiered hub in the flow:**
- **ADR-0023 keeps its hub.** It gains a rule of sharing, not a direction per pipe: an amendment, or a new ADR that supersedes its "In the flow" bullet.
- **BR-A6 changes:** the hub shares by height tier, evenly within one. **BR-A22** gains a second use (the rank comes from the same walk). **BR-A10's** "what the loop makes comes back first" already sets a precedence at junctions on the feeding side; a height rank on the feeding side (VIP) has to be ordered against it, an owner's call.
- **The solver** (`World.Domain/Flow/Solver.cs`, the sweep; the LP only gives it its start, ADR-0026 "Changed"): the feeding side already has tiers, `Prioritised` over `PriorityOf`, used by priority mergers and the byproduct rule; a hub's inputs would get a priority from their rank. The sharing side has only one level of overflow (a smart splitter's, `SortRules`); a hub needs several tiers on its outputs, which is new code in the backward and forward passes. `FlowSplitter` (or a new `FlowPipeNetwork` node) has to carry the ranks, and so does `FlowNetworkDocument` in `World.Contracts`: a wire change between World and the analysis service.
- **`WorldFlow`** would compute the ranks: it needs the pieces' heights and links, which today feed only the head-lift estimate on the map (`World/Map/PipeHeadLifts.cs`), not the flow.
- **Numbers move:** a new analysis version, the test worlds' stored analyses written anew (`REGENERATE_ANALYSIS_FIXTURES=1`), and in the owner's world only the networks that are short change, from an even shortfall to one landing on the high branches. The size of that is unknown: no count of short networks exists yet.
- **Risk:** a threshold that's wrong turns graded behaviour into strict tiers, and would move shortfalls onto inputs that the game serves partly. The probe from #102 should first measure it.

## 5. Recommendation

1. **Put the priority circuits in the first slice as checks, not as a model change**: an overflow junction, VIP or VOP recognised from heights and `PipeLinks`, flagged as a design risk when its high branch is within the threshold of the low one (no priority) or above the reach (never overflows). Cites manual pp. 16–17. **Two-way door:** a check is added or dropped without touching any analysis.
2. **Add two counts to the probe**, no model change: networks the flow shows as **short** (supply below what their inputs ask), and among them those whose inputs sit at **heights more than the threshold apart**. Where both hold, the even hub is wrong about who goes short. Compare a sample against the save's fill (`mFluidBox`) and in the game. **Two-way door.**
3. **Keep the even hub until those counts say otherwise.** A height-tiered hub is feasible and keeps ADR-0023's hub, but it changes BR-A6, the solver's sharing and the wire document, and moves stored numbers: an ADR decision, closer to a **one-way door** (it can be reverted in code, but analyses, fixtures and the owner's trust in the numbers move with it). If the probe shows many short networks with height gaps, take it to `/grill-with-docs` with the threshold as its first question.
4. **Don't model "which fills first" or distance.** They're behaviour over time, deliberate in the game, and nothing in the save or the Docs file gives the numbers.

**Open for the owner:** the height threshold (8 m, 10 m or another); whether a VIP's height rank on the feeding side comes before or after BR-A10's byproduct-first.

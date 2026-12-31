# Possible enhancements

Ideas the owner wants kept, but not planned yet. Each says what it is, why it's worth doing, and what it would take. When one is picked up, it gets business rules, an ADR where needed, and a step log.

Ideas for practising AI engineering on this project (an MCP server, evals, RAG, fine-tuning with Transformers and PEFT, MLflow) are kept apart, in [AI enhancements](ai-enhancements.md).

## Flow analysis

### Whether vehicles load at a station, and how fast
*Raised 2026-11-10, step 30.*

**What:** read the train timetables, truck routes and drone pairings from the save, to know whether a vehicle loads at a station and roughly how much it takes away per minute.

**Why:** BR-A7 now judges a full station by what the save shows arriving: a running machine feeding it with room in its output. That says *that* something empties it, not *how fast*. Once casings arrive, the station takes all of them, so the casing assemblers use every ingot, and the sheet assemblers sharing those smelters are found short of ingots. In the game the casing line partly backs up and the sheets get their ingots.

**What it would take:** the save's railroad subsystem (timetables, stops, rules per stop), the truck and drone route data, the cargo per trip and the round trip time. A lot of tables for a rate that's still an estimate.

### A full container beside a sink
*Raised 2026-11-11, step 38; kept as is for now.*

**What:** a full container at the end of a line takes nothing while another end of that line (a sink, a container with room, a machine) can take what's made. Only when no other end can does "the save overrules full" (BR-A7) let it take the arriving rate.

**Why:** in the Ballistic Warp Drives factory a smart splitter sends *any* to a container holding 2,400 (full) and *overflow* to an AWESOME Sink. In the game everything goes to the sink. The model shares the arriving 0.965/min evenly over the two ends, so the factory page shows 0.4825 into storage and 0.4825 sunk. The manufacturers run at 100% either way, so their findings are right; only where the output goes is off.

**What it would take:** in the solver, the full-but-arriving inventory takes only what the line's other ends leave, like a depot uploader (BR-A8). A new analysis version, so every snapshot is analysed again.

### An exact steady state, as a linear programme
*Raised 2026-11-05, step 13. **Tried in step 29, and not taken** ([ADR-0026](../adr/0026-steady-state-as-a-sequence-of-linear-programmes.md)):
the pure linear programme did worse than the sweep. It failed numerically ("ABNORMAL") on part of the owner's current
world, and it can't choose the game's share rule, share = min(limit, level), by itself. What stayed is a running start:
one LP per part primes the sweep, which settled every part of that world. Not to be proposed again as a replacement.
What follows is the original idea.*

**What:** compute the steady state as one system of equations and inequalities, solved with a linear-programming solver, instead of sweeping until nothing changes (`SteadyState`). Flows per connection and item are the variables. Capacities, recipes (input and output in fixed ratios at a utilisation between 0 and 1), conservation at every node, and what providers offer are the constraints.

**Why:**
- It's exact, deterministic, and always ends. A degenerate part, where ore supply and downstream room bind at almost the same point, no longer drifts for thousands of sweeps (BR-A10: such parts are now reported as approximate).
- The same technique answers planning questions later: what's the most a factory can make, which belt to upgrade first, how to clock a line.
- The owner works with linear programming in energy demand and consumption forecasting.

**What it would take:**
- **The hard part:** the game's *even* splitting of splitters and mergers (BR-A4, A5) isn't a plain flow constraint. An optimum isn't unique, and an LP picks any corner. It needs extra constraints or a second objective, for example lexicographic max-min fairness, solved in rounds.
- **A solver library for .NET:** for example Google OR-Tools (`Google.OrTools`, with GLOP for LP), or HiGHS through its .NET bindings. That's a new dependency, so it needs an ADR.
- **Size:** a world like the owner's big one has about 45,000 connections and a few items each, so tens of thousands of variables. That's fine for an LP solver.
- **Testing:** the current sweep solver and its tests stay as the reference. Both can run on the same networks and are compared within the tolerance.

### Loops the iterative solver can't push to the top (steps 23 and 25)

The owner's nitric acid and non-fissile uranium blenders each need what the other makes; so do the Ficsonium encoders and colliders. Step 25 starts loops as if running (BR-A10), so they no longer stay at zero. But in a balanced loop with nothing outside it to limit it, **every speed is a steady state**: in the big world the four Ficsonium encoder–collider pairs settle at 4% to 55%, while in the game they run at 100%. Sweeps have no reason to prefer the top. A linear programme maximising flow finds the largest steady state directly. That's now the main reason for it.

### What a truck station burns
*Raised 2026-11-05, step 14. Drones done in step 24 (BR-A16, ADR-0022).*

**What:** compute the fuel a truck station's trucks burn per minute, as step 24 does for drones, instead of taking it from what's left (BR-A8).

**What it would take:**
- **The rate:** the Docs file gives a truck's fuel use only in MW on autopilot (`mAutopilotFuelConsumption`), so it depends on how long its recorded route takes, and how much of it is driven.
- **The route:** recorded per truck in the save. Not verified: the owner's big world has no truck stations; Development.sav has two.

### Drones that wait at a port
*Raised 2026-11-07, step 24.*

A drone's latest trip (BR-A16) is one sample: a drone that waited docked for hours shows a tiny rate, one that just made a fast trip after waiting a long time shows the full one. The game shows the same number, so it's honest, but a few trips averaged would be steadier. The game keeps one (`mTripInformationSampleCount = 1`), so the save can't give more.

### What a generator really burns

Generators are assumed to run at full power (ADR-0021). For coal, fuel and nuclear that is how the game works. Only **biomass burners** throttle down to what their grid asks for, so only their fuel burn is overstated. The save has what each power user asks for, so a grid's demand could give its burners their real load. *(Corrected 2026-12-31, #568: this said that all generators throttle.)*

### A valve's flow limit as a capacity
*Raised 2026-12-08, ruled out of the design risks in [Pipe design risks: the second slice](https://github.com/tmaartent/SatisfactoryLedger/issues/217).*

**What:** a valve whose flow limit is set in the game (`mUserFlowLimit`) passes no more than that, so the machines behind it get at most the limit, whatever the network has.

**Why:** a pipe network is one hub that shares evenly over its inputs, and the pipes inside it don't limit (BR-A6). A valve turned down on purpose, to hold a branch back, is ignored, so the model may feed that branch's machines more than they get and the others less. It changes findings, not design risks: rule 23 already reads the limit as a check. No valve in the owner's world has a limit set (step 151), so nothing changes there today.

**What it would take:** the snapshot already keeps the limit (a valve's `FlowLimit`, per second as the save stores it; the design risks turn it into a rate per minute for rule 23). In the solver, the hub splits at a limited valve into the part before it and the part after, joined by a link with the limit as its capacity, as a machine's own pipe limits its link now. Valves are one-way (p. 10), so the link has a direction. A new analysis version, so every snapshot is analysed again.

## Pipes

### Fluid behaviour and pipe design checks, from the Pipeline Manual
*Raised 2026-11-24, step 94; on the maybe pile.*

**What:** use the community [Pipeline Manual](https://static.wikia.nocookie.net/satisfactory_gamepedia_en/images/3/39/Pipeline_Manual.pdf) (v1.4, 2022, Update 5/6, by McGalleon) to find pipe issues in a save. Step 94 already follows it where it overlaps: 10 m from machines and freight platforms, pumps 20/50 m that don't stack and don't pass fluid back, no head lift for gas, head lift that doesn't decline along pipes (BR-A22).

**Fluid behaviour** the estimate could add:
- **The tolerance** (p. 5): head lift may go 10% over design (11 / 22 / 55 m; the pumps' `mMaxPressure`, and the pipe test world for a fluid output, decided on #129 and now in BR-A22) before "the Flow Rate will be reduced to 0". Two levels: *at the limit* above `mDesignPressure`, *no flow* above `mMaxPressure`. In the owner's world: 3 water pipes at the limit, 1 oil pipe with no flow.
- **Unpowered pumps** set the head lift on their exit side to 0 m (p. 7).
- **Fluid buffers** (p. 9): ~~head lift by fill, up to 8 m (small) or 12 m (industrial)~~ dropped on #129: a buffer feeds over a rise once its pipe is full, which the save can't show; filling one takes a reach up to its top; it outputs at full rate only above 1.5 m of fill (75 / 300 m³).
- **Valves** (p. 10) are one-way and don't block head lift; their `mUserFlowLimit` could be their capacity in the model ([A valve's flow limit as a capacity](#a-valves-flow-limit-as-a-capacity)).
- **The save as evidence** ("Full pipes are happy pipes", p. 3): a pipe the model says carries fluid but that's empty in the save points at a problem.

**Design checks** (pp. 7–17), from the geometry the snapshot holds:
- *easy:* a pump that adds nothing over the reach coming in ("leave vertical distance between them"); buffers in series (they slosh); a pump on a gas line; a pipe at full Mk.2 capacity (600 m³/min loses flow at the first junction);
- *medium:* a feed pipeline below the machine inputs it feeds; a byproduct fed back into its own supply line, which clogs the producer;
- *hard, a model change rather than a check:* the lowest input goes first (pipes fill from the bottom), where BR-A6 now shares evenly.

**Why:** pipe problems are hard to find in the game, and the snapshot now has what a checker needs: pipe pieces and how they touch, heights, ports, pump direction, fill, and the model's flow.

**What it would take:**
- A **probe** first, no UI: count and list each check's hits on the owner's world; the owner checks a sample in the game; checks with false positives are fixed or dropped.
- Then the checks that hold up as findings: a *Pipe design* tab on the map, each naming its rule and the manual's page, a `PipeCheck` per rule in the domain.
- Checking in the save first: a pump's power state, each pipe's volume (to tell how full it is), a valve's direction.
- Not possible: the behaviour over time (filling, sloshing, the backflow at a full junction). The model is a steady state, and a save is one moment.
- The manual is a community guide from before 1.0: its numbers match the current Docs file, but every rule taken from it is the owner's call.

## Optimal arrangement

### Factories on their footprints in rows, with straight roads
*Raised 2026-11-25, step 107.*

**What:** factories on their footprints (BR-O1), but in horizontal **rows**: each row as deep as its deepest factory, with straight east-west roads between the rows; within a row, factories anywhere along x with a road's width between them.

**Why:** on footprints the roads stagger round factories of different sizes (step 107). Rows give straight roads one way, closer to how a city of flat factories of mixed sizes gets built, and easier to drive and lay rails along.

**What it would take:** a new placing model in CP-SAT: per factory, which row it's in (a boolean per row, optional intervals), and per row its y and depth as variables, the depth at least that of every factory in it. A factory deeper than a row is awkward: it either sets the row's depth or spans rows. The grid, belt floor and gaps stay as on footprints.

## World map

### Buildings drawn as their outline, box by box
*Raised 2026-11-08.*

**What:** draw each building on the map as the outlines of its solid clearance boxes, instead of one rectangle around all of them (ADR-0020).

**Why:** most buildings have one box, so nothing changes for them. But 34 have more, and for those the rectangle covers ground the building doesn't. The hadron collider has 24 boxes: its rectangle is 37 × 27 m, while its real outline is a long arch on a narrower base ([drawn here](https://claude.ai/artifact/AajzFr26K2VvseHqGTfZ5u), private to the owner). A building standing in the empty corner then looks as if it overlaps the collider.

**What it would take:**
- **Catalog:** keep each solid box's outline seen from above, not just the rectangle around them. Most boxes are turned (`RelativeTransform`), so an outline is the hull of a box's 8 corners projected onto the ground, as the drawing does. The parser (`ClearanceDataParser`) already reads the rotations and translations.
- **Contract:** the footprint becomes a list of outlines, each a list of points in the building's own coordinates (centimetres).
- **Map:** a building is drawn as several polygons, each turned the way the building faces (`footprintCorners` per outline). The tooltip stays on the building as a whole.
- **Snapshot:** a new snapshot version for the outlines; older snapshots keep their one rectangle.

### Floors on the map: a height filter, and drawing by height
*Raised 2026-11-08.*

**What:** a height range on the world map, and machines drawn in order of height, so that from above you see one floor at a time.

**Why:** the map draws every building at its x and y only. On stacked blueprints the floors cover each other, and whichever is drawn last hides the rest: a starved top floor can make a whole factory look starved.

**What it would take:** every building in a snapshot already has its height (`PositionDocument.Z`), and belt curves have theirs. A slider on the map page that hides what's outside the range, and sorting the drawing by height. No backend change.

## Factory definitions

### A factory in 3D
*Raised 2026-11-08.*

**Step 26 built the first half:** draw a rectangle on the map and see that area in 3D, with each machine's recipe, stock and findings (ADR-0024). **Step 27** made a factory its machines, with several outputs and inputs (ADR-0025). **Step 37** selects a factory's machines in that view. Still to do (part 2b): a live preview of the traced factory before saving, and the factory page with its outputs and inputs.

**What:** on a factory's page, its members in 3D: machines as their real clearance boxes, belts and pipes along their curves, each machine coloured by the analysis, with a height cut-off and a tooltip per machine. Turn, zoom and move with the mouse.

**Why:** stacked blueprints are hard to read from above. In 3D you see which floor is starved, and the owner found it "incredibly useful" in the [prototype](https://claude.ai/artifact/X76chLgH6ZznvLWbhXNYbC) (private to the owner): 210 machines on floors from 44 to 185 m, drawn smoothly in a browser. Front and side views were less useful there, so they aren't part of it; they'd come for free from the same scene if wanted.

**What it would take:**
- **A factory definition first:** the viewer shows the factory's traced members, not the whole world.
- **3D shapes in the Catalog:** today it keeps one flat rectangle per building (ADR-0020). The importer already reads the full clearance boxes, rotations included; keep them per building class, as the solid boxes' corners. Pairs with [buildings drawn as their outline](#buildings-drawn-as-their-outline-box-by-box).
- **Heights in the API:** a factory's buildings with their full position and yaw, and belt curves with their heights. The snapshot already holds all of it.
- **Splitters and mergers** have no clearance boxes in the Docs file: small cubes, as in the prototype, until their sizes are known. *Lifts are drawn at full height since snapshot version 11 (step 28).*
- **three.js in the web app** (npm `three`, with its `OrbitControls`), so an ADR. One coordinate rule to keep: the game is left-handed with z up, three.js right-handed with y up. Swapping y and z fixes both and keeps north at the top when looking down. Each building is turned by its yaw in game coordinates first, then converted.
- The prototype's code is in [`docs/prototypes/factory-3d/`](../prototypes/factory-3d/README.md): boxes from 8 corners each, Hermite curves sampled into tubes, a perspective camera with orbit controls.

## In the game

### Findings and design risks shown in the game, from the autosave
*Raised 2026-12-04.*

**What:** a Satisfactory mod that shows the Ledger's findings and design risks in the game while the owner plays. The game autosaves, the Ledger notices the new save and imports it, and the mod fetches the result and shows it: markers on the map, the building a finding is about highlighted, a list in a widget.

**Why:** today the owner has to leave the game, import a save and look things up on the web map before walking back to the spot. In the game, a design risk (a junction that lets a secondary output back up, a pipe over the max head lift) is shown on the junction or pipe itself.

**What it would take:**
- **The Ledger watches the save folder:** a `FileSystemWatcher` in a `BackgroundService` imports each new autosave on its own. This is worth doing first even without a mod: the web app on a second screen or a tablet then keeps up with the game, most of the value for a fraction of the work.
- **One endpoint for the mod:** the latest snapshot's findings and design risks, each with its buildable's id and position. Localhost only.
- **Pointing at the right thing is mostly free:** positions are already in the game's world coordinates (the Ledger keeps metres, the game centimetres), and a buildable's id is its actor name in the save (`Persistent_Level:PersistentLevel.Build_…`), the same name the actor has in the running game, so the mod can find and highlight it.
- **The mod:** built on the Satisfactory Mod Loader (SML) in C++ and Unreal Blueprints, with the modding project's own Unreal Engine build, Visual Studio and Alpakit to package it. A C++ mod can read files and make HTTP requests through Unreal's own modules; Ficsit Remote Monitoring (a web server in the game) and Ficsit Networks (an internet card for in-game computers) show both work. To research before starting: what SML offers for custom map markers and for highlighting an actor, and whether the mod should poll the endpoint or read a JSON file the Ledger writes.
- **The cost:** a second toolchain and language (C++ and Unreal, outside this project's .NET learning goal), and a mod that waits for a new SML after each game update. "Realtime" means the autosave interval (5 minutes by default, can be set lower) plus the import's few seconds: enough for design risks, which don't change by the second.

## Testing

### Mutation tests with Stryker, for .NET and Angular
*Raised 2026-11-26.*

**What:** run mutation tests over both halves of the code: [Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/) over the C# modules, and [StrykerJS](https://stryker-mutator.io/docs/stryker-js/introduction/) over the Angular app in `web/`. Stryker changes the production code in small ways (a `<` becomes `<=`, a condition is negated, a statement removed) and runs the tests against each change; a change no test notices is a surviving mutant.

**Why:** coverage says which lines the tests run, not whether they'd notice a mistake on them. The domain is full of edge rules (share = min(limit, level), full versus arriving, utilisation bounds) where an off-by-one or a flipped comparison is exactly the bug that matters. A mutation score per module shows which rules are tested by assertion and which only by execution.

**What it would take:**
- **.NET:** `dotnet-stryker` as a local tool (`dotnet new tool-manifest`, then `dotnet tool install dotnet-stryker`), run per test project against the project it tests. Start with the `*.Domain` projects, where tests are fast and in-process; the solver and the Testcontainers tests are slow per mutant and may need to be left out or run with a narrower `--mutate` filter.
- **Angular:** `@stryker-mutator/core` with the runner that matches `web/`'s test setup (the Vitest runner if the tests run on Vitest), configured in a `stryker.config.*` in `web/`.
- **Which versions:** check the installed Stryker.NET and StrykerJS releases support the solution's .NET version, the `.slnx` format, and the web app's Angular and test-runner versions before configuring them.
- **How it's used:** a script or CI job that's run on demand rather than on every build, since a full run takes much longer than the test suite. A threshold (`break`) only once the first scores are known and the owner picks one.


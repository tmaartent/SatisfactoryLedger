# ADR-0027: The optimal arrangement, solved with CP-SAT in the analysis service

- **Status:** Accepted
- **Date:** 2026-11-12
- **Builds on:** [ADR-0018](0018-analysis-as-a-separate-service-over-rabbitmq.md) (the analysis service and its messaging), [ADR-0026](0026-steady-state-as-a-sequence-of-linear-programmes.md) (OR-Tools in `World.Simulation`).

## Context
The owner wants a proposal for where the world's factories would best stand, so that the belt work between them and their inputs (other factories, stations, resource nodes) is least (BR-O1). It's a facility layout problem: rectangles that mustn't overlap, placed to minimise weighted grid distances. On the owner's world: 72 factories, 500 fixed places, 436 links. Making the problem takes World about 20 seconds; a good layout takes a solver a minute or more.

## Decision
- **Solver:** OR-Tools' constraint solver **CP-SAT** (already a dependency, ADR-0026), in `World.Simulation/ArrangementSolver`. `NoOverlap2D` keeps factory rectangles (widened by the gaps) off each other and off blocking places; absolute values give the grid distances; the objective is belts × distance plus the weighted spread of the arranged factories (the width and depth of the rectangle around them, kept by four bounding variables), then, to break ties, how far factories move. A time limit per run; the result says whether it's optimal or the best found.
- **Domain:** the problem and its cost in `World.Domain/Arrangement` (no libraries), in grid cells.
- **Where it runs:** in the **analysis service**, as the flow analysis does (ADR-0018). The owner chose this over running it in the API.
  1. `POST /snapshots/{id}/arrangements` stores a pending run and publishes `ArrangementRequested` through the transactional outbox, to the queue `world.arrangements-to-compute`.
  2. The service fetches the problem from `GET /internal/world/arrangements/{id}/problem`; World makes it from the snapshot, its world's factories and the snapshot's analysis, and keeps it with the grid it was made on.
  3. The service solves it and sends the proposal back (`PUT …/proposal`, or `…/failure`).
- **Storage:** every run is kept (the owner chose) until the player deletes it (added 2026-11-18; a proposal that comes back for a deleted run gets a 404, which the service already takes as gone), in `world.arrangements`: settings, status, the problem and the proposal as jsonb. A run goes with its snapshot.
- **The service's limits, raised for this job:** Wolverine cancels a handler after 60 seconds by default (`DefaultExecutionTimeout`), and the service defaults give every HTTP client a standard resilience handler with a 10-second attempt timeout. An arrangement takes its solver's time plus half a minute to fetch the problem, so the service's handler timeout is 15 minutes, and its World client's handler is replaced (`RemoveAllResilienceHandlers`, marked for evaluation, EXTEXP0001) with one of 2-minute attempts and 5 minutes in all.

## Alternatives considered
- **In the API, in the background or while waiting:** less code, but OR-Tools and minutes of CPU in the API process; the owner chose the service.
- **Simulated annealing or a force-directed layout by hand:** no library, but no proof of quality, and overlap handling is ours to get right. CP-SAT does both.
- **Shrinking the problem under 10 seconds** instead of raising the client's limits: fragile as the world grows.

## Consequences
- Two messages, two queues, one service. Arrangements and analyses don't wait on each other: each queue is handled one message at a time.
- A run whose message is lost stays pending; there's no requeue at startup as there is for analyses (ADR-0017). *Replaced by the amendment of 2026-12-16 (issue #89).*
- The proposal depends on the snapshot's analysis for its weights: a run can only be requested once that's ready.

## Amendment 2026-11-23: opened from the map with ctrl and drag
The findings page, the arrangement's only way in, is gone (step 81). Now a drag with **ctrl** held on the world map opens the arrangement with that area to arrange already drawn (decided by the owner, step 83), as a shift-drag opens the area in 3D. The area comes in the address (`?x0=…&y0=…&x1=…&y1=…`, centimetres); given one, the page shows no earlier run, so none of their areas lies over it, and a run can be made at once. Its settings are the page's defaults; picking an earlier run brings its settings, as before. Since step 103 (asked 2026-11-25) the world map also has an **Arrangements** tab, listing the world's runs, newest first, each opening on the arrangement page (`?run=…`).

## Amendment 2026-11-23: keys to draw, settings in the sidebar
Decided by the owner (step 85), as on the world map:
- **Shift and drag draws the area** to arrange, **ctrl and drag inside it keeps a part out** (⌘ on a Mac). The *Draw the area* and *Keep out* buttons are gone; above the map a line says which key does what, and how many parts are kept out.
- **The settings stay on the page,** above the runs, with *Arrange* and *Reset* above the map (a Settings tab was tried and undone the same day).
- **A factory is picked by clicking it on the map** (decided by the owner, step 87), before a run and with one: one at a time. Clicking a factory picks it alone, letting go of the one picked before, even when it was lit up as that one's supplier; clicking it again lets go. The run's 3D belt floor picks alike. *A Factories tab, listing them with how far each moves, was there the same day before; it went.*
- **Before a run, each building is the ground it covers**, in its factory's colour, as on the world map, instead of a dot; a station, miner, extractor or sink too. One function draws a building on both maps (`buildingShape`).
- **Before a run, picking a factory shows what supplies it** (decided by the owner, step 86), each factory a whole: the factory and every factory that feeds it light up, all their machines, in the picked factory's colour (a factory's own is one of eight, often shared, so suppliers lit in their own couldn't be told apart), the rest grey; the existing belts and pipes between them are drawn as built, with the splitters on them and the miners, extractors, freight platforms and drone ports where they start, in the picked factory's colour; the rest fades. Suppliers only: not what it feeds, nor a factory fed from the same splitter. What supplies it is `FactoryDefinition.SuppliesIn`, upstream only, returned by the factory preview as `supplies`: the sources and the pieces between them and it, its own lines from miners included (it owns those when nothing else uses them), not its belts between its own machines. Each line between says what it carries: the icons of its items in a pill at its middle. *Tried first the same day: every belt drawn, a picked factory's lit up (too realistic, and the related factories didn't light up); the belt work per link as a run counts it (hard to read); and a walk both ways, which lit up factories fed from the same splitters and the one it feeds. All undone.*
- **No switches:** where the factories stand now is never drawn over a run, and the belts and pipes on the floor below always are.
- **No snapshot picker above the sidebar:** the arrangement is about the snapshot it was opened from.
- **The map is held to the map picture**, as the world map is (ADR-0020).

## Amendment 2026-11-23: the existing belts outside the area in 3D as built
In the run's 3D belt floor, an existing belt outside the area (BR-O2's *way*) was a flat line on the ground. Now it's drawn at its heights as built (asked by the owner, step 88): a way's points keep their height from the save's curves and positions (`WorldPoint.Z`, `WayPointDocument.Z`), and in 3D each point is drawn at its height relative to where the way comes into the area, which stays on the belt floor where the routed belt joins it (`wayHeight`). The miner's drum sits at the height the way starts at. A run made before keeps no heights: its ways stay flat until it's run again.

## Amendment 2026-11-24: a run says the levels it uses, not its tallest stack
A run's summary said "stacks up to 5" while its 3D view showed 8 levels. Both were right, but measured different things: the tallest stack is the most belts on one square, while a belt keeps its level along a straight run (BR-O2) and so may run high over a square with few belts. The floor's height is what the ceiling limits and what's built, so the summary now says the **levels used**, up to the highest belt (`BeltFloor.LevelsUsed`), with their height: "8 levels (16 m)". It's worked out from the stored belts, so runs made before say it too. The tallest stack is no longer kept (`BeltRouting`, `ArrangementProposalDocument`); stored runs that have it are read without it.

## Amendment 2026-11-25: factories on their footprints
Decided by the owner (step 107): one plot per factory (2026-11-18) suits factories built up on several floors, not those laid out flat. A run may now place **each factory on its footprint** instead (`ArrangementSettings.Footprints`, a column on `world.arrangements`, migration `ArrangementFootprints`; older runs are on plots). The solver doesn't change: it already packs rectangles of any size, each widened by the gaps on its far sides. Only the grid does: a cell is **one foundation** (`ArrangementGrid` with a pitch of 8 m and no road), a factory is the foundations its machines cover (`PlotsTouching`, as for what stays), the belt floor is one square a cell with no road squares, and **the roads become the problem's gaps** (`ArrangementSettings.Gaps`, in foundations). Two widened rectangles that don't overlap keep a road between them, so every factory has a road beside it, but the roads stagger. Each variable's domain is about ten times wider than on 6 + 4 foundation plots, so a run more often ends with the best found in time rather than a proven optimum.

*Not chosen for now, kept as a possible enhancement:* rows of varying depth, with straight roads one way between them.

## Amendment 2026-11-25: the belt floor in 3D in the page, for touch screens too
Decided by the owner (step 109): the run's belt floor in 3D was a pop-up over the page, its levels in a panel on its right, and what something is showed only on hover. On a phone the panel left the scene a strip, and a tap showed nothing. Now, as the area's 3D view:
- **A *Map / 3D* switch** above the map, while the run shown has belts; the 3D view takes the map's place, the map waiting below. Switching to 3D opens the *Levels* tab with a mouse, and closes the tabs on a touch screen, so the view can be seen (`showBeside3d`, asked 2026-11-25). The pop-up is gone.
- **A *Levels* tab** in the sidebar while the 3D view shows: the machines switch, *Unpick factories*, and the levels, as the pop-up's panel had them. On a phone it's the sheet, as every tab.
- **A tap shows the label** of what it's on, at the finger, as a tap on the map does; a tap on a factory also picks it; a tap on nothing closes the label. With a mouse, pointing shows it, as before.
- **A hint for either input**, as the area's: "Drag to look, pinch to zoom, two-finger drag to move" on a touch screen.
- **Every line's end outside the arranged factories has a mark** (asked 2026-11-25, after step 108's lines from machines ended in nothing in 3D), on the map and in 3D: a miner's or extractor's drum, as before; a station or drone port the map's dark dot, now in 3D too and saying what it is; a machine of a factory outside the area a dot in **that factory's colour**, named "Caterium Ingots · factory outside the area"; machines no factory owns a **grey dot**, named **"Undefined factory"** (`nodeMark`). Whose a machine is comes from the factories the page traces already (`machineOwners`); the API is unchanged.
- **On a screen higher than wide** the camera stands as much further back as the screen is narrower (`floorDistance`), as the area's 3D view does (`framingDistance`). The scene's background is the site's surface colour, as the area's. The floor is half see-through and hides nothing behind it, so seen from below it doesn't hide the scene (asked 2026-11-25).

## Amendment 2026-12-16: a run ends within its time, and a restart doesn't strand it
Decided by the owner (issue #89, `/grill-with-docs`). A run of the whole world (72 factories) stayed pending for 40 minutes on a 60-second setting, and still after a restart: the limit bounded each of the 3 placement tries alone, the belt routing after each had none, a handler timeout or a failed problem fetch never reported a failure, and nothing re-queued a pending run.
- **The solver time is what the whole run may take:** the search and the belt routing, the placement tries sharing it rather than each getting all of it. Making the problem and storing the result come on top, under a fixed cap, so a run is decided within its solver time plus that cap.
- **Every way a run ends without an arrangement fails it with the reason**, the handler's timeout and a failed problem fetch included, so *pending* means only that it's being computed. When time runs out with an arrangement found, the run is ready with the best found in time, as before.
- **A run a restart interrupts is computed again, once**: at startup World asks again for every pending run, as for snapshot analyses (ADR-0017), and a restarted analysis service gets the run's message again. Every fetch of the problem counts as computing the run, whichever side restarted, so a run that would be computed a third time fails as *interrupted twice* instead, and a run that brings a service down can't do so after every restart. World acts only on a pending run: a result or failure that comes back for a run that has ended is dropped, and a fetch of its problem is answered as gone.

## Amendment 2027-01-02: only from an analysis that still holds
Decided by the owner (card 3 of the architecture review of 2026-12-31). A run could use a ready analysis of an older version, but only until the new one was ready or an answer that needs it had asked for it.
- **A run is only made from an analysis of the current version.** A request that finds it missing or outdated asks for it, once, and is refused with *409* until it's ready. The player asks again.
- **When the analysis failed,** the request is refused with the reason it failed, not with "try again".
- **A pending run whose analysis is outdated after a restart fails** with "the snapshot's analysis isn't ready". It doesn't wait for the new one; only when that happens to be ready first does the run go on, with the new one.

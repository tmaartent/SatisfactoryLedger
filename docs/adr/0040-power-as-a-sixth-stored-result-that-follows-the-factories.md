# ADR-0040: Power as a sixth stored result, which follows the factories

- **Status:** Accepted
- **Date:** 2026-12-31
- **Amends:** [ADR-0016](0016-world-snapshots-as-one-document.md): a second part of a snapshot is stored beside its document. [ADR-0037](0037-pipe-and-rail-results-worked-out-in-the-analysis-service-and-stored.md): a sixth kind, the first that also depends on something the player edits.

## Context
The app is going to show power grids, what they use and make, their risks and a restart plan (BR-W17 to BR-W20, BR-A33, BR-A34, wayfinder map #561). A save holds the wires, the switches, the batteries and what each power user asks for. The owner's big world has 10,623 wires and 11,012 power connections; only power uses them.

The five stored results follow from the snapshot alone, which never changes. Power doesn't: a factory's use, *no switch between a plant and the factories* and the restart plan's last step depend on the factories, which the player edits at any time.

A pump or drone port counts as without power today only when it has no wire. One on a grid without power passes.

## Decision
- **Stored beside the document:** the power part of a snapshot gets a column of its own in `world.snapshots`, as foundations have (ADR-0039). The Catalog's power figures are copied into it at import, as ADR-0016 does for recipes.
- **Grids are worked out from the wires and the joins without a wire,** not taken from the save's circuits. The wires are needed anyway, and the saved circuits check the outcome in a test: in all 30 saves read, the two were the same.
- **A sixth stored kind, `power`,** worked out in the analysis service. One result holds the grids with their figures and, from the second spec on, the risks and the restart plans.
- **It follows the factories:**
  - World puts into the job's document which factory each machine and pump belongs to. The service still knows no factories.
  - The result keeps the factories' ids, and World fills in the names when it answers, so renaming a factory makes nothing outdated.
  - The result records which factories, with which machines, it was worked out from. When those have changed it is outdated, also when they changed while the job ran.
  - An outdated result is worked out again when an answer that needs it is asked for, not at the edit, and not at startup.
  - Until then the answer holds the previous figures and says that they are from before the last change of the factories. The other kinds have no such state.
- **Three answers:**
  - **Power:** the grids with their figures, plants, batteries and switches, and each factory's use per grid. For the Power tab and a factory's page.
  - **Wiring:** every wire, pole, switch, generator and battery with its place and its grid. For the map, worked out on request, since it doesn't depend on the factories.
  - **Power risks and restart plans,** in the second spec, from the same stored result as power.
- **One owner per concept:**
  - `World.SaveFile` reads the wiring, and hides the joins without a wire, the wires an outlet lists that aren't its own, and what a missing property means.
  - The Catalog knows a building's **power figures** (what it uses, how that grows with its clock speed, its lowest and highest, what a battery or an augmenter holds or makes) through one query, which hides the Docs file's groups. A recipe whose use varies carries its own range. What a generator makes stays in its generator entry.
  - `World.Domain/Power` holds the rules whole, behind three questions. The **grids:** which one something is on, whether it has power, and what a set of buildings uses. The **plants and their supply**. The **risks and restart plans**, one calculation, since *can't restart itself* is a plan that gets stuck.
  - The walk upstream of a plant's supply (BR-W20) and of a factory's supplies (BR-W14) is one function with two stopping rules.
  - One module in the web app draws the tab and the map's power layer.
- **Pumps and drone ports:** World works out whether each has power when it hands the pipe and the drone job their documents, with the same grids. Those jobs don't wait for the power job, and their rules only ask whether a part has power (BR-A24, BR-A31).
- **Geysers** become a third kind of node in the map tool's table and the Catalog (ADR-0015), for geothermal's average (BR-W18). Not checked yet: whether the game's map gives a geyser's purity the way it does a node's. Without it the saved power keeps counting.

## Alternatives considered
- **All on request:** always matches the factories and never waits, but every opening of the tab works it all out again, the restart plans included. The time wasn't measured.
- **The part without factories stored, the rest on request:** nothing goes outdated, but one calculation is split over two places.
- **Worked out again at every edit of a factory:** perhaps ready sooner, but five edits in a row are five jobs, and older snapshots need the other way too.
- **"Being worked out" without figures after an edit,** as the other kinds do: simpler, but the tab goes blank at each edit while the grids' totals haven't changed.
- **Two kinds, grids and risks:** the grids show sooner, but they are worked out twice, with two statuses to follow.
- **In the snapshot document:** every other answer would load wires it doesn't use.
- **The save's own circuits:** less code, but their ids can change from save to save, and wires are still needed to see what goes round a switch.

## Consequences
- The stored results need a second reason to be outdated, beside the version, and a way to answer with an outdated result. Only `power` uses them.
- The Power tab waits for the slowest part of the job. The map's wires don't.
- The second spec raises the kind's version, so every snapshot is worked out again once for it.
- The wiring answer and the job both work out the grids, so they have to number them the same way: one function of the snapshot's wiring.
- The pipe and drone kinds get a new version when their risks start to follow the grids.
- A snapshot from before this holds no wiring. The Power tab says to import the save again, a factory's page leaves its line out, and the pump and port risks keep looking only for a wire.
- The player runs the map tool and imports its table once more, for the geysers.

# 2026-12-16 · Rail page tests on the Rail Test World (#324)

A test-only step. The rail page tests in `web/e2e/rails.spec.ts` and `web/e2e/rail-design.spec.ts` built their answers by hand on Development and the Pipe Test World; they now run on the Rail Test World's recorded answers, so their screenshots show the networks the owner built in the game by sign. The decisions are on #324 (`/grill-with-docs`, the owner 2026-12-16).

## What changed

- **The save** (`RailTestWorld.sav`, session "Train Test World", saved 12:34): the owner named each train after the sign closest to it, with a number where trains share a sign, and added **T8**, a train with a single stop. One of the three G3 trains was gone from the game's saves by 12:20 without the owner removing it; two do for G3 (the owner). The .NET tests on the save pass unchanged.
- **Recorded anew** (`web/e2e/fixtures/api.json`) in the worktree's own database, as on 2026-12-15: the catalog (`en-US.json`, 1.1), the node table and the three saves, the Rail Test World first. Development's and the pipe test world's answers are the same but for ids and dates; the Rail Test World's rails and rail design risks changed (names, T8, 352 tracks).
- **The rail layer test** counts the tracks, path-block hatching and tracks off the largest rail network from the recorded rails; zoomed in on A14's line, every pair of signals facing east and west at one point stands with the west-facing one above, on the right of its track.
- **The markers test** finds each station's platforms on screen: Train Station 38's row (turned round, plain, turned round) and 39's (three freight), each in a line on one side of its station; the fluid and the empty platform by their colours; buffer stops and switches by count; the tooltip of a turned-round platform.
- **The Trains tab test** picks trains by name: T8 (one stop, no route), T7 (two equal routes), A13 Wrong (no way there, no path), A9 Wrong (station unreachable with signals), T5 Wrong 1 (through line), T6 Wrong 1 (invalid locomotive placement), A14 Wrong 1 (wait cycles on the map), T2 Wrong 1 (two-headed, 80 m, passing lanes: 28 m sticks out) and T1 Wrong 1 (after a path signal: 22 m sticks out).
- **The Rail design test** lists the real counts per kind (13 dead ends, 14 dead-end stations, 27 more on unused networks) and reaches the game's signal errors through the unused toggle, where they all stand.
- **Still a route**, as no fresh import gives them: pending and failed rails, a snapshot from before rails were read, a signal on no track whose place isn't known (read before 2026-12-10), and, the one exception the owner agreed, the recorded rail design risks with the unused ones left out, for the toggle that isn't offered when nothing is hidden.

## Technical choices to overrule

- **A train's route brings the map to the rails:** `toTheRailsAlongTheRouteOf` chooses a train in the Trains tab and lets go of it, since the world has no machines to focus on and opens with its rails in a corner (#329).
- **Counts from the recording** where a number is the world's size (tracks, hatching, other networks, signals), and written out where it is a finding the owner can check in the game (13 dead ends, 28 m sticking out).
- **The rail layer's two-way pair check** pairs signal icons on screen: one facing east and one west, within 2 px across and 40 px apart.
- **`panAway`** drags from the map's middle to its left edge until the route is out of view: zoomed in on a standing train, one drag of half the map left part of T1 Wrong 1's route in view on the phones.
- **`clearOfTheLegendAndTheFocus`** leaves out paths Leaflet clipped away (0 px wide, measured at x 0), and drags clear of the legend only when the row still fits on the map afterwards: T2 Wrong 1's route is wider than the room right of the legend.
- **The full e2e run** failed three iPhone 3D tests once on a WebGL context; twelve runs of the first alone passed, and the next full run passed: the machine, not a flake.

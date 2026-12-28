# Review findings on the deepening cards (spec #516)

**Kind:** fix

The findings of the code review of spec #516's PR: three fixes, each in a commit of its own, and one refactor.

## What was built

**The fixes:**

- **The click that ends a drag for an area opens nothing.** A shift- or ctrl-drag on the map that ended on a factory's machine opened that factory, even when the drag was too small to be an area. It reproduced with a real mouse. The browser sends `pointerup`, `mouseup` and then `click`, and the map thought the choosing over at the first. `AreaDrag.choosing()` in `web/src/app/world/map/area-selection.ts` now stays true up to and including that click. A click right after the drag works as always.
- **A design tab no longer reads as "none" while kinds weren't checked.** With no risk listed it says, for example, *Nothing was found in the kinds that were checked. 13 kinds weren't checked.*; when none was, *None of the kinds was checked.* It holds for the three design tabs, on the map and in 3D.
- **A pipe risk's popup on the map says how a secondary output comes in as its card does:** *Clean Pipeline Mk.2: comes last*, behind the piece's name, no longer on a line of its own at the end. Both take it from `pipeDesign()`.

**The refactor:**

- A length is rounded to a centimetre in one place, `RoundedLength.Of` in `World.Results`; four files each had the number of decimals.
- `TrainRoute` carries `waitCycleTracks`, so `RailLayer` draws a route without looking its train up again.
- ADR-0024 names `conveyorLook`, no longer `tubeColour`, which is gone.

## Tests

- `web/e2e/factory.spec.ts`: a real drag with shift, and one with ctrl, that end on a factory's machine leave the map open; the next click opens the factory; a drag large enough opens the area. It failed before the fix.
- `area-selection.spec.ts`: still choosing at the click that ends the drag, no longer at the next.
- `design-risks-tab.spec.ts`: the line above the kinds with all, some and none of them checked. `pipe-risks-tab.spec.ts` now checks its *none* line with every kind checked, and `pipe-design-3d.spec.ts` expects the new line.
- `pipe-risks-on-the-map.spec.ts`: the popup and the card word the placement alike.

## Points worth noticing

- **`setTimeout` without a delay runs after the events of the press.** The browser handles `pointerup`, `mouseup` and `click` in one go and only then runs timers, so a timer set at `pointerup` marks the end of that press. In Java terms: `SwingUtilities.invokeLater`, which runs once the event being handled is done.
- **`internal const` as a public method's default value** (`RoundedPoint.Of`): the compiler copies a default's value into the caller, so a caller in another project needs no access to the constant. Java has no default parameters.

## Design

- `AreaDrag` owns when a drag is over, so the click that belongs to it is its to know; `ignoreClicksOn` keeps its interface.
- What the tab says when it lists nothing is part of the listing (`DesignListing.nothingListed`), no longer a condition in the template.

## Shortcuts

- **`rail-layer.ts` and `vehicle-path-layer.ts` share the structure of a risk's pieces:** its lines, its bounds and the ring at its place. The deep version is one module for a lit risk on the map. Not now: carried to the next review.

## Technical choices to overrule

- **The words of the new line,** and that a kind counts as not checked when it has a reason and lists nothing, as its own row says it.
- **Risks on unused networks don't change the line:** while they are hidden, the toggle above it says how many there are.
- **The tile on a factory's page still says *0 design risks*** when kinds weren't checked; the finding was about the tab.
- **`SavedRailLayout` keeps a constant of its own:** it rounds the save's centimetres to hundredths, which is another rounding.

## On a slow phone

`slow-phone.sh` on the owner's *Learning* world, at 10 Mbit/s: `/map` 808 kB sent (4.3 s), `/design-risks` 16 kB, `/drones` 5 kB, `/vehicles` 1 kB. The first visit after the update waits longer, once per snapshot: the raised result versions have the pipes, vehicles and drones worked out again, and they were in after 16 s.

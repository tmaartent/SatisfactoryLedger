# The area in the scene

Card 2 of the [2026-12-18 architecture review](../../architecture/reviews/2026-12-18.md). The area page drew the area's buildings and belts itself, and decided what a press hits. Both now live in a module of their own, *the area in the scene*, beside Rails in the scene and pipe risks in the scene. The owner decided three things before the work started:

- The selection goes into the module.
- The height cut-off keeps cutting rails only through the roof plane, so nothing visible changes.
- The work lands as one PR with a commit per piece.

## What was built, and how

Three refactor commits:

1. **One middle of the scene.** `middleOf(area)` (`area-model.ts`) replaces five copies in the page, one in pipe risks in the scene and Rails in the scene's own copy.
2. **The area in the scene draws its buildings and belts** (new, `web/src/app/world/area/area-in-the-scene.ts`). `areaInTheScene(view)` took over everything the page did to draw:
   - drawing the buildings in their findings' colours, and the belts and pipes as tubes;
   - fading what isn't connected to the viewed factory, and outlining a factory's machines;
   - painting the glowing, chosen and owned buildings;
   - the clip planes and the height cut-off (`cutOff`, `heights`);
   - the factory preview's belts and handover markers;
   - framing the area once, and placing the machines on screen for box selection.
3. **The press and the selection.**
   - `press(press)` makes the decision the page made. A tap on a lit rail risk asks for its card. Otherwise the rails' hit and the area's hit are compared, and the nearer one wins. A building or belt hit becomes the selection and lets go of a picked rail piece.
   - The module holds `selected` and `selectedConveyor`, draws the selected belt, and keeps a building from glowing while a factory is being defined.
   - `select(conveyorId)` selects the belt a *See in 3D* link names and frames it once the area is framed.
   - `press` returns whether anything was picked. On that, the page shows the Info tab (unless a risk tab is open) and chooses a pressed machine for the factory draft.

The page went from 975 lines to 588. It keeps loading, the Info panel's answers, box selection, the seen part (card 5), the attachment arrows and the legend. Files: `web/src/app/world/area/{area-in-the-scene.ts,area-in-the-scene.spec.ts,area-model.ts,area-model.spec.ts,area-page.ts,area-page.html,pipe-risks-in-the-scene.ts,rails-in-the-scene.ts}`.

## Tests

- **New, at the module's interface:** `area-in-the-scene.spec.ts`, 15 tests, with a plain `THREE.Scene` as the stage, presses cast from above with a `Raycaster`, and a fake of the four rail members the module asks for. They cover:
  - colours, fading, the cut-off with its roof plane, the paint and the factory preview;
  - the machines on screen, and framing once;
  - which piece a press selects: a building, a belt, a nearer rail, nothing, a tap on a lit rail risk, and nothing hit above the cut-off;
  - no glow while defining;
  - selecting and framing the belt a link names.
- `area-model.spec.ts` gains a test for `middleOf`.
- **Unchanged:** e2e (420 passed, no screenshot changed), `rails-in-the-scene.spec.ts`, `pipe-risks-in-the-scene.spec.ts`.
- **A flake, seen once:** an e2e run after the second commit failed `e2e/factory.spec.ts:30` (*opens the factory on a second tap*, phone-android) on the map page, which this branch doesn't touch. It passed 12 times out of 12 on its own, and the final full run passed. It isn't carded; it's named here in case it shows again.

## Points worth noticing

- No .NET in this step. The Angular point is in the primer (*Two modules that need each other, built in field order*). The area in the scene asks the rails what a press hits, and Rails in the scene takes the area's clip planes. Fields are built top to bottom, so the area takes `rails: () => this.rails`, a function it calls only when a press comes. Spring's counterpart is `@Lazy` on one side of a constructor-injection cycle.

## Design

- **Owner of the concept:** *the area in the scene* owns what the area puts on the 3D Stage apart from rails and pipe risks, and what a press on the view picks. It's a new module. Rails in the scene and pipe risks in the scene take its clip planes and whether it has framed the area; it asks the rails for their bounds and hits.
- **Deletion test:** delete the module and the drawing, the materials, the clip planes, the cut-off, the framing and the press decision all go back into the page, the only place that ever had them. The page's behaviour had no unit test before; the module's interface now carries 15.
- **Interface:** `clips`, `framed`, `heights`, `cutOff`, `selected`, `selectedConveyor`, `at`, `machinesOnScreen`, `press`, `select`, `attach`, `dispose`. The view it takes has twelve fields, all things only the page knows. Internally `AreaDrawing` is the three.js half, like Rails in the scene's `RailDrawing`.

## Shortcuts

- **The tubes' and buildings' geometry isn't disposed when the area is drawn again** (`AreaDrawing.draw` clears `content` without `disposeGeometry`), as before. The deep version disposes on every redraw; it's left out because a refactor changes no behaviour. Carded for the next review.
- **The rails' cut-off** stays as the owner decided: rails are cut only through the roof plane.
- **The seen part** (`seenBox`) is still read from the DOM in the page, for framing and the risk card. That is card 5.
- **Rails and pipe risks don't draw into the module**, against the card's *rails and pipe risks draw into it*. Each still attaches its own group to the 3D Stage. The area in the scene hands them its clip planes and whether it has framed the area, and asks the rails for their bounds and hits. So Rails in the scene keeps its own clip-plane filter (`rails-in-the-scene.ts`, `hitBy`) and its own faded-material cache, the second copies the card named. The deep version puts every group the area view draws under the area in the scene. That would also put the rails under the cut-off, which the owner decided against for now. Carded for the next review.
- **The tab keys** (`'pipe-design'`, `'rail-design'`, `'trains'`) are still strings in the page's `riskTabOpen` and in each module's `openTab` check.

## Technical choices to overrule

- **The factory preview's drawing moved into the module too**, though the card didn't name it. It shares the owned material and the clip planes with the paint.
- **`FocusedPartMinimumAcrossMetres` (45 m) is exported from the module** and used by the page for the rails' and pipe risks' framing, so the number lives in one place.
- **The Info panel's answers stay in the page** (`selectedFinding`, `selectedDronePort`, `selectedBottleneck`, `selectedPipeFlow`, `selectedOwner(s)`, `clickedMachine`), though the card named *the selected\* computeds*. They read the analysis and the factories, which only the page loads; the module holds what is selected, and the page words it.
- **`press` answers only whether something was picked.** The page decides on the Info tab and the draft's choice, which are page and draft concerns.
- **The selected belt and the preview are drawn again when the area changes**, even with nothing selected or previewed. Before, they were drawn again only when there was something to draw. Nothing visible changes.

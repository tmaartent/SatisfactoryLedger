# Pipe risks in the scene

Card 1 of the [2026-12-18 architecture review](../../architecture/reviews/2026-12-18.md). The 3D view of an area kept its pipe design risks as ten loose members of the area page. They now live in a module of their own, *pipe risks in the scene*, beside Rails in the scene and shaped like the map's `pipeRisksOnTheMap`. One visible change, in its own `fix:` commit before the refactor (CODING_STANDARDS, *A refactor changes no behaviour*): a focused risk is let go once the tab no longer lists it.

## What was built, and how

- **`pipeRisksInTheScene(view)`** (new, `web/src/app/world/area/pipe-risks-in-the-scene.ts`). It answers the stored design risks (`answer`), the `listing` of those standing in the area, the `names` of their pieces, the `count` for the factory's tile, and the tab's three choices: `showUnconnected`, `unticked` and `focused`. It also takes `choose(choice)` for a *See in 3D* link, `attach(stage)` and `dispose()`. Behind that interface it lights the listed risks while the Pipe design tab is open and no factory is being defined, frames a focused risk once the area is framed, and waits for the answer before choosing what a link names.
- **The area page only places it** (`area-page.ts`, `area-page.html`). The page lost `designRisks`, `showUnconnectedRisks`, `riskListing`, `riskNames`, `untickedKinds`, `pipeDesignOpen`, `partsLit`, `focusedPart`, `riskHighlights`, `framedPart`, `choosePipeRisk` and `drawRiskHighlights`. It now has 975 lines, down from 1,034. `designRiskCount` stays on the page, because the factory page reads it, but it now gates the module's `count` on the world and the factories being loaded.
- **The focused risk lets go** when the listing no longer holds it, through the same `linkedSignal` rule the map's `chosen` uses. Before, a focused risk on an unconnected network stayed lit after *show unconnected* was turned off. The rule compares by object, so the risks loaded again (another answer from the analysis service) also let go of the focus. Before, the old object stayed lit while the tab no longer marked it.
- Files: `web/src/app/world/area/{pipe-risks-in-the-scene.ts,pipe-risks-in-the-scene.spec.ts,area-page.ts,area-page.html}`.

## Tests

- **New, at the module's interface:** `pipe-risks-in-the-scene.spec.ts`, nine tests. It uses a fake `Api` and a plain `THREE.Scene` as the stage, as the map's and the rails' specs do. The tests cover the listing and count (pending and failed too), lighting by tab, defining and unticked kinds, the let-go, framing once, and choosing from a link (once, and showing the unconnected risks for an unconnected one).
- **Unchanged:** `e2e/pipe-design-3d.spec.ts` and the rest pass as they were (420 passed). No screenshot changed. The let-go shows only in the 3D highlight, which the page tests don't read, so the module's spec asserts it.

## Points worth noticing

- No .NET in this step. The Angular point is that a two-way binding takes any `WritableSignal`, not only a component's own fields: `[(focused)]="pipeRisks.focused"` binds the tab's `model()` straight to the module's `linkedSignal`. In Spring MVC terms, it's like a form backing object that is a nested property rather than the controller's own.

## Design

- **Owner of the concept:** *pipe risks in the scene* owns the 3D view's pipe design risks. It is a new module, the sibling of `pipeRisksOnTheMap`; the two share no code, as decided for the map's pair on 2026-12-16 (card 4 of that review). `DesignRiskHighlights` stays its own file as an internal seam: the module is now its only caller.
- **Deletion test:** delete the module and the listing, the let-go rule, the framing-once rule and the link's wait-then-choose step all go back into the area page. Before this step the page was their only place, and the let-go rule was missing there.
- **Interface:** about the size of the map's (seven members against eight). The view the module takes has nine fields; the page passes the things only it knows: the snapshot, the world map, the area, the buildings in it, the open tab, defining, and the framing.

## Shortcuts

- **The scene's frame** (`middle` and `at`) is built once more inside the module, as it is six times in the page. The deep version is card 2 of the review, *the area's scene contents*, which owns the frame.
- **The selected conveyor from a link** (`selectConveyor`) stays in the page with the rest of the selection. This also goes to card 2.

## Technical choices to overrule

- **The count is `pending` or `failed` inside the module**, and the page adds its own gate (world and factories loaded) for the factory page's tile.
- **A focused risk is framed again after it is hidden and shown again** (tab closed and reopened, or its kind unticked and ticked), as the page did before. Only redrawing it while it stays lit leaves the camera alone.
- **A link that names a risk not in the area does nothing**, as before.

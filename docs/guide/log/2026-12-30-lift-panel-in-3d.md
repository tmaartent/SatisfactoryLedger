# A lift panel shows one floor in 3D (#555)

**Kind:** feature

A factory with two or more floors opens in 3D with a lift panel instead of the height slider. A press on a floor shows only that floor, the roof is a stop of its own, and *All* shows everything. Every other 3D view keeps the slider.

## What was built

- **`shown/what-is-shown.ts` decides what is shown.** First the height slider went through it, in a `refactor:` commit without a change in behaviour. Then the floors. `whatIsShown` takes the buildings, the factory and the undersides of slabs, and gives the stops of the lift, the slider or none, and a `Shown`: for a building, a slab, a line and a place whether it is shown, and the ranges of height where lines are cut.
- **`shown/lift-panel.ts`** is the panel, with its own style. It only knows the stops, so the map can use it too (#557).
- **`area/cuts.ts`** turns the ranges into three.js planes: for lines, for what is drawn whole, and for what is lit up. A press asks the same object what is left, so it can't reach what is cut away.
- **The layers ask and draw.** A building is whole or absent. A slab of a floor is whole, also where it hangs below the edge that cuts the belts. Foundations without a slab are cut like a belt. The edges and grids are still one line object each, drawn in parts.
- **Pieces that were never cut:** a picked vehicle path is now cut at the floor, and a pipe risk is hidden or cut with its piece. The selected building is let go when its floor is hidden, and its arrows go with it. Train and vehicle routes and rail and path risks are never drawn in a factory's view, so they needed nothing.
- **`foundations.undersideOf(slab)`:** a floor's edge is the underside of its slab. The answer only has the height of the top.
- **The factory view no longer waits for the factories answer.** It took its machines from that answer, so before it arrived, or when it failed, the view was empty. The factory page now hands over the machines of its own answer (`machines` on `area-page.ts`).

**Tests.** `what-is-shown.spec.ts` has the rules, seen failing with the floors switched off. The specs of the layers were written together with their code; eleven changes that break the code each made one fail. The page test `factory-floors.spec.ts` takes `one-floor-of-a-factory-in-3d` on all four devices.

**Moved tests,** both from `area-in-the-scene.spec.ts` to `what-is-shown.spec.ts`: *hides what stands above the cut-off, and brings the roof down to the highest building left* is now *is what stands no higher than the slider, cut at the highest top among it*, and *brings the roof down to the cut-off itself when no building is left under it* is now *is cut at the slider itself when no building is left under it*. The drawing's half of the first stayed behind as *hides the buildings and belts that are not shown, and cuts at the height it is told*.

**Answers made by hand:** no committed world has a factory with several floors. `web/e2e/factory-with-floors.ts` stacks the recorded Iron Plates factory: its machines, belts and splitters again on each floor, a deck under each, a roof, and one lift through all of them. The test checks the four answers against `api/openapi.json` with the check of `recording.spec.ts`, which moved to `web/e2e/contract.ts`. The numbers above the view still come from the recorded analysis, so they say three machines.

## Angular and three.js points worth noticing

- **A routed component gets `undefined` for every input the URL doesn't name,** in place of the input's default (primer, *Frontend*).
- **`computed` with `equal`:** the machines come from one answer and then from another. With `equal` nothing after it runs when the ids are the same, so the area isn't drawn again. Like a `distinctUntilChanged` in a Reactor pipeline.
- **A geometry's groups** draw parts of one object, each with its own material (primer, *Frontend*).

## Design

- **Owner of the concept:** `what-is-shown.ts`, as ADR-0039 and the spec name it. It hides the height rules, the edges, and that the slider leaves lit-up pieces alone.
- **Interface beyond the spec:** `at(height)` for a mark that isn't a building, and `lit` beside `drawn`.
- **Deletion test:** without the module, buildings, slabs, risks and the selection would each have the floors' rules. Without `Cuts`, each layer would know which planes hold for what it draws.

## Shortcuts

- **`Cuts` takes the lowest and the highest edge of the ranges,** so it can't leave out a floor in the middle. The module gives several ranges already; #556 has to cut by them.
- **A picked belt on a hidden floor stays picked** in the Info tab, though it isn't drawn. The deep version asks the module whether any part of the line is shown.

## Technical choices to overrule

- **The edge of a floor is the underside of its thinnest flat foundation,** so it always lies inside the deck. Before the foundations are in, it is the top.
- **What stands on the roof and isn't the factory's goes with the roof.** The prototype gave it to the last floor, where it would float once the roof is off.
- **A slab of no floor is shown whole, by the height of its top,** within the 5 cm of BR-W15.
- **The slider still leaves the selection and lit-up pieces alone,** as before.
- **New factories answers, such as after an edit, start at All again.**
- **A height set on the slider before the floors arrive is dropped.**
- **A risk chosen from the list on a hidden floor stays hidden;** the view does move to its place.
- **Stops are 44 px high on a touch screen,** where the prototype had 38.

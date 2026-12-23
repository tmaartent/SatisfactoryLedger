# 2026-12-23 · Vehicle path design risks in 3D

Ticket #423 of spec #403. A chosen vehicle path design risk (BR-A29) has *See in 3D* on the map, and an area's 3D view has a Path design tab that lists the area's risks, lights the chosen one and shows its card.

## What was built

All in `web/src/app/world/`:

- **`area/see-in-3d.ts`**: the link names the risk by kind and place (`pathDesign=<kind>&at=<sitsAt>`), and `choiceFrom` reads it back.
- **`risks/risk-choice.ts`**: `designRiskChoice` now also makes the link (`in3d`) and chooses the risk a link names (`choose`): it waits for the report, and shows the unused networks or ticks the kind again when the risk needs that. The rail tabs use the same code.
- **`vehicles/path-design-choice.ts`**: gives the `report`, why it `failed` and the chosen risk's `details`; `listed` narrows it to an area.
- **`area/vehicles-in-the-scene.ts`**: `design`, `offersDesignTab` and a second layer, `riskLayer`, which draws the lit paths and the ring.
- **`area/area-page.*`, `map/map-page.html`**: the tab and the link.

**A refactoring first, in its own commit:** the rails' card became `risks/risk-details.ts` (`<app-risk-details>`), used by the map's Path design tab, the rail tabs and the 3D card. The meshes of something lit became `area/lit-meshes.ts`.

**Tests.** Vitest covers the link, the choosing and the scene (a real three.js scene, no renderer). `e2e/vehicle-paths-3d.spec.ts` has the journey from the map to the card on four devices. No recorded path design risk is marked as on an unused network, so the journey marks one dead end as unused in the recorded answer.

## Points worth noticing

This step has no .NET. In Angular, seen from Java:

- **`whenStable()` waits for every open `resource`**, so a fake that leaves one unanswered hangs the test. See the primer.
- **`Risk` is an interface that three kinds of risk satisfy without saying so** (structural typing). In Java each response class would need `implements Risk`, also the generated ones.

## Design

- `designRiskChoice` owns choosing a design risk: which are shown, which is picked, the link to 3D and arriving by one. `riskChoice` (rails) is built on it with the same interface.
- `vehiclesInTheScene` owns what vehicles are in an area's view. Its interface grew by the tab's data and one layer; `layersInTheScene` didn't change.
- Deletion test: without `RiskDetails` the card's text comes back in the map, two rail tabs and the 3D card.

## Shortcuts

- **`vehicleChoice` keeps its own way of choosing a vehicle's risk.** The deep version has it use the same `choose` and `in3d`; #424 needs both and can do it.
- **`RiskDrawing` and the rails' drawing of a lit risk are alike** (paths and a ring), sharing only their meshes. The deep version is one drawing that takes lines and a place; #424 adds the routes and shows its shape.
- **The Path design tab's markup is on both pages**, as Rail design's is. The deep version is one tab component with the page's own actions put into it.

## Technical choices to overrule

- **The link sits in the chosen risk at the top of the tab**, not in the list: a risk picked by its mark on the map may sit in a kind that is folded.
- **The tab is there when a vehicle path or a truck station lies in the area**, also without a risk, and says 0 per kind then. The Vehicles tab still needs a path.
- **A factory's view lights nothing**, and has no tab.
- **A risk is lit only while its tab is open**, as for the rails.
- **The risk is a layer of its own**, so letting go of it doesn't frame the chosen vehicle's route again.
- **Only the paths with a point in the area are lit**, each drawn whole, as the paths themselves are.
- **The kinds have no tick boxes in 3D**: they hide marks on the map, and 3D has only the chosen one's.
- **`pathDesign` is the link's key**, beside `railDesign` and `pipeDesign`.

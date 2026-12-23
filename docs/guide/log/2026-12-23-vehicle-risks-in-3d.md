# 2026-12-23 · Vehicle risks in 3D

Ticket #424 of spec #403. A chosen vehicle risk (BR-A30) has *See in 3D* on the map, and the Vehicles tab of an area's 3D view lights the chosen risk: the route of each vehicle it concerns, its place and its card.

## What was built

All in `web/src/app/world/`:

- **`risks/risk-choice.ts`**: `underOneRiskChoice`, the choice of a risk under a train or a vehicle: the chosen one, its picked risk, the link to 3D (`in3d`) and arriving by one (`choose`). `riskChoice` (rails) and `vehicleChoice` both use it.
- **`risks/risk-details.ts`**: the card also says what a risk is about and lists the vehicles it concerns. It replaces the map's own markup of a vehicle risk.
- **`area/see-in-3d.ts`**: the link names the risk and its vehicle (`vehicleRisk=<kind>&at=<sitsAt>&vehicle=<id>`).
- **`area/vehicles-in-the-scene.ts`**: gives the `choice`, also lists a vehicle with none of its legs in the area when a risk of it lies there, and draws the risk's routes. The vehicle risk is lit through `riskLayer`, as a path design risk is.
- **`vehicles/vehicles-tab.*`, `area/area-page.*`, `map/map-page.html`**: the link, and the chosen risk at the top of the tab in 3D.

**Tests.** Vitest covers the choice, the link, the card and the scene. `e2e/vehicle-paths-3d.spec.ts` has the journey from the map to the card, with B1's wait cycle, on four devices. Pointing at a lit risk and away again became `pointAtTheLitRisk` in `e2e/scene.ts`, which the rails' journey uses too.

## Points worth noticing

This step has no .NET. In Angular, seen from Java:

- **A `linkedSignal` resets on any change of the signals its source reads**, also when the source comes out the same, unless the source is itself a `computed`. See the primer.
- **`VehicleRiskFacts` is a `ShownRisk` without saying so** (structural typing): the card takes the vehicle's facts as they are, once the field is called `vehicles`. In Java that takes an `implements`, or a mapper.

## Design

- `underOneRiskChoice` owns choosing a risk under the one that has it. Its interface is four members; it hides waiting for the report, finding who has the risk, and letting go of it.
- `vehiclesInTheScene` owns what vehicles are in an area's view. Its interface shrank: `choice` replaces `listing`, `chosen` and `details`.
- Deletion test: without `underOneRiskChoice` the same effect and reset come back in `riskChoice` and `vehicleChoice`.

## Shortcuts

- **`RiskDrawing` and the rails' drawing of a lit risk are still alike** (lines, routes and a ring), sharing only their meshes. The deep version is one drawing that takes lines, routes and a place. The rails' one also draws a standing train, so it's left to the spec's last ticket, which sees both.
- **The Vehicles tab's "Chosen vehicle risk" section is on both pages**, as the other tabs' are. The deep version is one tab component with the page's own actions put into it.

## Technical choices to overrule

- **Vehicles that share a path lie side by side in 3D**, in lanes of 1.5 m, where the map dashes them: a dash on a ribbon seen from the side reads as a gap in the path.
- **The routes are cut by path**: only the paths drawn in the area, each whole, as the trains' routes are.
- **The 3D tab lists all risks of a listed vehicle.** One whose place lies outside the area draws its routes, without a ring, framing or card; the tab still says what it is.
- **One card for every risk**: on the map, the vehicles' colours are now the square swatches of the trains' card.
- **The place in the tab is a button titled "Show where it is"** on both pages.
- **A picked risk is let go when another snapshot is shown**, for the trains too. It stayed when the other snapshot had a train with the same id.
- **A vehicle risk is lit only while the Vehicles tab is open**; the chosen vehicle's own route stays, as before.
- **`vehicleRisk` and `vehicle` are the link's keys**, beside `trainRisk` and `train`.

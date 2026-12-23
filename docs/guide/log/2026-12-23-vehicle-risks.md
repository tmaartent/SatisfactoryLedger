# 2026-12-23 · A vehicle's risks: its stops and legs

Ticket #419 of spec #403, rule BR-A30. The Vehicles tab now says what keeps a vehicle from its work, and shows it on the map.

## What was built

- **The rule**, `World.Domain/VehiclePaths/VehicleRisks.cs`: `Find(layout)` answers the shared risk report with the first three kinds:
  - *not enough stations*: a vehicle with fewer than two stops.
  - *station unreachable*: a leg without a way, the way back to the first stop included.
  - *incompatible station*: a fluid truck at a solid truck station, or a solid vehicle at a fluid one. The game shows no error for it.
- **Stored and answered:** the stored `vehicles` result carries the report, at version 3. `/vehicles` lists each vehicle's risks and their count, and each kind once.
- **The Vehicles tab**, `web/src/app/world/vehicles/`:
  - `vehicle-risk-facts.ts`: a risk's texts and the routes of its vehicles.
  - `vehicle-choice.ts`: also the chosen risk, which is let go of with its vehicle.
  - `vehicles-tab.html`: the count per vehicle, and the risks in its details.
  - `vehicle-path-layer.ts`: a ring at the place, and the routes dashed in the vehicles' colours.
- `web/e2e/recording-diff.mjs` now knows the Truck Test World, so a new recording no longer names all its answers as gone and new.

The Truck Test World has five: E1 Wrong's single stop, two unreachable stations (E2 Wrong's, and the third leg of T3 and T4's truck), and B7's fluid truck at two solid stations.

## Points worth noticing

- **`SelectMany(…).ToLookup(…)`** turns "a risk with its vehicles" into "a vehicle with its risks": `flatMap` and then `groupingBy`. The stored result keeps the risks once, and each vehicle their indexes.
- **`GroupBy` on a tuple** needs no key class: `(From, To)` compares by its values, as a Java record would as a map key.
- **`init` properties beside a record's parameters:** `VehicleRisk.From` and `FluidStation` belong to one kind each, so they're set in braces where they apply (`new VehicleRisk(…) { From = … }`). Java would need a second constructor or a builder.
- **`stroke-dashoffset`** lets dashed lines share a path: each vehicle's dash starts one dash further, and the gap is as long as the other vehicles' dashes together. SVG's `pathLength` attribute makes the browser count a line's length in our own unit, so every path holds whole rounds of dashes: no vehicle's colour drops out on a short path, at any zoom.

## Design

- `VehicleRisks` owns the rule behind one method, and `VehiclePathLayout` answers where a path node is, for this rule and for the path design risks. Without `VehicleRisks`, the stored result and the page would each read the legs and the station forms.
- `vehicleChoice` owns the chosen risk, since it lives and dies with the chosen vehicle. `vehiclesOnTheMap` hands the whole choice to the page instead of repeating its members.
- `vehicle-risk-facts.ts` and `stop-name.ts` have no state. Without `stop-name.ts`, the details and the risks would each word a stop without a truck station.

## Shortcuts

- **The chosen risk isn't in `riskChoice`.** That module also holds links and the 3D view's requests, which no vehicle risk has yet. #423 adds them and is the moment to move over.
- **The card of the chosen risk is written in `map-page.html`**, a second one beside the path design risk's. The deep version is one card in `risks/` for any family.
- **`vehicle-path-layer.ts` now draws dashed routes too.** The deep version is the one risk layer named in the Path design tab's log, with #428.
- **In the 3D view the risks are listed, but not clickable**, until #423.

## Technical choices to overrule

- **One risk per station or per leg, with all its vehicles.** Two trucks that can't make the same leg are one *station unreachable*, shown on both.
- **The game's saved error always stays in the list**, also when a risk says the same. That way no error is ever dropped, at the price of a truck that says "Unable to reach station" twice.
- **An incompatible station is reported even when the vehicle can't reach it.**
- **A stop without a truck station is placed at its path node**, and a vehicle without stops has no place.
- **These kinds light no path of their own:** only the ring and the dashed routes. A missing way has no path to light.
- **The dashes replace the chosen vehicle's solid line**, and its stop numbers stay. Where vehicles share a path, their colours take turns.
- **The ring and the dashes show only while the Vehicles tab is open.**
- **Raising the stored version** makes the app work out every snapshot's vehicles again at the next start.
- **The recorded e2e answers are new for all four test worlds.**

# A truck station says what the flow analysis works out, where it's known

Issue #456, card 6 of the architecture review of 2026-12-24 (second half; #455 built the station once). Decided with the owner on 2026-12-24: a station says the flow analysis's line once it is worked out, on its marker as on its building, and the save's record before that.

## What was built

- **`stationFuel(station, finding, itemName)`** (`web/src/app/world/vehicles/vehicle-path-facts.ts`) words a truck station's fuel in one place: with the analysis's finding, *Vehicles burn Coal 2/min · gets 1.5* or *No vehicle refuels here: its Coal burns nothing*; without it, the save's record, *Hands out 2 Coal a minute*, *No vehicle refuels here* or *isn't known*. `truckStationLines` and `truckStationText` take the finding instead of a ready-made line.
- **The marker** on the vehicle path layer (`vehicle-path-layer.ts`) now gets the analysis's truck station findings: `vehiclesOnTheMap` takes `stationsInTheModel` (the page passes `analysis.truckStations`) and `draw` gets them by id. **The building's tooltip and the 3D Info** go through `buildableText`, which now passes the station's finding instead of a line.
- **A station's open tooltip stays open** when the layer redraws, with the new words: the analysis arriving redraws every marker, and the tooltip the owner was reading would have closed. The map page's buildings already did this (`keepingItsTooltipOpen`).
- **Tests:**
  - `vehicles/vehicle-path-facts.spec.ts` (new): no analysis, a ready one, *no vehicle refuels here* from the analysis and from the save.
  - `vehicles/vehicles-on-the-map.spec.ts`: the marker's tooltip says the analysis's line once it arrives, and an open one stays open with it.
  - **Journey** `e2e/vehicle-paths.spec.ts` (*the vehicle path layer on the world map*): the analysis now answers *pending* until the station is clicked; the marker's tooltip says *Hands out …* before, then *Vehicles burn Packaged Ionized Fuel 0/min · gets 0* once it arrives, one tooltip, the same line as the building's tooltip further on. The shot `truck-station-info` is taken after, with the station moved clear of the legend first (`aboveTheLegend`): on a desktop the legend covered the tooltip's last lines, the new one among them.

## Framework points

No .NET in this step. **Leaflet fades a tooltip out over 200 ms before it removes it**, so for that moment the page has two: the old one at opacity 0 and the new one. Playwright's strict mode fails at once on two matches instead of retrying, so the journey waits for the tooltip with the new words before it counts them. Like a Selenium `findElement` that finds the old element while a fade animation is still running.

## Design

- **`vehicle-path-facts.ts` owns what a truck station says**, and `stationFuel` is the one place its fuel is worded. It hides which source counts: the analysis once worked out, the save's record before.
- **Deletion test:** without `stationFuel`, the marker would word the save's record and the building the analysis's line, as before, and a station would say two things.

## Shortcuts

- **The vehicle details still say *which hands out …*** (`vehicle-details.ts`, `fuelHandedOut`), the save's record, after the analysis too. The ticket names the marker, the building and the 3D Info; the details are a vehicle's, not a station's. Left for #459.
- **`describeRefuelling` stays in `map-model.ts`**, shared by drone ports and truck stations; `stationFuel` calls it. Moving the truck station half next to `stationFuel` would split the two refuelling sentences that mirror each other (BR-A16, BR-A28).

## Technical choices to overrule

- **`vehiclesOnTheMap` takes the findings as a list** (`() => readonly TruckStationFinding[] | undefined`) and keys them by id itself, so the page passes what the analysis answered without joining it.
- **The open tooltip is reopened after a redraw** rather than updated in place; the redraw makes new markers anyway.
- **In the journey, the analysis answers *pending* (202) until the station is clicked** (a route, as other journeys do for pending states), then the recorded answer.

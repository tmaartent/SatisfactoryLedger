# The vehicles of a path

Ticket #442 of spec #439. A click or a tap on a vehicle path on the map opens a popup with the vehicles whose route drives over it.

## What was built

- **The question:** `VehicleChoice` (`web/src/app/world/vehicles/vehicle-choice.ts`) gained `vehiclesOver(path)`. It gives the vehicles as the list shows them, with name, type and colour: `[]` when no route drives there, `null` when that isn't known, because the answer is pending, failed or the snapshot was read without vehicle paths. It knows nothing of the map, so the 3D card can ask it too.
- **The popup:** `vehicle-path-popup.ts` is new. It shows the path's facts, then the vehicles as buttons, "No vehicle's route drives here", or "Which vehicles drive here isn't known". A path selects no vehicle and opens no tab.
- **A name** selects its vehicle the way a marker does, which opens the Vehicles tab, and closes the popup.
- **Tests:** `vehicle-choice.spec.ts` and `vehicles-on-the-map.spec.ts` grew. The two Playwright journeys over the vehicle paths go on with the popup of a path four vehicles drive, and a name pressed in one, by tap on the touch devices.

## Framework points

- **A function that reads signals is as reactive as a signal.** `vehiclesOver` is a plain function, but the `computed` that calls it runs again when the vehicles' answer arrives, so an open popup fills in by itself. Spring has nothing like it: a method call there leaves no trace of what it read.
- **`null` against `[]`** is a union type, `readonly ListedVehicle[] | null`, and the compiler makes every caller handle both. Java would take an `Optional<List<…>>` for that.
- **`computed` takes its own `equal`.** The vehicles are asked for every 2 seconds while the flow analysis runs. Comparing by content keeps an open popup from being rebuilt, and a focused name from losing its focus, when nothing changed.

## Design

- **Owning modules:** the vehicle choice answers which vehicles drive over a path; vehicles on the map owns the popup. The interface of `vehiclesOnTheMap` didn't change.
- **The popup stands on the map at the clicked place, not on the path's line.** The lines are drawn anew with every choice, and a popup bound to one would go with it.
- **Deletion test:** without `vehiclesOver`, the map and the 3D card would each search the legs and each have to tell "none" from "not known".

## Shortcuts

- None.

## Technical choices to overrule

- **The popup repeats the facts of the path's tooltip, and the tooltip closes for it.** Both open would overlap, and on a touch screen the popup is the place left to read them.
- **Clicking a name closes the popup**, which would lie over the route the map zooms to. The path stays outlined.
- **Pending, failed and not read share one sentence** in the popup; the Vehicles tab tells them apart.
- **The popup is at most 260 pixels wide and 240 high** and scrolls beyond that, so that it fits on a phone.
- **The popup is white, also in the dark theme**, as the map's other popups are.

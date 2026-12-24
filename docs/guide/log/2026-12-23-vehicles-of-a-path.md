# The vehicles of a path

Ticket #442 of spec #439. A click or a tap on a vehicle path on the map opens a popup with the vehicles whose route drives over it.

## What was built

- **The question:** `VehicleChoice` (`web/src/app/world/vehicles/vehicle-choice.ts`) gained `vehiclesOver(path)`. It gives the vehicles as the list shows them, with name, type and colour: `[]` when no route drives there, `null` when that isn't known, because the answer is pending, failed or the snapshot was read without vehicle paths. It knows nothing of the map, so the 3D card can ask it too.
- **The popup:** `vehicle-path-popup.ts` is new. It shows the path's facts, then the vehicles as buttons, "No vehicle's route drives here", or "Which vehicles drive here isn't known". A path selects no vehicle and opens no tab.
- **A name** selects its vehicle the way a marker does, which opens the Vehicles tab, and closes the popup.
- **Tests:** `vehicle-choice.spec.ts` and `vehicles-on-the-map.spec.ts` grew. The two Playwright journeys over the vehicle paths go on with the popup of a path four vehicles drive, and a name pressed in one, by tap on the touch devices.

- **A path is easier to hit by touch:** `VehiclePathLayer` draws an invisible line of 28 pixels along each path, beneath all the visible lines, and only a touch screen can hit it. WebKit clicked 4 to 13 pixels beside the finger, so on an iPhone or iPad a tap on the thin line opened nothing.
- **Nothing on the map covers the popup:** the map moves until the popup is clear of the buttons at the top and, where there's room beside it, of the legend. The area button lay over its close button on a phone, and the legend over its last vehicle on the desktop.
- **The styles** of the vehicle markers and the popup moved to `vehicles/vehicles-on-the-map.scss`, which `styles.scss` loads. `map-page.scss` had gone over the 8 kB a component's styles may take in a production build.

## Framework points

- **Angular's style budgets are checked only by `ng build`**, in the production configuration of `angular.json`. The unit tests, the linter and the type check don't see them. It's like a Maven Enforcer rule that is bound to `package` and not to `test`.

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
- **On a touch screen a tap up to 14 pixels from a path is for that path**, also when a building lies there. A tap on a visible vehicle path is for that path, and vehicles, truck stations and rails keep their own taps. Zooming in gets at a building between paths.
- **The popup looks up the legend in the page** to stay clear of it, which ties it to the `.legend` class of the map page. The alternative is to have the map page pass the legend in.
- **The journeys accept a row that is 99% in view.** On Linux the row measured 0.991: half a pixel of its 56, because a browser scrolls by whole pixels while the row starts at a fraction of one. A row cut off by a whole pixel (0.982) still fails.
- **The popup is white, also in the dark theme**, as the map's other popups are.

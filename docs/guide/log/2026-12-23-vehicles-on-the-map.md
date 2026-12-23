# Vehicles on the map at their saved place

Ticket #440 of spec #439. The map shows every self-driving vehicle where it stood when the game was saved, pointing the way it faced.

## What was built

- **Reading the save:** `VehiclePathsFromSave` reads the place and direction of each self-driving vehicle's own actor into `Vehicle.SavedPlace` (`World.Domain/VehiclePaths/SavedPlace.cs`). Vehicles driven by hand aren't in the layout, so they have none.
- **Storing it:** `VehicleDocument` gained `SavedPlace`, and `VehiclePathLayoutDocument` gained `HoldsSavedPlaces`. The snapshot document goes from version 20 to 21; the stored `vehicles` result and its version don't change.
- **Answering it:** `VehiclePathShapes` hands out the vehicles with a saved place, and the map's answer gained `vehicles` and `holdsSavedPlaces` (`World/Map/MapVehicle.cs`, `WorldMapResponse.cs`).
- **Drawing it:** `web/src/app/world/vehicles/vehicle-markers.ts` joins those places with the vehicles' answer (name, colour, error) and draws the markers. No marker is drawn while that answer is pending or failed. A marker has the vehicle's list colour, a red dot when it has a saved error, and a tooltip that ends in "Stood here when the game was saved". A vehicle docked at a truck station is drawn to the left of the station's mark. The markers show and hide with the vehicle paths.
- **An older snapshot** draws no vehicles, and its Vehicles tab says that importing the save again shows where they stood.
- **Tests:** the 28 vehicles of the Truck Test World each lie within 0.5 m of a vehicle path, and three of them face along theirs. The recorded answers were made anew: only the four `map` answers changed. The Playwright journeys in `web/e2e/vehicle-paths.spec.ts` show the markers, a docked vehicle and its station both clicked, and the hint.

## .NET points

- **A nullable flag on a stored record.** `bool? HoldsSavedPlaces = null` is `null` in JSON written before the parameter existed, as a boxed `Boolean` would be with Jackson. `?? false` then reads "unknown" as "no", where Java would write `Boolean.TRUE.equals(...)`.
- **`vehicle.Owner is ActorObject actor ? … : null`** tests the type and names the cast value in one expression, like Java's pattern matching for `instanceof`.
- **`init` properties.** `SavedPlace` is set in the object initializer and never again, so `Vehicle`'s constructor doesn't grow. In Java this would be a builder or a longer record constructor.

## Design

- **Owning module, backend:** the vehicle path layout (`VehiclePathsFromSave`, `VehiclePathShapes`). `VehiclePathShapes.Of(document)` keeps its signature and returns more; how an old document is told apart stays behind it.
- **Owning module, web:** `vehiclesOnTheMap`. Its interface grew by one signal, `lacksSavedPlaces`. The join, the docking rule, the sizes and the redraw are hidden behind it.
- **Deletion test:** without `VehicleMarkers`, its pane, sizing and marker HTML would move into `VehiclePathLayer`, which already draws paths, stations, routes and risks, so it earns its place. `SavedPlace` keeps the place and the direction together: a vehicle has both or neither.

## Shortcuts

- **The Vehicles tab takes `lacksSavedPlaces` as an input of its own**, beside `listing`. The deep version is one listing that says everything the tab shows, but the listing comes from the vehicles' answer and this fact from the map's. Left as it is because the 3D area page uses the same tab and doesn't draw vehicles at their saved place yet.

## Technical choices to overrule

- **`HoldsSavedPlaces` is stored in the layout.** Reading an old document overwrites its version, and a world without self-driving vehicles would otherwise look like an old snapshot.
- **Docked means within 3 m of a truck station's place**, not the save's docking field, which is also set on vehicles far from any station. In the Truck Test World the docked vehicles are within 1.3 m of their station.
- **A docked marker moves left by a fixed number of pixels**, also at the zoom levels where the stations aren't drawn.
- **Markers are 12 to 24 pixels**, growing with the zoom.
- **The tooltip opens above the marker**, not beside it as on the stations: beside it, it covered a docked vehicle.
- **The vehicles have a Playwright journey of their own.** The vehicle path layer's journey is close to the 60 seconds a test may take.
- **The markers are redrawn only when what they show changes**, so asking for the vehicles again while they're being worked out doesn't close an open tooltip.
- **The hint shows on the map page's Vehicles tab only**, not on the 3D area page's.

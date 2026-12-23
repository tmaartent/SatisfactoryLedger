# The vehicles in 3D

Ticket #443 of spec #439. The 3D view of an area draws the vehicles that stood there when the game was saved; pressing one selects it in the Vehicles tab.

## What was built

- **The boxes:** `VehicleBoxes` (`web/src/app/world/area/vehicle-boxes.ts`) draws each vehicle at its saved place, facing the way it faced, in its list colour. A low load area with a higher cab in front shows which way that is. A red ball on the roof marks a saved vehicle error. The selected vehicle has a yellow outline and the others fade.
- **Pressing:** `vehicles-in-the-scene.ts` adds the boxes to the pieces of the vehicles' layer. A press selects the vehicle, lets go of a pressed path and tells the page, which opens the Vehicles tab. The tab scrolls to the row, as it does for the map.
- **Text under the mouse:** a piece of a layer can now have a text. `layers-in-the-scene.ts` shows it when that piece is the nearest under the mouse, so not through a building, another layer or a part cut away by the height slider. The text itself is `savedVehicleText`, the one the map uses.
- **The area's list** also has a vehicle that stood in the area without a route there. The details say *Stood in this area* or *Stood outside this area when the game was saved*, and nothing when the snapshot holds no saved places.
- **A factory's view** draws no vehicles.
- **Tests:** `layers-in-the-scene.spec.ts` and `vehicles-in-the-scene.spec.ts` grew. The first Playwright journey of `vehicle-paths-3d.spec.ts` goes on with the vehicles. Its threshold for the pressed path's white pixels went from 100 to 50: a truck now stands on that path and covers part of it.

## Framework points

- **An outline in three.js is a second, slightly larger mesh drawn inside out** (`side: THREE.BackSide`). See the primer.
- **An optional method on an interface** (`textAt?(hit)`) is TypeScript's nearest to a Java `default` method: an implementer may leave it out, and the caller writes `pieces.textAt?.(hit) ?? null`. The interface holds no fallback; the caller does.
- **Intersection types:** `ListedVehicle & Pick<MapVehicle, 'type' | 'place' | 'yaw'>` is a vehicle of the list with three fields of the map's. Java would need a new record that repeats them.

## Design

- **The layer module** (`layersInTheScene`) owns hovering. Its interface grew by `textAt` on a layer's pieces and the signal `text`. Which piece is nearest, clipping, when a text closes and that a lit risk's card goes first are hidden behind them.
- **`vehicle-listing.ts`** owns joining the listed vehicles with their saved places (`atTheirSavedPlaces`). It was in the map's Leaflet file; the map adds the rounding and the docked mark on top.
- **The vehicle choice** grew by one question, `stoodInTheArea`, which only an area answers.
- **Deletion test:** without `VehicleBoxes`, the sizes, the turn from the game's yaw and the outline would lie in the already long `vehicles-in-the-scene.ts`.

## Shortcuts

- **The page passes the choice's signals to the tab one by one**, now `selectedOutside` too. The deep version hands the tab the whole choice, on both pages.
- **`vehicleDetails` has six parameters.** The deep version takes one object.
- **All boxes are made anew when another vehicle is selected.** With the tens of vehicles of an area that isn't noticeable; the deep version only swaps the materials.

## Technical choices to overrule

- **The sizes are estimates**, not read from the game: a truck 10 × 4.5 × 4.5 m, a tractor 6.5 × 3.5 × 3.5 m, an explorer 5.5 × 3.5 × 2.5 m, a factory cart 3 × 1.6 × 1.6 m. Each stands with its underside at the saved height.
- **A tap shows no floating text.** It opens the Vehicles tab, whose details hold the same facts.
- **Selecting a vehicle frames its route within the area**, as a choice in the list does. A vehicle without a route there is selected without moving the camera.
- **The others fade to 40%**, as on the map. At the 18% the 3D view uses for buildings outside a factory, a vehicle was hardly visible.
- **When the save holds no saved places, the area's tab doesn't ask to import again.** Only the map does.

# The findings of the review of vehicles at their saved place

The fixes for the review of the pull request (#446) of the spec about vehicles at their saved place (#439). All of it is in the web app, under `web/src/app/world/`.

## What was built

- **A second click zooms again.** A click on the chosen vehicle's marker, or on its name in a path's popup, zooms to its route again, for instance after panning away. It stays chosen (`vehicles/vehicles-on-the-map.ts`).
- **A marker moves aside only for a mark that is drawn.** A vehicle at a truck station stands beside the station's mark at the zooms where the marks are drawn, and at its saved place when zoomed out further. Both read `TruckStationsFromZoom` in `vehicles/vehicle-path-layer.ts`.
- **The longest Playwright test of the vehicle paths in 3D is now three**, split where it opened another page: on a slow CI runner it came to the limit of 60 s (`web/e2e/vehicle-paths-3d.spec.ts`).
- **A selection outside the list scrolls the list once.** Opening the Vehicles tab again later no longer scrolls to the chosen vehicle (`vehicles/vehicles-tab.ts`).
- **In an area the others fade whenever a vehicle is chosen**, also when the chosen one stood outside the area (`area/vehicle-boxes.ts`).
- **The layer toggle and the Vehicles tab are there for vehicles alone**, in a world without vehicle paths or truck stations.
- **On a touch screen a tapped vehicle's tooltip closes**, as no mouse leaves the marker to close it: it stayed open over the map, cut off at the edge. The details in the Vehicles tab say on the map too that the vehicle stood there when the game was saved (`vehicles/vehicle-markers.ts`, `vehicles/vehicle-path-facts.ts`). Found while looking through the pull request's screenshots.
- **While an area is being chosen on the map**, a click on a vehicle, on a vehicle path or on a name in a path's popup does nothing.

## .NET points worth noticing

No .NET changed. Three points of Angular and TypeScript:

- **A signal holds a state, not an event.** Setting `chosen` to the vehicle it already holds tells nobody, so the zoom didn't run again. A counter that goes up with every selection makes the repeat a change. In Reactor terms a signal is a `BehaviorSubject` with `distinctUntilChanged`, and what was needed is a plain event such as a Spring `ApplicationEvent`.
- **A request that must be carried out once is cleared by whoever carries it out.** `asksToShowTheRow` is set by the selection and set back to `false` by the tab after it scrolled. The tab may not exist yet when the request is made, so an event would be missed: this is a message on a queue that the consumer acknowledges, not a listener.
- **A union of string literals** (`'atItsMarker' | 'inTheArea' | 'outsideTheArea' | 'notTold'`) is TypeScript's enum for a case like this. A `Record<WhereItStood, …>` has to have an entry for every case, as a Java `switch` expression over an enum has.

## Design

| Module | What changed in its interface |
|---|---|
| The vehicle choice | `selectedOutside` became `asksToShowTheRow`, which the tab may set |
| The vehicles on the map | Takes `choosesAnArea`; offers the toggle, the Vehicles tab and the Path design tab each by a rule of its own (`offersToggle`, `offersTab`, `offersDesignTab`) |
| The vehicle path layer | Takes `choosesAnArea`; exports the zoom from which stations are drawn |
| The vehicle markers | None: they follow the zoom themselves |

**The deletion test:** without `choosesAnArea` the map page can't keep these clicks from acting, as the markers and the paths handle their own clicks. The page's three guards ask the same function.

Names and shapes:

- "Docked" isn't in the glossary. The code now says what the drawing means: a vehicle is `atAStation`, and its marker is `aside`.
- `atTheirSavedPlaces` spreads the listed vehicle and its saved place. It leaves out the risk count, since a changed count would redraw the markers and close an open tooltip.
- `savedVehicleText` takes a `VehicleAtItsSavedPlace` and moved next to that type in `vehicle-listing.ts`. In `vehicle-path-facts.ts` the two files would import each other.

## Shortcuts

None.

## Technical choices to overrule

- **Fading in an area when the chosen vehicle stood outside it** follows the map, where the others fade as soon as a vehicle is chosen. It leaves every box in the area faded and none outlined; the details say that the vehicle stood outside.
- **The legend's vehicle paths and the Path design tab still need paths or stations** (or, for the tab, an answer that failed or wasn't read), since both are about paths.
- **A click on a vehicle path while an area is being chosen doesn't outline it either**, besides opening no popup. Clicks on truck stations, rails and risk dots are as they were.
- **The sentence in the details on the map** is "Its marker shows where it stood when the game was saved". It's there with a mouse too, beside the tooltip.
- **The toggle keeps its name "Vehicle path layer"** in a world with vehicles only.

# Step 2026-12-22 · Choosing a vehicle on the map

**Goal:** ticket #409 of spec #402. Choosing a vehicle in the map's Vehicles tab opens its details and outlines its route on the map in its colour, numbers its stops and fades the rest, as choosing a train does; choosing it again, or *Clear*, lets go. Branch `feat/409-choose-vehicle`, from `feat/402-vehicles-on-the-map`. Web only: the vehicles' result (#408) already holds each vehicle's legs, route length, round trip and the stations where it refuels.

## What was built

- **`vehiclesOnTheMap`** (`web/src/app/world/vehicles/vehicles-on-the-map.ts`, deepened): gains `chosen` (a writable signal, the vehicle's id) and `details`, and takes the map page's `fitVisible`. Choosing a vehicle frames its route, as choosing a train does.
- **`vehicleDetails`** (`vehicles/vehicle-details.ts`, new pure part): the chosen vehicle's name, kind, error, stops in order (by station name, *a path node without a truck station* for a stop at none), each leg without a predicted way and why (*no way there*, *two ways of equal length, so not predicted*), route length, round trip, fuel, and each station where it refuels with what that station hands out a minute.
- **`routeOf`** (`vehicles/vehicle-route.ts`, new pure part): the paths the route takes and the stop numbers per station, for the layer.
- **`VehiclePathLayer`** (deepened): with a route, it draws an outline in the vehicle's colour under each path a leg takes, numbered stop markers below their stations (with a tooltip), and fades every other path (`off-route`). A leg without a predicted way has no paths, so nothing is drawn for it.
- **`VehiclesTab`**: each row is a button that chooses the vehicle or, when it is chosen, lets go; the chosen vehicle's details open under it with a *Clear* button, and scroll into view.
- **One route colours palette** (`world/route-colours.ts`, refactor commit): `trainColours` became `routeColours`, used by the trains and the vehicles (the shortcut #408 left to this ticket).
- **`truckStationName`** and **`fuelHandedOut`** in `vehicle-path-facts.ts`: the station's name and its fuel a minute were written in the Info panel's facts; the details and the stop markers now ask for them there too.
- **Tests:** Vitest in `vehicles-on-the-map.spec.ts` (*choosing a vehicle*: outline in its colour and fading, stop numbers, framing, no outline for a leg without a way, letting go, details, a leg's reason) and `vehicles-tab.spec.ts` (choosing and choosing again, the details, *Clear*). Playwright: the Vehicles tab journey in `e2e/vehicle-paths.spec.ts` goes on to choose IO (outline, stops 1 and 2, the faded paths, its details; shot `vehicle-route`), then E2's truck with no way back (its reason, one outline), then lets go by choosing again and by *Clear*.
- Moved: `rails/train-colours.spec.ts` → `world/route-colours.spec.ts` (*draws no train near the train station orange*, unchanged).

## .NET points

None: this step is all Angular, and its points (`model()` with `[(x)]`, `afterNextRender`, `untracked`) are already in the primer.

## Design

- **`vehiclesOnTheMap`** owns the chosen vehicle, as the spec's module 8 says ("the chosen vehicle"). Its interface grows by `chosen` and `details`; the layer, the route and the details stay behind it. The tab only draws the details and sets `chosen`.
- Deletion test: deleting `vehicleDetails` puts its texts into the template, which then looks things up and formats them (a *Callers only copy* finding). Deleting `routeOf` puts the same two lookups into the layer's `draw`; it's kept apart so the layer takes one value for the route.

## Shortcuts

- **The stop markers and route outline mirror the rail layer's** (`drawRouteOutline`, `drawRouteStops` in `rail-layer.ts`) rather than sharing them: the rails place a stop at a platform's middle, the vehicles at a station marker, and the panes differ. Deep version: one *route on the map* drawing both layers call with a curve list and stop places. Why now: two copies is where a shared one starts to pay; carded for the next architecture review.
- From #405–#408, still open and not this ticket's: a stop whose GUID names no path node is dropped by the reader (#412); truck station findings aren't shown on the web, and the *no drone refuels here* trace cause (#407).

## Technical choices to overrule

- **Looks:** the outline is 15 px wide (the rails' is 21 px: paths are thinner); off-route paths fade to 0.4, their casing to 0.35. A stop number is a 22 px disc in the vehicle's colour, just below its station's marker, numbers joined with `·` when the route stops there twice.
- **Choosing frames the route** at most at zoom 1, as for trains.
- **Numbers:** route length to 0.1 m, round trip to 0.1 s; what a station hands out uses the station's own figure, as its Info panel does (IO's stations show *0* a minute: their records' fuel per dock faded to nothing, #407's case).
- **Texts** when not known: route length *not known: a leg has no predicted way* (or *none: it has fewer than two stops*); round trip *not known: no truck station on its route has timed two of its docks*; refuels at *nowhere, by the records of the truck stations on its route*.
- **The route evidence uses IO**, not R1: R1's route spans more of the map than the desktop legend leaves free.
- **Choosing a vehicle and clicking a path are apart**: a path or station picked into the Info panel stays picked while a vehicle is chosen, and the other way round.

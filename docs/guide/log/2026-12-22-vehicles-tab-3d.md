# Step 2026-12-22 · The Vehicles tab in 3D

**Goal:** ticket #411 of spec #402. An area's 3D view, never a factory's, gets a Vehicles tab listing the vehicles whose route passes through the area; choosing one draws its route in its colour, cut at the area's edge, and frames it. Branch `feat/411-vehicles-tab-3d`, from `feat/402-vehicles-on-the-map`. Web only.

## What was built

- **`vehicleChoice`** (new, `web/src/app/world/vehicles/vehicle-choice.ts`, refactor commit): the `/vehicles` answer, the Vehicles tab's listing, the chosen vehicle, its route and its details, moved out of `vehiclesOnTheMap` unchanged so both views choose a vehicle one way. It takes an optional `listed` filter; `vehicleListing` filters after the colours are given out, so a vehicle keeps its map colour in 3D.
- **`vehiclesInTheScene`** (deepened, `world/area/vehicles-in-the-scene.ts`): gains `offersTab`, `listing`, `chosen` and `details`. Its view now also takes `snapshot`, `itemName`, `frame` and `areaFramed`.
  - The listing keeps the vehicles whose legs take a path the area draws (the edge rule #410 already applies to the paths).
  - The chosen vehicle's route is one unlit ribbon in its colour (`vehicle-route`, in a group of its own, so a press never hits it and still picks the path under it), along the paths of its legs that the area draws.
  - It frames the route once per chosen vehicle, after the area itself is framed, as the train risks do.
  - In a factory's view it offers no tab and draws no route.
- **`VehiclesTab`**: a `none` input for the text when nothing is listed; the area page says *No vehicle's route passes through this area.*
- **The area page** places the tab after Trains (order 0.57) inside the same `factory() === undefined` gate as Trains and Rail design.
- **Tests:** Vitest `vehicles-in-the-scene.spec.ts` (*an area's Vehicles tab*, *choosing a vehicle in an area's 3D view*, *the Vehicles tab of a factory's 3D view*: the listing and its colours, the route in its colour along the drawn paths, framing once and not before the area, details, letting go, a vehicle outside the area can't be chosen, a press goes through the route, no tab and no route in a factory's view, no tab in an area without paths) and `vehicles-tab.spec.ts` (the `none` text). Playwright: the journey in `e2e/vehicle-paths-3d.spec.ts` goes on to the Vehicles tab, checks the list against the recorded fleet and map (12 of 28 vehicles), chooses *B1 RIGHT LOOP 1*, sees its colour lit, and lets go with *Clear*; shot `vehicle-route-in-3d`.
- No test moved.

## .NET points

None: web only, and nothing new to the primer.

## Design

- **`vehiclesInTheScene`** owns the area's listing and the chosen vehicle, as the spec's module 9 says ("the area's Vehicles tab listing; the chosen vehicle"). Three.js, the route ribbon and the edge rule stay behind it; the page only places the tab.
- Deletion test on `vehicleChoice`: deleting it puts the same resource, listing and chosen-vehicle lookups back into both `vehiclesOnTheMap` and `vehiclesInTheScene` (*The second copy moves home*).

## Shortcuts

- **The route ribbon in 3D mirrors the trains' route ribbon** (`RailDrawing.highlight` in `rails-in-the-scene.ts`): same width, lift, unlit material and render order, written again in `RouteDrawing`. Deep version: one *route in the scene* drawing both call with curves and a colour. Why now: the rails' one sits inside the risk highlight; carded for the next architecture review, beside #409's twin on the map.
- **`offersTab`** is decided apart on the map and in 3D. Fine while their rules differ (see below).

## Technical choices to overrule

- **"Passes through the area"** means a leg takes a path the area draws (a path with any curve point in the area, drawn whole). A vehicle whose legs have no predicted way but stops at a station in the area isn't listed.
- **"Cut at the area's edge" is by path**, as the trains' routes are by track: a path running past the edge is drawn whole.
- **The tab shows only when a vehicle path lies in the area**: an area without paths, or a snapshot whose vehicles weren't read, gets no Vehicles tab in 3D (the map does show *not read*). Pending and failed show in the tab as on the map.
- **Colours are the map's**, by place in the whole fleet, so a vehicle has the same swatch in both views (the Trains tab in 3D numbers its colours anew).
- **Looks:** the route is a 1.5 m ribbon 1.2 m up, unlit and drawn through, as the train routes. No stop numbers in 3D.
- **The frame covers the route's paths in the area**, once per choice.
- **The route stays drawn whichever tab is open**, as on the map (the train risks in 3D light only while the Trains tab is open).
- **The e2e on phone and tablet** checks the listing and details but not the pixels: the open tab lies over the view there, as in the trains' journey.

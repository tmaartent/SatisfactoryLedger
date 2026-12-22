# Step 2026-12-22 · Vehicle paths in 3D

**Goal:** ticket #410 of spec #402. An area's 3D view draws the vehicle paths as flat ribbons, marks intersections, legacy paths and unused networks as the map does, explains them in the legend, fades and clips them in a factory's view, and shows a pressed path in the Info panel. Branch `feat/410-vehicle-paths-3d`, from `feat/402-vehicles-on-the-map`.

## What was built

- **`vehiclesInTheScene`** (new, `web/src/app/world/area/vehicles-in-the-scene.ts`), shaped like `railsInTheScene`:
  - Interface: `key` (the legend lines of the paths in the area), `picked` (the pressed path's facts), `hitBy(press)`, `letGo`, `attach(stage)`, `dispose`.
  - Hides: three.js, the merged ribbons, the edge rule (a path is drawn whole when any curve point is in the area, `curveInArea`), the dashes and hatching.
  - Every path of one look (neutral, legacy purple dashed, unused muted dashed) goes into **one merged mesh**, and the hatching of the intersections into one more: four meshes at most, however large the world. A press finds the path by the triangle it hit (`merged-pieces`), as the tracks do.
  - The looks, the network text and the Info panel's facts come from the map's own `pathLooks` and `vehiclePathFacts`, so the two views agree. The network numbers count every path of the snapshot, not only those in the area.
  - A factory's view fades them (`UnconnectedToFactoryOpacity`) and cuts them at the box (the shared clip planes).
- **`ribbon.ts`** (new, `world/area/`): `ribbon`, `dashedRibbon`, `dashesAlong` and `curvePoints`, moved out of `rails-in-the-scene.ts` so the tracks and the paths share one strip builder.
- **The area in the scene** (`area-in-the-scene.ts`) asks the rails and the vehicle paths what a press hits and picks the nearest of them and the building; the others let go. A picked path selects no building, so `AreaPage` never adds it to a factory being defined; while defining, `hitBy` answers nothing and the press goes through to the machines, as with the rails.
- **The area page**: the legend lists the path keys of the area (`.vehicle-path-key`), and the Info panel shows a pressed path in `VehiclePathInfo` (new, `world/vehicles/vehicle-path-info.ts`), with *Clear*.
- **Tests:** Vitest `vehicles-in-the-scene.spec.ts` (a real THREE scene, no renderer): the edge rule, the colours, the dashes (a press in a gap goes through), the hatching, four meshes for 2,000 paths, the key, fading and clipping, pressing. `area-in-the-scene.spec.ts`: the nearest of path, rail and building wins. Playwright `e2e/vehicle-paths-3d.spec.ts` on the Truck Test World around B2's crossings; screenshots `vehicle-paths-in-3d`, `vehicle-path-in-3d-info`. The canvas pixel counter `lit` moved from `rails-3d.spec.ts` to `e2e/scene.ts`.

## Smooth on the owner's world

The owner's saves are all from before 1.2 and hold no vehicle paths (as #405 found), so the measure is a stand-in: **5,000 paths** of 15 curve points (26 times the Truck Test World's 189) take **0.8 s** to build in jsdom, as **4 meshes** of 0.9 M triangles. The Truck Test World takes a few tens of milliseconds. Four draw calls are cheap for the GPU; the hatching makes most of the triangles. No card.

## Design

- The module that owns the concept is `vehiclesInTheScene`, new, as the spec names it (*Web, in 3D*). The ticket grows only its drawing and press; #411 adds the Vehicles tab listing and the chosen vehicle.
- `AreaView` gains `vehicles`, a sibling of `rails`. Deletion test on `ribbon.ts`: deleting it puts the same strip code back into two modules, so it earns its place.

## Shortcuts

- **The Info panel markup of a path is in two places**: `VehiclePathInfo` (3D) and `map-page.html` (the map). Deep version: the map uses `VehiclePathInfo` too. Why now: #407 is changing the map page's Info panel at the same time, so the map is left for #412.
- **`AreaView` names each pressable layer** (`rails`, `vehicles`). Deep version: a list of pressable layers, each with `hitBy`/`letGo`. Why now: two layers; a third would earn it.

## Technical choices to overrule

- **No direction marks in 3D**: the map's chevrons aren't drawn; the 3D key says *Vehicle path* instead of *…with the way it runs*.
- **Sizes**: ribbons 3.5 m wide (tracks 3 m), lifted 0.08 m above their curve; dashes 4 m on, 3 m off; intersections hatched in near-black stripes 0.6 m on, 0.9 m off, over the path's own colour.
- **While a factory is defined, a press passes through a path** to the machines, as with the rails, so it neither picks the path nor adds it.
- **The e2e legacy path is made in the test**: the save has none, so the test marks the longest plain path in the area legacy on the recorded `/map` answer.

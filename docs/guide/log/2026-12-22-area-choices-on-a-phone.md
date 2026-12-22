# The choices for a selected area, clear of an open tab

The owner on Android (PR #413): dragging a rectangle on the map didn't open the 3D view.

## What was built

- **The choices sit under the map's buttons on a phone** (`.area-choices` in `styles.scss`), on the map and the arrange page. The drag worked, but *3D*, *Arrange* and *Cancel* were at the bottom of the map, where an open tab covers them. The bug was there before spec #402.
- **A page test** (`e2e/layout.spec.ts`) opens a tab, selects an area and opens it in 3D.
- **A path tells which vehicles can drive it and its average length** (the owner), in the tooltip and in 3D, instead of a verdict and a "virtual length" per vehicle type (`vehicle-path-facts.ts`). The game measures a path per vehicle type; in the Truck Test World those lengths are up to 15 m apart.
- **`e2e/factory.spec.ts` waits until the map stops moving.** Its check passed between two zooms, so now and then the second tap came during a zoom and missed the building.

## .NET for a Java/Spring reader

None: only the web app changed.

## Design

`vehiclePathFacts` now answers the lines to show, and the tooltip and the 3D panel both render them. That settles the shortcut "the verdicts are worded twice" of `2026-12-22-vehicles-owner-review.md`. No other module changed. The 3D page still places its own choices beside the box.

## Shortcuts

- **116 px from the top is the height of the map's two rows of buttons**, written out. The deep version is one column that lays out the map's buttons and the choices; it's worth it when a third row comes.

## Technical choices to overrule

- **The choices can cover the top of the drawn rectangle.** At the bottom they covered a rectangle too, when it was drawn there.
- **The average is over the vehicles that can drive the path**, or over all of them when none can.
- **Why a vehicle can't drive a path** ("too steep") no longer shows. The API still answers it.

# The choices for a selected area, clear of an open tab

The owner on Android (PR #413): dragging a rectangle on the map didn't open the 3D view.

## What was built

- **The choices sit under the map's buttons on a phone** (`.area-choices` in `styles.scss`), on the map and the arrange page. The drag worked, but *3D*, *Arrange* and *Cancel* were at the bottom of the map, where an open tab covers them. The bug was there before spec #402.
- **A page test** (`e2e/layout.spec.ts`) opens a tab, selects an area and opens it in 3D.
- **"Virtual length" is gone from the pages** (the owner): a path's tooltip says "Truck: can drive it, 40.00 m", and the 3D table's column is *Length*. The glossary keeps the term for the rule it stands for.
- **`e2e/factory.spec.ts` waits until the map stops moving.** Its check passed between two zooms, so now and then the second tap came during a zoom and missed the building.

## .NET for a Java/Spring reader

None: only the web app changed.

## Design

No module changed. The 3D page still places its own choices beside the box.

## Shortcuts

- **116 px from the top is the height of the map's two rows of buttons**, written out. The deep version is one column that lays out the map's buttons and the choices; it's worth it when a third row comes.

## Technical choices to overrule

- **The choices can cover the top of the drawn rectangle.** At the bottom they covered a rectangle too, when it was drawn there.

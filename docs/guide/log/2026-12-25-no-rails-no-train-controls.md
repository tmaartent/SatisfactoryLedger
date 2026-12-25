# A world without rails shows no train controls

The *Learning* save has no track, train station or train, and still showed the rail toggle, the *Rails* legend and the *Trains* and *Rail design* tabs. The owner decided to show them only in a world with at least one track or train station.

## What was built

- **The cause:** the page asked the rails answer's `holdsRails`, which says that the import read the rails, not that there are any. It is true for every snapshot imported since rails were read (`RailResults.cs`).
- **`railAnalysis`** (`web/src/app/world/rails/rail-analysis.ts`) now takes the map's rail shapes too, and answers three questions: `holdsRails` (at least one track or train station), `railsNotRead` (the snapshot is older than the reading of rails) and `offersTabs` (one of the two).
- **The map** (`rails-on-the-map.ts`, `map-page.html`): the toggle and the *Rails* legend show with `holdsRails`, the two tabs with `offersTabs`.
- **The 3D view of an area** (`rails-in-the-scene.ts`, `area-page.html`): the two tabs show with `offersTabs`.
- **An older snapshot keeps its tabs** and *This snapshot doesn't hold the rails*: there the rails are unknown, and the tabs say to import the save again.
- **The loading bar lies over the map** (`map-page.html`, `map-page.scss`) instead of above it. It pushed the map down 4 px while the map was loading. The two tabs now arrive when the bar goes, which makes the map measure itself again, so a risk in focus moved 2 px.

## .NET points worth noticing

No .NET in this step. The API's `HoldsRails` stays as it is; the web module turns it into two signals with one meaning each. A `boolean | undefined` with three meanings is what a `Boolean` that may be `null` is in Java.

## Design

- **`rail-analysis.ts` owns whether a world has rails,** for the map and the 3D view. Its interface grew by one argument and three signals; no new module.
- **Deletion test:** without the three signals, both pages would each compare the shapes and the answer, and mix up *none* and *not read* again.

## Shortcuts

None.

## Technical choices to overrule

- **The two tabs appear once the map is in,** since only the map says whether there are tracks. They used to be there at once. The vehicles' tabs do the same.
- **The 3D view looks at the world, not at the area:** an area without rails in a world with rails keeps the two tabs, as before. The vehicles' tabs look at the area.
- **An older snapshot whose rails answer fails** hides the two tabs too: until the answer is in, it can't be told from a world without rails.

## Tests

- `rails-on-the-map.spec.ts`: a world without rails, one with only a train station, and an older snapshot.
- `rails-in-the-scene.spec.ts`: the tabs while the rails are being worked out, for an older snapshot and in a world without rails.
- `map-page.spec.ts`: no toggle, legend or tabs in a world without rails. Its default world now has a track; it had none while claiming to hold rails.
- `web/e2e/rails.spec.ts`: the recorded truck world, which has no rails, on the map and in 3D.
- `web/e2e/pipe-design.spec.ts`: its two tests of a risk in focus before the map is in caught the 2 px.

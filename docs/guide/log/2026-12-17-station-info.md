# A train station's Info panel like a building's

Part of spec #357 (PR #369), asked by the owner. In the 3D view's Info panel a freight platform shows its icon beside its name and a *Show on the map* link; a train station and an empty platform showed neither. Now they show both, and the map rings and frames a station or an empty platform it's sent to.

## What was built

- **Map:** `locate` (`web/src/app/world/map/map-model.ts`) finds a train station or a platform by id among `world.rails.stations`, at the middle of its track. `?focus=<id>` goes through `locate` in `focusOnBuildable`, so a station's or empty platform's id now gets the yellow ring and the framing a building gets.
- **3D view:** a pressed rail piece (`RailPiece` in `rails-in-the-scene.ts`) carries `buildable`: the id to show on the map and its class name, `null` where the snapshot has none. Tracks, signals and buffer stops have no `buildable`. An empty platform is now picked as itself (`PieceRef` kind `platform`), titled *Empty platform*, with its station's name and platform row as before.
- **Info panel:** the rail-piece branch of `area-page.html` draws the class's icon in the heading when there is a class name, and the *Show on the map* link, as the building branch does (not in an embedded view).
- **Tests:** `map-model.spec.ts` (a station and an empty platform located halfway along their track, without a class name); `rails-in-the-scene.spec.ts` (a station and its empty platform each with its own id and class; an older station without a class name keeps its id). `e2e/rails-3d.spec.ts`: the journey asserts the station's icon and its link; a new test presses a station, follows *Show on the map* and finds the yellow ring in view on the map.

## .NET points

- None: a web-only change.

## Design

The map's `locate` owns "where on the map is this id"; it grows by one more kind of buildable and its interface doesn't change. The rails-in-the-scene module owns what a pressed rail piece says; `RailPiece` grows by `buildable`, which hides from the page how a piece's id and class are found (a station's own, or an empty platform's within its station).

## Shortcuts

- None.

## Technical choices to overrule

- **The ring sits on the middle of the track** (the station's `from`/`to`, in metres), not on `building.position`. That's where the map draws the station, and it works for older snapshots without a building; the station-boxes step derives the building's position from the same middle, so they coincide.
- **An empty platform is its own piece:** pressing it shows *Empty platform*, its own icon and its own *Show on the map*, with its station's name and platform row as lines. The rail-pieces-info step had it show its train station, titled *Train station*; that would have put the station's icon and link on the platform's press.
- **The heading keeps the fixed titles** (*Train station*, *Empty platform*), not the catalog's building name, so it reads the same with or without a class name.
- **No link for tracks, signals and buffer stops:** the map's `locate` doesn't find them, and nothing asked for it.
- **The e2e routes the catalog's icon list** (`Desc_TrainStation_C`) in the journey, as `pipe-design.spec.ts` does, since the recorded answers have no icons.
- **No screenshots reviewed or added:** the owner chose to skip the evidence for this change; the icon, the link and the map's focus are asserted in the page test.

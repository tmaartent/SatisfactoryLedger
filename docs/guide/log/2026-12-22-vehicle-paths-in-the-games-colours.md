# Vehicle paths in the game's colours

The owner on the running app (PR #413, spec #402): draw the vehicle paths in the colours the game gives them. This replaces the spec's one neutral colour with hatched intersections.

## What was built

- **A path's condition** (`VehiclePathLayout.ConditionOf`): invalid, loose end, intersecting or connected, the first that holds. The owner decided that order, and that one vehicle type failing makes a path invalid.
- **The API answers `condition`** on a path of the map, in place of `intersection` (`MapVehiclePath`). It's worked out on request, so no snapshot needs a new import.
- **Red, yellow, green and blue** on the map and in 3D (`path-looks.ts`), with their texts in both legends. The hatching is gone. A path on an unused network is dashed, in a faded shade of its colour. A legacy path stays dashed purple.
- **A clicked path is white** on the map and in 3D, since yellow now means a loose end. A clicked track stays yellow.
- **"Vehicle path network x of y" is gone** from a path's and a truck station's facts (the owner: the number means nothing to a user). A path on an unused network says that no vehicle stops on it or the paths connected to it (`vehicle-path-facts.ts`).

In the Truck Test World: 149 connected, 37 intersecting, 3 with a loose end, none invalid. Red is covered by unit tests only: no test save has an invalid path.

## .NET for a Java/Spring reader

- **`switch` with `_ when …` arms** reads as an ordered list of conditions: the first true arm answers. Java's `switch` with `case Object o when …` does the same.
- **`CountBy(node => node)`** (.NET 9) is `Collectors.groupingBy(identity(), counting())` in one call. It gives key and count pairs; `ToDictionary()` without arguments turns those into a dictionary.

## Design

- **`VehiclePathLayout`** owns the concept. Its interface grows by one method, which hides the order, what counts as a loose end and which paths are in an intersection. The result builder no longer collects the paths of the intersection groups itself.
- **`path-looks.ts`** stays the one place that turns a path into a colour. The map's layer and the 3D scene lost their hatching code.

## Shortcuts

- **The recorded answers got only the new field**, taken from the running app's answer for the same save by path id. Every path then equals that answer. `record-e2e.sh` needs a database without the owner's worlds.

## Technical choices to overrule

- **A truck station at a path's node joins that end.** No path in the test save ends at a station alone, so the game's colour there isn't checked.
- **Any other path at the node joins an end**, whichever way it runs. A path that only leads into a node where another also arrives counts as connected.
- **The exact shades** are ours, picked to stand out on the dark map.
- **The legend no longer says "with the way it runs"**: the arrows say it.
- **The network count in the legend stays** ("189 vehicle paths … in 26 vehicle path networks, 3 unused"), and so does "Rail network x of y" on a track.
- **A clicked truck station keeps its yellow outline.**

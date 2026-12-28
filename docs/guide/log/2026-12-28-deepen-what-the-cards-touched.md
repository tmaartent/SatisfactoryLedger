# What the cards touched, deepened (#529)

**Kind:** fix

The closing ticket of spec #516. It went through the shortcuts of the spec's step logs and the spec's diff against `origin/main`, and closes the architecture review of 2026-12-27. One fix the player can see; the rest changes no behaviour.

## What was built

**The fix.** While you chose an area on the map, Enter on a focused mark still opened its popup (#527 left it open, unreproduced). It reproduced: Leaflet opens a popup on the key press, and the map stopped only clicks. `ignoreClicksOn` in `web/src/app/world/map/layer-on-the-map.ts` now stops Enter too. The zoom buttons and a popup's close button still take it.

**The refactors:**

- **One module says how a pipe risk is told.** `design-risks/design-risk-list.ts` is gone. `pipe-design.ts` holds the colours and the machines' summary; where a mark sits beside its piece and the popup's text went to `pipe-risks-on-the-map.ts`, their only user.
- **Asking where a lit risk is no longer draws it.** `RailLayer.highlight` and `VehiclePathLayer.highlight` did both. Now `boundsOfRisk` answers the place, and `drawRisk` (rails) and `drawLitRisk` (vehicle paths) draw, as one of the layer's `draws`.
- **The map's legend takes its belt, pipe and building colours from `piece-colour.ts`,** no longer from the stylesheet.
- **A stored point turns into an answer's position in one place per position type:** `TrackPosition.From`, used by the rails and the map, and `DesignRiskPosition.From`, now used by the drone ports too.

## Tests

- `layer-on-the-map.spec.ts`: Enter opens no popup while an area is being chosen, and does afterwards. It failed before the fix.
- `web/e2e/pipe-design.spec.ts`: the same with a real key press, on the devices with the *Select an area* button, in the test that already opened that popup.
- The refactors stay under the existing tests. None was moved or deleted.

## .NET points

- **`[return: NotNullIfNotNull(nameof(place))]`** on `DesignRiskPosition.From(PointResult? place)`: the compiler knows the result isn't null when the argument isn't, so one method serves a risk that may have no place and a drone port that always has one. Java has no such link between argument and result; you'd write two methods. In the primer.

## Design

No module is new and no agreed interface grew. The layer on the map keeps its interface: `litRisk` now only answers a place, which is what its type said. Deletion test for `design-risk-list.ts`: its content fell to two modules that each needed a different half, so it was only a place to keep things.

## The spec's shortcuts

Done here:

| Shortcut | From |
|---|---|
| Enter on a focused mark while an area is being chosen | `red-loose-end` |
| The legend's colours in the stylesheet | `red-loose-end` |
| `design-risk-list.ts` folds into `pipe-design.ts` | `the-pipe-design-tab-is-the-shared-one` |
| `litRisk` draws the picked risk and says where it is | `layer-on-the-map` |
| The conversion of a point at the end of the rail answers' file | `map-answer-without-copies` |

Done earlier in the spec: *read the signals, then check for the map* (#525), *a piece's colour stated twice* (both logs that name it, #527), *a layer that leaves out `choosesAnArea`* (#527), *the Pipe design tab is still the pipes' own* (#522), *`EachOnce` compares risks as JSON* (#520).

Carded, in the review's *Carried to the next review*:

| Shortcut | From | Why not here |
|---|---|---|
| The stored `RiskCount` without a reader | `train-risks-once` | changes a stored result |
| Two enums for a leg's problem | `worded-by-world` | changes a stored result |
| `shownByTheirRisk` in the Trains tab | `worded-by-world` | a new field in `/rails` |
| `piece` copied into `sitsAt` | `the-pipe-design-tab-is-the-shared-one` | renames a field in `/design-risks`; the spec keeps the pipes' placement their own |
| A picked risk's routes on the map, for trains | `lit-routes` | changes how the map looks: the owner's call |
| Each 3D layer asks `factoryView()` | `lit-routes` | two one-line checks |
| `placeOf` also finds the rails' pieces | `buildings-and-belts-on-the-map` | a link names no family |
| Three drawing classes guard their map | `layer-on-the-map` | the guards hide no signal, and zooming needs the map anyway |
| `fleet.ts` and `rails.ts` resolve indexes alike | `vehicle-risks-once` | a shared function would be as wide as what it hides |

Closed without a change:

- *The domain says `Unconnected`, the stored result `Unused`* (`pipe-risks-have-an-order`): the owner kept both words, and `PipeResults` is where one becomes the other.
- *`ListedVehicle.riskCount`* (`vehicle-risks-once`): the row of a list, with nothing else about the risks.

The architecture review and `stops-carry-their-names` had none.

## Shortcuts

None new.

## Technical choices to overrule

- **Only Enter is stopped, not every key,** so the arrow keys and + and - still move and zoom the map while an area is being chosen.
- **The white-yellow ring of a provider in the legend stays in the stylesheet:** it stands for any purity and is no piece's colour.
- **`TrackPosition` and `DesignRiskPosition` stay two types.** They have the same fields, but both names are in the API's contract.

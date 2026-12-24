# The vehicle choice knows where its vehicles stood

The last ticket (#445) of the spec about vehicles at their saved place (#439). It deepens the modules the other tickets touched, and adds two small things.

## What was built

- **The vehicle choice** (`vehicle-choice.ts`) takes the map's shapes and, in 3D, the area. It answers which listed vehicles stood where (`standing`) and whether the save has to be imported again to know (`asksToImportAgain`). The map and the 3D view both ask it; each used to join the list with the saved places itself.
- **The Vehicles tab** takes the whole choice. The pages used to pass it seven signals each.
- **`vehicleDetails`** takes one object and works out the vehicle's risks itself.
- **A pressed path in a factory's view carries no vehicles.** The switch `listsVehicles` on the card is gone.
- **`VehicleBoxes`** has `place` and `standOut`, as `VehicleMarkers` on the map has `draw` and `standOut`. Choosing a vehicle only changes the materials and draws one outline.
- **The empty Info tab in a factory's 3D view** no longer says to click a vehicle, since that view draws none.
- **`check.sh web`** also runs `ng build`, the only step that checks the stylesheet budgets. A sheet over 8 kB fails it; the warning above 4 kB, which `map-page.scss` has, only shows in the log.

Nothing else visible changes.

## .NET points worth noticing

No .NET changed. Two points of Angular and TypeScript:

- **A `computed` with its own `equal`** is a cached derived value that tells its readers only when the comparison says it differs, like `distinctUntilChanged` in Reactor with a comparator. `standing` compares by content, so asking for the vehicles again redraws no marker or box and keeps an open tooltip open.
- **An absent property and `null` say different things** in `PressedPath`: without `vehicles` the view has no list of them, `null` means they aren't known yet, and `[]` means no route drives there. In Java that would be a sealed interface with three records.

## Design

Who stood where, and who drives over a path, are worked out in the vehicle choice. What a vehicle's text says is worked out in `vehicle-path-facts.ts`. Both views ask the same two modules.

**The deletion test:** without `standing`, the join, the wait for the list and the area's filter come back in both views, and the area's rule a second time for the details. `sameContent` (`shared/same-content.ts`) is one line, shared by the choice and the map so that both compare the same way.

The interfaces the spec named:

| Module | Its interface |
|---|---|
| The save reader | As agreed |
| The snapshot and its layout document | As agreed, plus `HoldsSavedPlaces` stored in the layout (named in [vehicles on the map](2026-12-23-vehicles-on-the-map.md)) |
| The vehicle path shapes and `/map` | As agreed |
| The vehicle choice | **Differs, for the owner:** `select` and `vehiclesOver` as agreed, and wider by `selectedOutside`, `standing`, `asksToImportAgain` and an optional area |
| The vehicles on the map | As agreed, now that `lacksSavedPlaces` is gone from it; it takes a callback for a clicked vehicle |
| The vehicles in the scene | **Differs, for the owner:** the pressable piece and the path card as agreed, and wider by `select` and the callback `vehiclePressed`; a layer's pieces also gained `textAt`, the text under the pointer |

## Shortcuts, per step log

| Shortcut | From | Done or carded |
|---|---|---|
| The Vehicles tab takes `lacksSavedPlaces` as an input of its own | [vehicles on the map](2026-12-23-vehicles-on-the-map.md) (#440) | Done: `asksToImportAgain` on the choice |
| The page passes the choice's signals to the tab one by one | [vehicles in 3D](2026-12-23-vehicles-in-3d.md) | Done |
| `vehicleDetails` has six parameters | the same | Done |
| All boxes are made anew when another vehicle is selected | the same | Done |
| `listsVehicles` is a switch on the card | [vehicles in the path card](2026-12-24-vehicles-in-the-path-card.md) | Done |
| The hint's words are in the page's template | the same | Carded below |

[Vehicles of a path](2026-12-23-vehicles-of-a-path.md) named none.

**Card for the next architecture review:** the words of the hint under the 3D view, and of the empty Info tab, are in the area page's template, apart from the layers that decide what can be pressed. The deep version lets each layer name its own pieces. It doesn't fit this spec, because it changes the layers of the pipes, the rails and the buildings too. This ticket's fix of the Info text is an example of the two drifting apart.

This ticket leaves no new shortcut.

## Tests

- *says which snapshot lacks saved places: one imported before they were read* moved from `vehicles-on-the-map.spec.ts` to `vehicle-choice.spec.ts`, as *asks to import the save again only for a snapshot from before saved places were read*.
- The Vehicles tab's tests hand it a choice made of signals instead of setting its inputs.
- The Info text has a Playwright test of its own in `vehicle-paths-3d.spec.ts`. The existing Playwright tests are unchanged.

## Technical choices to overrule

- **The area's tab still doesn't ask to import again**, as before: `asksToImportAgain` is false for a choice with an area.
- **The rule for which vehicles an area lists stays in the scene module**, since it depends on the paths drawn there.
- **The Info text is tested on the desktop and with a mouse only**, since the sidebar starts collapsed on a touch screen.

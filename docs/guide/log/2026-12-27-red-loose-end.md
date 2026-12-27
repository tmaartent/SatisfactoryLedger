# A loose end is red on the map (#527)

**Kind:** feature

The last part of card 2 of the architecture review of 2026-12-27, in spec #516, after a fix of its own.

## What was built

**The fix.** While you chose an area on the map, a click still opened a belt's popup or a pipe risk's popup, and still highlighted a track. No click on the map chooses anything now while you choose an area (user story 15).

Each family of things on the map had to ask for that rule itself, and three had forgotten it. The map holds it now: `ignoreClicksOn` in `web/src/app/world/map/layer-on-the-map.ts` stops the click before Leaflet hears it. The families lost their `choosesAnArea`. The zoom buttons and a popup's close button keep working.

**The feature.** A belt, lift or pipe with an end connected to nothing is red on the map, as thick and as opaque as a bottleneck, as the 3D view has drawn it in red since 2026-11-23. Its popup still says which of the two it is. The map's legend says *Bottleneck or loose end*, as the 3D view's does.

`web/src/app/world/piece-colour.ts`, beside `buildable-text.ts`, is the one place both views ask for a colour:

- `conveyorLook`: trouble (a bottleneck or loose end), else short of head lift, else its kind; `conveyorColours` gives each its colour;
- `buildingColour`: a machine's or generator's status, or its kind's colour. A provider is blue on the map and grey-blue in 3D: that difference stays, and is stated here;
- `providerEdgeOnTheMap`: the purity of the provider's node.

## Tests

- `piece-colour.spec.ts` is new, and takes over the colour tests of `area-model.spec.ts` and `map-model.spec.ts`.
- The families' tests of a click while an area is chosen gave way to one set in `layer-on-the-map.spec.ts`. The page has three: a loose belt, a pipe risk's mark and a track. Those three failed before the fix.
- `web/e2e/pipe-design-3d.spec.ts` zooms in on the loose belt, reads its colour from the map's canvas, away from the starved machine beside it that is the same red, and reads the legend. Its shot keeps its name, `loose-end-popup`.
- `web/e2e/pipe-design.spec.ts` looks for the orange of a pipe short of head lift. The Pipe Test World's pipe it looked at has a loose end too, so it's red now; the tests look at another pipe, 4 m short as well, that is connected at both ends.

## Points worth noticing

No .NET this time. One point about the browser:

- **A click travels down to its target, and then up again.** A listener with `capture: true` hears it on the way down, so the map's container can stop it before any marker or line does. In Java: a servlet `Filter` that ends the request before a controller sees it.

## Design

- **The rule sits on the map, not in each family.** A family can't bind a click without it, also not through Leaflet's own `bindPopup`. The pipe risks needed no change.
- **`piece-colour.ts` imports neither view.** `map-model.ts` and `area-model.ts` import each other, so the shared colours moved out of `map-model.ts`.
- **`headLiftLook` became `describeHeadLift`:** only its sentence was still asked for.

## Shortcuts

- **The keyboard isn't covered.** Enter on a focused mark still opens its popup while an area is being chosen: Leaflet opens it on the key press, and only clicks are stopped. The deep version stops both; the user story asks for clicks.
- **The legend's own dots and lines still state their colours in `map-page.scss`.** The deep version binds them to `piece-colour.ts`, as the head lift line already is.

## Technical choices to overrule

- **A link in a popup that was already open isn't followed either** while an area is being chosen.
- **How thick and opaque a belt is stays with the map,** in a table by `ConveyorLook`: the 3D view draws every tube alike.
- **A pipe that is both loose and short of head lift is red and no longer orange on the map,** as in 3D. One pipe in the Pipe Test World is. Its tooltip and its design risk's mark still say it's short of head lift.

# Buildings and belts get their module on the map (#526)

**Kind:** fix

Card 2 of the architecture review of 2026-12-27, in spec #516, after a small fix of its own.

## What was built

**The fix.** While you chose an area on the map, a click on a truck station still highlighted it, and a click on the mark of a path design risk still chose it. Both are left alone now, as the paths and vehicles were (user story 15). They go through the layer's `click` in `vehicles/vehicle-path-layer.ts`.

**The refactor.** Nothing visible changes. `web/src/app/world/map/buildings-and-belts-on-the-map.ts` draws the machines, belts and pipes, providers, logistics and consumers, on the layer module of #525. The map page went from 897 lines to 558.

It takes the world, the texts (`says`) and what is highlighted: a factory or a status, with its pieces. It gives back:

- `highlighted`: the view that shows the highlighted pieces, for `mapView`;
- `placeOf` and `openTooltip`: where a piece is, and its tooltip, for a link to it;
- `attach`.

What was opened or asked to explain it tells through `openFactory` and `explain`; a first tap on a touch screen through `highlightFactory`. It hides the shapes, colours, tooltips and popups, the rings, the tapped piece, and keeping a tooltip open over a redraw.

## Tests

`buildings-and-belts-on-the-map.spec.ts` is new. It asks through real clicks and what is drawn, where the page's tests read a private map of shapes. The page keeps three tests that it wires the module up: a link opens a machine's tooltip, a platform's tooltip follows the rail layer, and two taps highlight a factory in the list and then open it. #517's tests of the logistics' colour moved here.

## Points worth noticing

No .NET this time, and nothing new for the primer; its entries on tooltips point to the new module. One TypeScript point:

- **`Highlight` is a union told apart by `of`.** Only a highlighted factory has a `factoryId`, so the compiler refuses to ask a status for one. In Java: a `sealed interface` with two records.

## Design

- **The new module owns the buildings and belts on the map,** as `areaInTheScene` does in 3D. The page keeps which factory or status is highlighted, because its tabs choose it.
- **Deletion test:** without it, some 300 lines of drawing, tapping and tooltips go back into the page, where only whole-page tests reach them.

## Shortcuts

- **A piece's colour is still stated here and in `area/area-model.ts`.** The deep version is one place for both views: #527.
- **`placeOf` also finds stations and platforms of the rails,** because `locate` in `map-model.ts` looks through the whole world. The deep version: each family answers for its own pieces. Not now: a link names a piece without its family.

## Found, not fixed

- **Three more clicks count while an area is being chosen:** a belt's popup and a pipe risk's popup open, and a clicked track is highlighted. The first two are Leaflet's own popups, which open without asking the layer. They change what the player sees, so they need a `fix:` of their own; the pipe risks' card is #522's.

## Technical choices to overrule

- **`Highlight` says what it is of,** a factory or a status, so the module knows by itself when to ring the pieces and when a second tap opens the factory.
- **Callbacks and not signals for what was opened or asked to explain:** they are events, and the page acts on each once.
- **The module makes the *See in 3D* link itself,** with Angular's `Router`; the page only gives the snapshot.
- **The module lets go of the tapped piece on a click beside the buildings by itself.** The page lets go of the factory or status on the same click.
- **The rings around a status's pieces are drawn before the resource nodes,** and no longer after them. They'd only differ where a node without an icon lies under a ring.

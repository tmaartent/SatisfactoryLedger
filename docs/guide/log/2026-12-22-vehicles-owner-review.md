# The owner's review of the vehicles

Five points from the owner on the running app (PR #413, spec #402), branch `feat/402-vehicles-on-the-map`.

## What was built

- **No *Clear* button** on the vehicle path panel, the truck station panel and the chosen vehicle (`vehicle-path-info.ts`, `vehicles-tab.html`). Clicking elsewhere lets go of a path or station; clicking the vehicle again lets go of it.
- **A pressed path is yellow in 3D too** (`vehicles-in-the-scene.ts`): the map's `pickedColour`, now in `route-colours.ts`, drawn as a wider ribbon on top of the paths. The rails in 3D use the same constant.
- **A path's and a truck station's facts are in a tooltip on the map**, as the rails' are (`vehicle-path-layer.ts`, texts in `vehicle-path-facts.ts`). The Info panel's sections for them are gone from the map page; the 3D view keeps its Info panel, as it does for rails.
- **A clicked track is highlighted, without the rectangle** (`rail-layer.ts`, `map-page.scss`). Nothing of ours drew the rectangle: it was the browser's focus outline, see the primer.
- **The L and U signs show from zoom 0** (`TruckStationsFromZoom`). At the signals' level, -1, those of the Truck Test World still overlapped. The numbered stops of a chosen vehicle show at every zoom.
- **Page tests:** `clearOfTheLegendAndTheFocus` (`e2e/map.ts`) now waits before it lets go of the map. Leaflet's inertia flung the map away on the iPhone, so its `rail-markers` shot had been empty.

## .NET for a Java/Spring reader

None: only the web app changed.

## Design

- **The vehicle path layer** owns which path or station is picked. Its interface got smaller: the map page no longer passes a callback or reads the pick. The same holds for the picked track in the rail layer.
- **`marks-on-the-map.ts`** gained `tooltipOf` and `TooltipText`, which came from the rails, and `route-on-the-map.ts` gained `pickedOutline`. Deleting either would write the same markup and outline twice.

## Shortcuts

- **The verdicts are worded twice**: as tooltip lines (`vehiclePathText`) and as a table in 3D (`vehicle-path-info.ts`), both from the same facts. The deep version is one description that both render; it's worth it once a third place shows them.

## Technical choices to overrule

- **The clicked track is highlighted, not its whole block.**
- **A clicked track in 3D gets no highlight**, as before.
- **The *Clear* buttons of the pipe and rail risks stay**, on the map and in 3D. They are from earlier features.
- **The focus outline is off for every line on the map.** Leaflet opens a line's tooltip when it gets focus, so focus still shows.
- **A tooltip is at most 45% of the window wide** (320 px at most), so it fits beside its mark on a phone. The legend still covers a tooltip that opens over it, as with the rails.

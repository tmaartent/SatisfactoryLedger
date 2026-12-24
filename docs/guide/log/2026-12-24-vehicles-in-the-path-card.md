# The vehicles in the card of a pressed path

Ticket #444 of spec #439. The card of a path pressed in 3D lists the vehicles whose route drives over it, as the map's popup did already.

## What was built

- **One card for both views:** `VehiclePathInfo` (`web/src/app/world/vehicles/vehicle-path-info.ts`) shows the path's facts and its vehicles: name, type and colour, each a button. It also holds the texts for *no vehicle's route drives here* and for *not known*. The 3D Info panel had this component for the facts only; the map's popup wrote its own elements by hand and now shows the component.
- **In 3D:** `vehicles-in-the-scene.ts` asks `choice.vehiclesOver(path.id)` for the pressed path. Pressing a name selects the vehicle and opens the Vehicles tab at its row, through the same `select` as pressing its box.
- **A factory's view** shows the facts only: it has no Vehicles tab to open.
- **The hint under the 3D view**, for a mouse, names what can be clicked: *a building, belt, pipe, lift, rail, vehicle path or vehicle*. A factory's view leaves out the vehicle, since it draws none.
- **Tests:** the card's texts and buttons are tested in `vehicle-path-info.spec.ts`, the question and the selecting in `vehicles-in-the-scene.spec.ts`. The first Playwright journey of `vehicle-paths-3d.spec.ts` presses a path, checks that its last name and the sidebar's close button can be pressed, and presses the name. `layout.spec.ts` checks the hint in both views, and that it stays on one line.

## Framework points

- **A component outside any template:** `createComponent(VehiclePathInfo, { environmentInjector })` makes one in code, as Spring's `AutowireCapableBeanFactory.createBean(…)` makes an object the container didn't declare. Whoever makes it also attaches it to change detection (`ApplicationRef.attachView`) and destroys it. See the primer.
- **An `output()`** is the component's event: `vehiclePressed.emit(id)`. A template listens with `(vehiclePressed)="…"`, code with `instance.vehiclePressed.subscribe(…)`. The nearest in Java is a `Consumer<String>` passed to the constructor.
- **An input with a default** (`input(true)`) may be left out by the caller; `input.required` may not, and the compiler checks it.

## Design

- **`VehiclePathInfo` owns what a pressed path shows.** Its interface is `PressedPath` (the facts, and the vehicles or `null` when not known), `listsVehicles` and `vehiclePressed`. The three states, their texts and the look of a line are hidden behind it.
- **`VehiclePathPopup`** keeps what belongs to Leaflet: where the popup opens, its size, staying open while the answer changes, and letting go of the path when it closes.
- **`VehiclesInTheScene` grew by `select`**: choosing a vehicle and telling the page belong together, for a box and for a name.
- **Deletion test:** without `VehiclePathInfo`, the lines and texts would be written twice, once as a template and once as hand-made elements.

## Shortcuts

- **`listsVehicles` is a switch on the card.** The deep version lets the scene leave the vehicles out of `PressedPath` in a factory's view, with a third state beside *none* and *not known*.
- **The hint's words are in the page's template**, apart from the layers that decide what can be pressed. The deep version lets each layer name its own pieces.

## Technical choices to overrule

- **The path stays pressed after a name is pressed**, as on the map, so the Info tab still has the card for the next name. Pressing a vehicle's box does let go of it, as before.
- **The hover colour of a line** is a tenth of the text's own colour, so it works on the popup's white and on the dark panel.
- **The hint says *building* where it said *machine***, since stations and storage can be clicked too. The touch screen's hint, *Click any object to inspect it*, is unchanged: it holds in both views.
- **With a risk tab or the Vehicles tab open, pressing a path doesn't bring its card forward.** Every press in 3D already worked that way: the card waits in the Info tab.

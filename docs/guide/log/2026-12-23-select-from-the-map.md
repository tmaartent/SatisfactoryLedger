# Selecting a vehicle on the map

Ticket #441 of spec #439. A click or a tap on a vehicle on the map selects it in the Vehicles tab.

## What was built

- **Selecting from outside the list:** `VehicleChoice` (`web/src/app/world/vehicles/vehicle-choice.ts`) gained `select(vehicle)`, which always selects and never lets go, and `selectedOutside`, which tells the list that it happened. Neither knows about the map, so the 3D view can use them as they are.
- **The list follows:** `vehicles-tab.ts` scrolls the selected vehicle's details and then its row into view when a vehicle is selected outside it.
- **The map:** a marker in `vehicle-markers.ts` tells which vehicle was clicked. `vehicles-on-the-map.ts` selects it and tells the page, and `map-page.ts` opens the Vehicles tab through its sidebar. The zoom to the route is the one a choice in the list already had.
- **Standing out:** the selected vehicle is larger, has a yellow glow and lies above the others, which are faded and can still be clicked. A selection made in the list looks the same.
- **Touch:** a marker is now a `<button>`. As a `<div>`, a tap on it did nothing in WebKit, the engine of the iPhone and iPad; see the primer, *A tap in WebKit can click something else than it touched*.
- **Tests:** `vehicle-choice.spec.ts` is new; `vehicles-tab.spec.ts` and `vehicles-on-the-map.spec.ts` grew. The Playwright journey over the vehicles on the map goes on with a click, a second click on the same vehicle, and a click on a faded one while another tab is open, by tap on the touch devices. The specs' helper `toThe` no longer clicks the middle of the map once its target is centred: that now selected the vehicle standing there.

## Framework points

- **`afterRenderEffect`** runs again whenever a signal it reads changes, but only after Angular has updated the page. Scrolling needs that: the row unfolds first. An `effect` can run before it. Spring's nearest is `@TransactionalEventListener(phase = AFTER_COMMIT)`: react to a change once it's really there.
- **A signal compares by identity for objects.** `selectedOutside` holds a new `{ vehicle }` each time, so selecting the same vehicle again still notifies; the bare id would be equal and pass unnoticed. In Java terms: `==` on a new object, not `equals`.

## Design

- **Owning module:** the vehicle choice. Its interface grew by `select` and `selectedOutside`; that a repeated selection counts as a new one is hidden behind it.
- **`vehiclesOnTheMap`** grew by one parameter, a function called when a vehicle is clicked. Which marker, how it's drawn and how it fades stay inside.
- **Deletion test:** without `select`, the map and the 3D view would each have to work around `choose`, which lets go of a vehicle chosen twice.

## Shortcuts

- **The tab learns of an outside selection through an input the page passes on** (`[selectedOutside]`), beside the choice's other inputs. The deep version hands the tab the whole choice as one input, which would hide these signals from both pages. Left because it changes every input of a tab that the 3D area page uses too, and #443 changes that page.

## Technical choices to overrule

- **A second click on the selected vehicle scrolls its row into view again**, but doesn't zoom again.
- **The other vehicles fade to 40%.** The selected one is 6 pixels larger with a yellow glow, the yellow of a picked truck station.
- **The details scroll into view first and the row last**, so the row wins when both don't fit. This also holds for a choice in the list.
- **The page opens the tab through a function it passes in**, so the vehicles' modules don't know the sidebar.
- **A marker is hit on its own square of 12 to 24 pixels; there's no larger invisible tap area.** One would cover the station's mark beside a docked vehicle. Zoomed out on a phone that is a small target.
- **A marker is a button left out of the tab key's order** (`tabindex="-1"`), as before: the list is the way by keyboard.

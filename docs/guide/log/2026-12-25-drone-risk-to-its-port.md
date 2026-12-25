# A drone risk shows its port on the map

The owner clicked the port in a drone's risk ("BUS: Reanimated SAM") and the map didn't go there. A risk's place was the whole flight line, which the map already showed because its drone was chosen, so nothing seemed to happen.

## What was built

- **A risk of a chosen drone moves the map to the port it is about**, at either end of the line or the drone's own. The line stays thick, and letting the risk go leaves the map where it is.
- `drone-listing.ts`: a listed risk has `at`, its port's point on the map; `drones-on-the-map.ts` shows that point.

The API already sent the port's position with each risk, so nothing changed there.

## .NET points worth noticing

None: this step is web only.

## Design

`droneListing` owns the step from metres to a point on the map, as it does for a port without a flight. `riskChoice` already passed the risk to `placeOf`; the drones ignored it. Nothing new to delete: without `at`, the layer would convert the position itself.

## Shortcuts

None.

## Technical choices to overrule

- **The port gets no ring of its own.** It stands where the thick line starts or ends. A port without a flight keeps its ring, as it has no line.
- **The zoom is the one a port without a flight gets**, so the rest of a long flight falls outside the view. A click on the line shows the whole flight again.
- **A second click on the same risk still lets it go**, and doesn't move the map. So after moving the map away, it takes two clicks to come back to the port.

## Tests

- `drones-on-the-map.spec.ts`: the view asked for is the risk's port. It failed on the flight's bounds before the fix.
- `e2e/drones.spec.ts`: the two risks of *Steel Yard → Iron Hub*, one per port, each bring their own port to the same spot on the screen. Before the fix the two were 119 pixels (phone) and 200 pixels (desktop) apart.

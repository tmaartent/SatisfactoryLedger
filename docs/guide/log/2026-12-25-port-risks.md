# Drone risks of a port: power and pairing (#479)

The drones had flight lines and rows since #478, all alike. Now three things that stop a drone are found, listed and coloured (BR-A31): *port without power*, *drone without a pairing* and *pairing without a drone*.

## What was built

- **`DroneRisks.Find(layout)`** (`World.Domain/Drones/`) goes over the ports and gives the shared risk report. One port's risk is one risk, naming the drones it shows on and whether it is listed under the port.
- **The stored result is at version 2,** so stored drones are worked out again. `/drones` answers one list of `risks`; each drone and each port points into it with `riskIndexes`. A snapshot from before version 22 says its risks are *not checked*, and why.
- **The Drones tab:** the rows with a risk come first, with their number of risks and "Port without power · Iron Hub". A port without a flight gets a row, saying "no flight", only when it has a risk. The chosen row lists all its risks, and a chosen risk is explained above the list.
- **The map:** a line has the colour of its drone's first risk, somewhat thicker, and keeps it when chosen. A chosen port without a flight gets a ring. Choosing a risk moves the map to the line or the ring again.

**Tests:** `DroneRisksTests` has each kind wrong and right on hand-made layouts; `DronesResultTests` has the indexes, the version guard and *not checked*; `WorldDronesApiTests` has the endpoint. On the web they are in `drones-tab.spec.ts`, `drones-on-the-map.spec.ts` and the two journeys of `e2e/drones.spec.ts`. BR-A31 left `untested-rules.txt`, which is now empty.

**The recording:** as in #477, a throwaway integration test imported the four test worlds, and its `/drones` answers went into `web/e2e/fixtures/api.json`. No recorded world has a drone risk, so the journeys' fleet is written by hand.

## .NET points worth noticing

- **`ToLookup` with a `bool` key** (`DroneRisks.cs`) splits the drones using a port into those that fly and those that stay home. It is `Collectors.partitioningBy` in Java, with one difference: a lookup's `Count` counts the keys that occur, so `Count == 0` means no drone at all, while Java's map always has both keys.
- **`Select((risk, index) => …)`** (`DroneResults.cs`) hands each item its place in the list. Java's streams have no such overload; there it takes an `IntStream.range`.

## Design

- **`DroneRisks`** is the whole interface: a layout in, a report out. Which drones show a risk is decided there and nowhere else; the stored result, the answer and the page only follow the indexes. Without it, that rule would be repeated in the page.
- **`drone-listing.ts`** owns the rows: their order, names and risks. The tab and the layer draw what it gives.
- **`riskChoice`** (#476) now holds the chosen drone, without a design tab and without *See in 3D*; it needed no change.
- **`drone-colours.ts`** is the one place that gives a drone its colour, for the line, the arrow, the ring and the swatch.

## Shortcuts

- **The look of a row with a risk count is written twice,** in the Vehicles tab and in the Drones tab. The deep version is a shared risk count component; it would change the Vehicles tab, so not in this step.

## Technical choices to overrule

- **The colours without a prototype:** *port without power* is cyan `#18ffff`, *pairing without a drone* blue `#448aff`. Measured against the desktop screenshot's map and against the dark list, cyan has a contrast of about 15 and 13 to 1, blue 5.6 and 5. Both are further from every other risk colour, yellow and white than the prototype's own orange and amber are from each other. Blue is close to the vehicle paths' blue, but such a port is only ever a ring.
- **A drone's risks are indexes into one list,** as the vehicles' are, not copies per drone.
- **A port that is only flown to gets no row of its own** when it has no power: every drone flying there shows it.
- **Missing power where a drone stays home** shows under that port as well as on the drones flying there.
- **A drone without a pairing isn't shown on the drones flying to that port:** it doesn't stop them.
- **The ring shows as soon as the port's row is chosen,** not only for a chosen risk, as a line does. The flight lines' button hides it too.
- **A row without a risk shows a muted 0,** as on the Vehicles tab.
- **Picking a risk scrolls its explanation into view,** which takes the list away from under the finger on a phone. Without it, the explanation above the list went unseen there.
- **A port without a flight is centred on the map,** without the space kept free for the layer buttons: with it, the ring lay under the legend on a desktop.
- **`DroneRiskOrder` holds only *stops the drone*;** #480 and #481 add the other two.
- **Every kind names issue #467 as its source,** where the owner settled the drone risks.

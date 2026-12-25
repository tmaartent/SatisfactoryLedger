# Flight lines on the map (#478)

The Drones tab listed the drones since #477. Now the map draws each one's flight, and the line and its row choose each other.

## What was built

- **A flight line per paired drone** (`web/src/app/world/drones/flight-line.ts`): an arc from the home port to the paired port that bows 15% of its length to the right of travel, with an arrow at the paired port. Two ports flying to each other get two lines, one on each side. A port without a flight, and a snapshot from before version 22, draw none.
- **Choosing a drone**, on its row or its line: its line turns thick and yellow, the others go to 50%, and the map moves to it. A clicked line opens the Drones tab on its row. Pressing the row again lets the drone go.
- **A swatch on each row** in the colour of its line, and a **"Flight line layer" button** beside those of the vehicle paths and the rails.
- **A fix in the map's view** (`map-view.ts`), in its own commit: on a phone, the sheet that opens on a click made the map fit twice within one frame, and Leaflet's late first zoom won, so the line ended under the sheet. The view now shows the last fit again. The same view shows highlighted rails and vehicle paths.

**Tests:** `flight-line.spec.ts` for the shape, `drones-on-the-map.spec.ts` for the layer on a real Leaflet map, `drones-tab.spec.ts` for the rows, `map-view.spec.ts` for the late zoom, and one journey in `e2e/drones.spec.ts` on the hand-written fleet, which now has two ports flying to each other. In `map-view.spec.ts` the zoom by hand now comes a frame after the map's own.

## .NET points worth noticing

None: this step is web only. Two browser quirks went into the primer, *Leaflet starts an animated zoom a frame late* and *WebKit moves a tap's click*.

## Design

- **`drones-on-the-map.ts`** owns the flight lines. It hides the arc, arrow, colours, layer order and clicks; the map page passes it the snapshot and the view, and places the button and the tab. Without it, all of that would be in the map page.
- **`DroneChoice`** is what the tab gets: the listing, the chosen drone and whether to show its row.
- **`ViewAsked`** has an optional `topMargin`, for a view that has to stay clear of the layer buttons.

## Shortcuts

- **The space under the layer buttons is a fixed 112 pixels** in the drones module. The deep version is `seenPart` counting the buttons as covered, so every highlight stays clear of them. It would move the opening view and the rails' highlights too, so not in this step.
- **Vehicle path lines still depend on where the browser puts the click.** They have the same kind of thin touch line, so a tap in WebKit may miss them as well; that wasn't measured. The deep version is one touch line shared by both layers.

## Technical choices to overrule

- **The chosen drone is a plain signal,** not the risk choice of #476: that one needs risks with places, which come with #479.
- **An invisible 14-pixel line** takes the click, also for the mouse, and covers what lies under it.
- **The line that was pressed is the one chosen,** also when the browser puts the click beside it.
- **The lines lie above the rails and below the trains.**
- **The button is first in the row,** and only there when a drone flies.
- **The chosen line's arrow is bigger and centred on the port,** so it covers the thick line's end.
- **The swatch turns yellow** with its line.
- **The view moves again** on every click on a line, also on the one already chosen.

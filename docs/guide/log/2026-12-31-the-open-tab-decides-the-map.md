# The open tab decides what the map shows

**Kind:** feature

Card 1 of the architecture review of 2026-12-31, and the first of two PRs for #570. The icons of the sources on the two supply tabs come in the second.

## What was built

- **Each tab shows, fades or hides** the layers of the map as the table of #570 says, now in ADR-0031. Closing the sidebar brings everything back.
- **The map's picture** gets darker and greyer on every tab that fades, and on Pipe design.
- **The legend** lists only what the tab shows. The square of the logistics says what it stands for there: *Splitter, lift, storage*, *Storage*, or *Pump, junction, valve*.
- **A highlighted factory** keeps its own belts and pipes on Factories, with the splitters, mergers, pumps and valves on them.
- **Train platforms** say what they are, as other buildings do, wherever the rails are faded or hidden.
- **A layer's button** goes away while the tab hides that layer, and comes back as it was set.
- **Arrangements** no longer shows the resource nodes.

Files, in `web/src/app/world/`:

- `map/layers-by-tab.ts` (new): the table, and what the sidebar and the buttons do to it.
- `map/fading.ts` (new): how faint faded is, and fading a pane of the map.
- `map/buildings-and-belts-on-the-map.ts`: belts, pipes and buildings each at their own strength.
- `rails/`, `vehicles/`, `drones/`, `foundations/`: each layer is told its strength. The signals and the stops of a train's route moved to a pane of their own, so they fade with the tracks.
- `map/map-page.ts`, `.html`, `.scss`: the page only passes the answers on.
- `web/e2e/open-tab-on-the-map.spec.ts`: the page test.

**Speed,** on a made-up world of 41,000 lines and 20,000 buildings (the recorded Pipe Test World, 58 times), on a desktop: about 0.1 s to hide, 0.14 s to 0.4 s to bring everything back. Not measured on the owner's world.

`/code-review` found three faults, now fixed: a highlighted factory's belts stayed faint on Factories right after a supply tab, a platform's open tooltip closed when the analysis arrived, and a faded platform of the rail layer still took the mouse from the building under it.

**The page test's world is put together:** the recorded Truck Test World with the rails of the Rail Test World, one made-up drone, and a drawn picture instead of the game's. No recorded world has them all.

## Points worth noticing

No .NET this time. In the primer:

- **Leaflet's canvas draws what was added last on top,** so belts that come back have to be put under the buildings again.
- **One line can be in two groups,** which is how a factory keeps its belts while all belts are hidden.

`layersByTab` takes functions, not values: the rails need its answer, and it needs the rails' button. Each reads the other only when it draws, as with `@Lazy` on one side of a constructor cycle in Spring.

## Design

`layersByTab` owns the concept *what the open tab shows*. Its interface is one question per layer (`strength`), and what the button, the legend, the picture and the nodes need to know. By the deletion test the table would come back in the page, four layers and the legend, as the review found it. The Power tab (#585) is one more row and one more layer.

The layers' interfaces grow by one function each. Their `shown` is now called `switchedOn`, because a layer that is switched on can still be hidden by the tab.

## Shortcuts

- **What stands on a belt or a pipe is told from its class name** (`logisticsAlong`), as the prototype did. World knows it already (`GameClasses`), so this is a second copy. The deep version is the map's answer saying so for each piece; not now, because it changes the API and this step is web only.
- **The rails, vehicle paths and flight lines are drawn anew** when they come back, as their buttons always did. The deep version keeps them and hides their pane; card 5 of the review (*a pane of lines on the map*) is the place for it; not now, because it works as the buttons always have.
- **The legend's other texts** are still written out in the page. The deep version is each layer giving its own keys, as the vehicle paths do; not now, because the texts didn't change.

## Technical choices to overrule

- **Splitters, mergers, pumps, junctions and valves go with their belts and pipes:** hidden with them on Factories, faded with them on the supply tabs. The prototype left them out on the supply tabs.
- **The legend leaves out what is faded.** The ticket says it lists only what the tab shows.
- **Arrangements hides the belts of a highlighted factory too:** the owner's answer was about Factories.
- **Drones fades the other lines also in a world without flight lines,** as the table says.
- **A faded line still answers a click:** a click on a faded flight line opens Drones.
- **The branch builds on `refactor/map-view`** (#588), which builds on #587.

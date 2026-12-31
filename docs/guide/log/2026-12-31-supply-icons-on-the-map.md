# The sources on the map under the supply tabs

**Kind:** feature

The second of two PRs for #570, on top of `2026-12-31-the-open-tab-decides-the-map`.

## What was built

- **Unused supply and Unknown supply** draw the sources they list on the map, as an icon of the source's item with a ring.
- **Unused supply:** larger when more is left; the ring shows which part is left; the amount when zoomed in. Less than 0.1% left isn't drawn.
- **Unknown supply:** the ring says how long the stock lasts.
- **Icons of one item that would overlap** are one, with their number and total. A click zooms in on them. A click on a single one selects the source, as its row does.
- **The legend** says what the rings mean.

Files, in `web/src/app/world/map/`:

- `supply-on-the-map.ts`, `.scss` (new): the two lists, their icons and their legend.
- `layers-by-tab.ts`: `listsSupply`, which supply the open tab lists.
- `map-page.ts`, `.html`: the lists moved out of the page into the module.
- `web/e2e/supply-on-the-map.spec.ts` (new): the page test. **Its item icons are drawn by the test,** because the recorded answers hold no game icons.

`/code-review` found two faults, now fixed. Selecting a source always went back to zoom 1, where two that had just come apart merged again: the map now stays as close as it was, for a click in the lists too (`map-view.ts`, `keepsACloserZoom`). And sources of different items in one place hid each other at every zoom: the second now stands below the first.

## Points worth noticing

No .NET this time. In the primer: **Leaflet stacks markers from north to south**, so an icon would cover the amount of the one above it.

## Design

`supplyOnTheMap` owns *the supply of a snapshot on the map*: what is left, what the stock means, when icons merge and what a click does. The page gives it the analysis and the open tab's answer, and gets back the two lists and the legend. By the deletion test all of that would land in the page, which held the lists until now.

## Shortcuts

- **The rows of the two tabs are still written out in the page's template.** The deep version is a tab component of its own per supply, as Drones has; not now, because the rows didn't change.
- **What is left of a source, and that less than 0.1% doesn't count,** are worked out in the web app, and the legend's 30 minutes repeats `SteadyState.ConfirmedMinutes`. The deep version is the analysis answer saying both; not now, because it changes the API.
- **Every icon is drawn anew after each zoom.** The deep version changes only the groups that merge or come apart; not now, because a world has tens of sources, not thousands.

## Technical choices to overrule

- **A merged icon of unknown rate splits its ring** by how many sources have which stock. The prototype merged only sources with the same ring; the ticket says icons of the same item are one.
- **Unknown supply also gets larger icons for larger amounts,** and the amount when zoomed in, as in the prototype. The ticket names those only for Unused supply.
- **A source that gives several items** shows the one it gives the most of; hovering lists them all.
- **Merged sources that no zoom takes apart,** such as containers on top of each other, are selected one after another by clicking again.
- **Without imported game icons** the initials of the item are shown.
- **Not drawn:** a source whose place isn't known, and one that gives nothing.
- **Icons of different items can still cover each other** when zoomed out: the ticket merges only the same item. Zooming in takes them apart.
- **Two icons merge when the largest icons would overlap,** also when both are small.

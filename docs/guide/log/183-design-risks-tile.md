# Step 183 · The factory page's design risks tile

Ticket #232 of the spec *Pipe design risks: the feed line, heaps and the factory page* (#225). Branch `feat/232-design-risks-tile`, on the integration branch `feat/pipe-design-feed-line-heaps`. Builds on step 180 (#229), the 3D view's *Pipe design* tab.

## What changed

- **A tile "N design risks"** at the end of the factory page's tile row (`FindingsSummary`, new input `designRisks` and output `openDesignRisks`). It counts the design risks whose piece stands in the factory's area, red when there are any, greyed out at 0 (a dashed border, muted text, not a button), so a clean factory reads as clean. The map page passes no count, so its row is unchanged.
- **The same count as the tab**: `AreaPage.designRiskCount` is `risksHere().length`, the very list the *Pipe design* tab is given, so the tile and the tab can't disagree. It stays `null` (no tile) until the design risks, the world map and the factories have loaded, so the tile doesn't flash "0" while the factory's area is still unknown.
- **A click opens the tab**: `FactoryPage.showDesignRisks()` calls `AreaPage.showPipeDesign()` (which asks the sidebar for the `pipe-design` tab, so the key stays in the area page) and scrolls the 3D view into view, where the highlights light up.
- **Page tests** in `e2e/pipe-design-3d.spec.ts`: the existing factory journey asserts the greyed tile at 0 on the recorded answer (Iron Plates has no risk standing in it); a new test answers Development's design risks with the *feed pipe below the input* moved between the Iron Plates smelters (`page.route`), asserts "1 design risk", takes the screenshot `design-risks-tile`, clicks the tile and finds the tab open with that kind's chip.

The area page's change is two members (`designRiskCount`, `showPipeDesign`), kept small because #231 works in the same file.

## Why

The owner wants to see at once, on a factory's page, whether it has design risks, and get to them in one click (#225 stories 37 and 38).

## .NET / Angular points

- **`viewChild(AreaPage)`** (primer, *Frontend*): the factory page holds the embedded 3D view as a signal and reads its `designRiskCount` in the template. Data flows up without an `output()`; in Spring terms the parent keeps a reference to a collaborator and reads its state. `viewChild(AreaPage, { read: ElementRef })` gives the host element for the scroll.
- **`output()` with no type** (`openDesignRisks = output()`) emits `void`: an event with nothing in it, like a Spring `ApplicationEvent` subclass with no fields.

## Technical choices to overrule

- **The tile joins the machines row** (the factory page's only row unless it has generators), not a row of its own: a single card in its own grid row stretches across the page.
- **At 0 the tile isn't clickable**, like every other tile at 0. The tab is still on the sidebar rail.
- **A click also scrolls the 3D view into view** (smooth, to its top), since the highlights only show there; the sidebar alone would open beside a page scrolled to the tables.
- **Greyed out means a dashed border and muted text, not half opacity**: half opacity failed axe's colour contrast in the factory page's sweep (`e2e/sweep.spec.ts`).
- **Red figure when above 0** (`tone: 'bad'`), as the bottlenecks tile.
- **The count includes unconnected networks' risks**, because the tab lists them in 3D too (step 180).
- **The count comes from the area page via `viewChild`**, not from a second filter in the factory page or a service: the factory's area is computed inside the area page from the world map and the factory traces, and the tab's list lives there.
- **The count > 0 case is made in the test** (`page.route`, the recorded feed-pipe risk moved to `x 2522, y -1976, z 41` m, between the Iron Plates smelters): no recorded risk stands in Iron Plates, and the recording stays what the API answers.
- **The e2e ran on a private port** (4332, a throwaway `playwright.private.config.ts`, not committed) while I worked, because other agents' dev servers were serving on 4300 and 4329 and Playwright would reuse another worktree's server.

## Design

- **Owner of the concept**: the count belongs with the tab's list, in `AreaPage` (the design risks standing in the area, `risksStandingIn` in `area-model.ts`). Its interface widens by one read-only signal and one method. `FindingsSummary` owns the tile row and widens by one input and one output, as it did for bottlenecks.
- **Deletion test**: `designRiskCount` removed, the factory page would need its own copy of the factory's area and the risk filter, the second filter the ticket rules out. `showPipeDesign` removed, the factory page would need the sidebar and the tab's key, which belong to the area page.

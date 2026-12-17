# See in 3D for pipe design risks, bottlenecks and loose ends

Ticket #366 of spec #357, placed as the owner decided on the ticket (2026-12-17). On the map, clicking a belt, lift or pipe that is a **bottleneck** or has a **loose end** opens a small popup saying what's wrong, with a *See in 3D* link; the hover tooltips are unchanged. The map's Pipe design tab now has a chosen risk, as the Rail design tab does: clicking a part still focuses the map on it, and also shows its details at the top of the tab with *See in 3D* and *Clear*. The 3D view opens 30 m around the problem at every height, with that pipe design risk chosen in its tab, or that belt, lift or pipe selected in the Info panel, and framed.

## What was built, and how

- **See in 3D** (`web/src/app/world/area/see-in-3d.ts`) grew two problems:
  - `{ snapshot, pipeDesignRisk }`: the area 30 m around the risk's place; the query names it with `pipeDesign=<kind>&piece=<piece>`.
  - `{ snapshot, conveyor }`: the area 30 m around **every point of its curve**, so a long belt is seen whole; the query says `select=<id>`. A conveyor with no curve gets no link.
  - `choiceFrom` reads them back as `{ tab: 'pipe-design', kind, piece }` and `{ tab: 'info', piece }`. The rail choices became their own type, `RailChoice`, which is all Rails in the scene's `choose` takes.
- **Pipe risks on the map** (`pipeRisksOnTheMap`) grew `chosen`, a `linkedSignal` on the listing that lets go of a risk once the list no longer holds it (an unconnected one when the toggle is switched off), and `chosenRisk`: its kind's title, its piece, its machines, its numbers and its *See in 3D* link. The map page only places the details in the tab.
- **The Pipe design tab** (`PipeDesignTab`): a part linked to its place also sets `focused` on a click and is marked `aria-current`; and a kind opens itself when it holds the focused part, so a part chosen from a link is in view in 3D.
- **The map's popup**: `MapPage.troublePopup` builds it for a bottleneck or a loose end only, as a DOM element, with a real `href` and a click that navigates inside the app (primer, *A router link inside a Leaflet popup*). Opening it closes the line's tooltip, so on a touch screen the two don't overlap.
- **The area page** opens the tab the choice names. For a pipe design risk it waits for the risks, picks the one standing in the area with that kind and piece (switching *unconnected* on for one on an unconnected network), and the existing highlight frames it. For a conveyor it waits for the world, selects it, and frames its curve once the area has been framed. The pipe highlight now also waits for the area to be framed first, as the rails did in #365.

## TypeScript / Angular points worth noticing

- No .NET in this step.
- **A router link in a Leaflet popup** and **scroll anchoring** went into the primer (*Frontend*). Without `overflow-anchor: none`, the chosen risk's details appeared above the list and the browser scrolled them straight out of view to keep the clicked part in place.
- `Extract<SeeIn3dChoice, { tab: 'pipe-design' }>` picks one member of a union type by its tag, like pattern matching on a sealed interface's record in Java 21.

## Tests

- `see-in-3d.spec.ts`: the area and choice for a pipe design risk and for a belt, round-tripped through a URL query; the belt's area spans its whole curve with no heights; no link for a conveyor without a curve; no choice from a pipe design risk without its piece.
- `pipe-risks-on-the-map.spec.ts`, *the chosen risk*: what it says and its *See in 3D* link; nothing until chosen; let go of once no longer listed.
- `pipe-design-tab.spec.ts`: *opens the kind of a part focused from outside, such as a See in 3D link*; *chooses a linked part when it is clicked, marked as the current one*.
- `map-page.spec.ts`, *a bottleneck's or loose end's popup, with See in 3D*: a loose end's text and link; a bottleneck's text and the navigation its link makes; no popup on a conveyor that is neither; the tooltip closes when the popup opens.
- **Page test**: `e2e/pipe-design-3d.spec.ts`, *See in 3D on the map opens the area around a chosen pipe design risk…*: on the Development world, from the map's Pipe design tab (the feed pipe below the input) to the 3D tab with the part pressed and lit; then the loose Conveyor Belt Mk.6 clicked on the map, its popup, and the Info panel in 3D. Screenshots `see-in-3d-pipe-design`, `loose-end-popup`, `see-in-3d-loose-end`.
- `e2e/pipe-design.spec.ts`, the first test now also checks the chosen risk's details are in view; its `risk-focus` shot changed (the tab now shows them) and compares the details too.
- **No recorded call was added**: the recordings have no bottleneck, so the bottleneck's popup is covered in Vitest only; the Development world's one loose belt covers the page test.
- **No test moved.**

## Design

- **See in 3D** still hides the margin, the centimetres and the query's names: the map hands it a risk or a conveyor, the area page hands it the query.
- **Pipe risks on the map** owns the chosen risk and what's said about it, as `railsOnTheMap` owns the picks.

## Shortcuts

- **The area page's pipe design state stays in the page** (`riskListing`, `focusedPart`, the framing, and now `choosePipeRisk`). The deep version is a *pipe risks in the scene* module, as Rails in the scene is for the rails.
- **The selected conveyor from a link is handled in the page** (`selectConveyor`), beside the click handling that selects one; the page has no selection module.
- **The popup is built in `MapPage`** (`troublePopup`) beside the tooltip it complements; the conveyor drawing has no module of its own.
- **A thin belt is hard to click on the map**: the canvas renderer hits a line only within half its width (0.75 px for a plain belt), so the popup is easiest to reach on a bottleneck (4 px). The tooltip has the same reach; a wider tolerance would change every tooltip, so it's left for the owner.

## Technical choices to overrule

- **Query names** `pipeDesign` and `piece` for a pipe design risk, `select` for a belt, lift or pipe.
- **The area around a conveyor spans its whole curve** plus 30 m, not 30 m around its middle.
- **A kind opens itself when it holds the focused part**, on the map and in 3D; it closes again when the choice moves to another kind or is cleared.
- **Choosing a part on the map** keeps the existing link to its place (`?focus=`) and chooses it too; *Clear* lets go of the choice, not the focus ring.
- **The popup** is Leaflet's default, as the pipe risk markers' popups are; on a click its link stays inside the app, on ctrl-click it opens a new tab.

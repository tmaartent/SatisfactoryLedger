# Step 168 · Resource nodes only under their own tab

Ticket #205, the first of the spec *The Pipe design tab: design risks on the map* (#204). Branch `feat/205-nodes-under-their-tab`, on the integration branch `feat/pipe-design-tab`.

## What was built

The map shows the markers of the tab that's open, starting with the resource nodes:

- With a snapshot loaded, the resource nodes are on the map under *Resource nodes* and under *Arrangements* (they explain why a proposal places a factory over or near a node, BR-O1), and gone under every other tab, *Info* included, which is where the map opens.
- On the map without a snapshot the nodes are always there: they're all that map has.
- The per-resource hide switches still apply wherever the nodes are drawn.

## How

- `MapPage` gains two computed signals beside its `sidebar` (`SidebarTabs`, the root service the sidebar's tabs register with): **`openTab`**, the key of the sidebar's current tab, and **`showsNodes`**, true without a snapshot or when `openTab` is `nodes` or `arrangements`.
- `drawNodes()` reads `showsNodes()` first and draws nothing when it's false. It already runs from an `effect`, so switching tabs redraws the nodes, with no event handler of its own.
- `openTab` is the one place the map learns which tab is open; the design-risk markers (#208) gate on it the same way.
- Tests in `web/src/app/world/map/map-page.spec.ts`, under *the resource nodes, on the map only under their own tab and under Arrangements*: gone under *Info*; there under *Resource nodes* and gone again under *Unused supply*; there under *Arrangements*; a kind hidden by its switch stays hidden under *Arrangements*. The test of a pin on a node a miner stands on now opens *Resource nodes* first. The tests without a snapshot (pins, hide switches) are unchanged and still pass.

## Technical choices to overrule

- **A folded sidebar still counts its current tab as open.** On a phone or a touch screen the sidebar starts folded, with *Info* current, so the nodes aren't drawn there until *Resource nodes* or *Arrangements* is chosen. Folding the sidebar to see more map keeps that tab's markers: counting a folded sidebar as "no tab" would empty the map exactly when the owner folds it to look.
- **The app-wide *Explanation* tab hides the nodes too,** with a snapshot: it isn't *Resource nodes* or *Arrangements*. Without a snapshot it doesn't matter, the nodes always show.
- **The rule lives in the page, not in `SidebarTabs`:** which tab shows which markers is the map's business; the sidebar only says which tab is current.

## Design

- **The module that owns the concept:** the web map page (`world/map/map-page.ts`). **Its interface doesn't change:** no new input, output or route parameter; `SidebarTabs` is read, not widened.
- **Deletion test:** `openTab` is one line, but deleting it would spread `this.sidebar.current()?.key` over every marker kind that belongs to a tab (the nodes now, the design risks in #208): it earns its place as the single answer. `showsNodes` holds the nodes' rule in one named place; inlined into `drawNodes()` it would hide the rule in drawing code.

## .NET points

No .NET this step; the Angular points, mapped:

| Angular / TypeScript | Java / Spring |
|---|---|
| **A page reads another component's state through a root service's signal:** `inject(SidebarTabs).current()` inside a `computed`, read by the page's `effect`, redraws the map when the sidebar switches tabs. Nobody calls the map; it follows. | A singleton bean holding observable state (a Reactor `Sinks.Many` or an `ApplicationEvent` listener) the map subscribes to; with signals the subscription is implicit in the read. In React: a context value read in a `useEffect`'s dependencies. |
| **`TestBed` gives each test a fresh root injector,** so the root `SidebarTabs` starts again with no tab chosen and the map opens on *Info* in every test. | Spring's `@DirtiesContext` after each test, but free: nothing is cached between tests. |

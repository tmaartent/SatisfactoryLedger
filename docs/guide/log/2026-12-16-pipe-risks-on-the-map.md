# 2026-12-16 · Pipe risks on the map as one module

Slice 5 of the spec *Deepening the rail modules* (#343), ticket #349; card 4's pipe half (#336). Branch `feat/349-pipe-risks-on-the-map`, on the integration branch `feat/343-deepening-rail-modules`. A refactor: nothing visible changes.

## What was built

`pipeRisksOnTheMap` (`web/src/app/world/design-risks/pipe-risks-on-the-map.ts`) owns the pipe design risks on the map, a sibling of `railsOnTheMap` of the same shape that shares no code with it. The map page only places it.

- **It owns** the stored design risks answer (`answer`, with the head-lift reload of the world map), the listing (`listing`: listed and unconnected risks), the unticked kinds, show-unconnected, the risk names (`names`), the marker layer with its popups and its tab key `'pipe-design'`.
- **It takes** the snapshot params and the open tab as functions, the page's world map resource (the head-lift reload reloads it; the names read it) and the building-name function.
- **It gives back** `answer`, `listing`, `names`, `showUnconnected`, `unticked` and `attach(map)`, which adds the marker layer to the map and draws what's already loaded.
- **The map page** lost the two signals, `riskListing`, `onTheMap`, `riskNames`, `designRiskLayer`, `drawDesignRisks` and the three marker constants. It keeps the Pipe design tab's template, which binds to `pipeRisks.…`.

## How

- `pipe-risks-on-the-map.spec.ts` calls the function in `TestBed.runInInjectionContext` with a fake `Api` and a real `resource` for the world map, `attach`es it to a Leaflet map in jsdom and asserts the markers (`.leaflet-marker-pane .design-risk`). Ten tests: the fetch for the snapshot and for another snapshot, the listing and the unconnected count, unconnected risks listed once shown, the names, markers only while the tab is open, marker colour, marker offset, unconnected markers once shown, unticking a kind, the popup.
- **Moved, not layered:** the page spec's *design risks on the map* describe (six tests), *links each risk to its piece* and *follows the snapshot the map shows* went. The page spec keeps one placement test, *lists the snapshot's design risks under their kind*. The links test went with the others: the `partsLinkToPlace` binding is the tab component's own, in `pipe-design-tab.spec.ts`.
- The head-lift reload itself is not in the new spec: it needs the 202 pending answer and `whenAnalysed`'s two-second poll. It stays as it was, in `storedDesignRisks`, which the Area page also uses.

## Design

- **The module that owns the concept:** the pipe risks on the map, in `world/design-risks` beside the list helpers and the tab. A small interface over a resource, a listing, two pieces of tab state and a layer.
- **Deletion test:** delete it and the listing, the ticks, the names and the marker drawing go back into the page: it earns its place.
- **No shared code with `railsOnTheMap`:** each has its own layer, tab key and constants.

## Web points

| Angular / TypeScript | Java / Spring |
|---|---|
| **A resource handed to a function as a collaborator**: the module takes the page's `world` resource to reload and read it (primer). | Injecting a collaborator bean into a constructor. |

## Technical choices to overrule

- **`storedDesignRisks` stays** as its own function and the module calls it, because the Area page uses it too; the ticket's "owns the fetch and the head-lift reload" holds through it. Inlining it would copy it into the module and leave the Area page's copy.
- **Member names:** `answer` (the risks resource), `listing`, `names`, `showUnconnected`, `unticked`.
- **`attach(map)` takes the place of the page's `designRiskLayer.addTo(map)`** (same spot, so the layer order is kept) and draws at once, so the page's own first draw went.
- **The module takes the world map resource**, not just its loaded value, since the head-lift reload reloads it.
- **The page spec's *links each risk to its piece* test was dropped**, not moved: it tested the tab component's input.

## Checks

`check.sh spec` on the module spec (10); `check.sh web` ok (638 tests, lint, typecheck, format); `check.sh e2e` ok (388 passed, 48 skipped).

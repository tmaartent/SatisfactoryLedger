# 2026-12-16 · Rails on the map as one module

Slice 4 of the spec *Deepening the rail modules* (#343), ticket #348; card 4's rail half (#336). Branch `feat/348-rails-on-the-map`, on the integration branch `feat/343-deepening-rail-modules`. A refactor: nothing visible changes.

## What was built

`railsOnTheMap` (`web/src/app/world/rails/rails-on-the-map.ts`) owns the rails on the map. The map page only places it.

- **It owns** both rail answers (`answer` for `GET …/rails`, `designRisks` for `GET …/rail-design-risks`) with their pending state, the signals in error, whether the rail layer shows (`shown`), the chosen train, the two picks (`pickedTrainRisk`, `pickedDesignRisk`), and the `RailLayer` with its three effects: draw, highlight the open tab's pick, fit to the chosen train's route.
- **It takes** the snapshot params, the open tab and the page's sidebar-aware fit (`fitVisible`), each as a function.
- **It gives back** the signals the tabs and the rail toggle bind to, `holdsRails`, `showsPlatforms` (for the building tooltips) and `attach(map)`, which hands the layer its map and draws what's already loaded. Its tab keys, `'rail-design'` and `'trains'`, are its own constants.
- **The map page** lost the two resources, the picks, the rail layer, `drawRails`, `highlightRailRisk`, `fitToChosenTrain`, `shownOfTrainRisk` (moved as it is; #350 removes it) and `CarsApartZoom`. It keeps the rail toggle, the legend's rails key, the tab templates and the building tooltips; the template binds to `rails.…`.

## How

- **Test first** on the new seam: `rails-on-the-map.spec.ts` calls `railsOnTheMap` in `TestBed.runInInjectionContext` with a fake `Api`, a params signal, an open-tab signal and a fit that records its calls, then `attach`es it to a Leaflet map in jsdom (as `area-selection.spec.ts` does). It asserts what lands on the map (`path.track`, `.signal.in-error`, `.picked-risk`, `.picked-risk-place`, `.standing-car`) and the fits asked for. Twelve tests: the tracks drawn, the layer switched off, signals in error, the platforms shown, a snapshot without rails; the Rail design pick highlighted and fitted, taken off under another tab and back under its own, let go of when a new snapshot's risks load; the map fitted to a chosen train's route, a train risk highlighted with its train standing (fitted at the cars-apart zoom), only the open tab's pick highlighted, the train risk pick let go of when another train is chosen.
- Two mutations checked the spec bites (the design pick's source, the cars-apart zoom); both failed tests.
- **Moved, not layered:** the page spec's *takes the highlight off when another tab opens* went (the module spec covers it). The page spec keeps the Rail design tab's placement test (lists the risks and highlights the pick through the page's open tab), the Trains tab's placement test (lists the trains), the rail toggle and rails key tests, and the platform tooltip tests.

## Design

- **The module that owns the concept:** the rails on the map, in `world/rails` beside `RailLayer` and the two tabs. It's deep: a small interface (eight members and `attach`) over two resources, two linked picks and three effects.
- **Interfaces:** `RailLayer` is unchanged. The page's interface to its template changed (`rails.answer`, `rails.designRisks`, `rails.shown`, `rails.chosenTrain`, `rails.pickedTrainRisk`, `rails.pickedDesignRisk`, `rails.holdsRails`).
- **Deletion test:** delete `railsOnTheMap` and its resources, picks and effects go back into the page, mixed with the pipe risks: it earns its place. The `FitVisible` type names the one thing the page lends it.

## Web points

| Angular / TypeScript | Java / Spring |
|---|---|
| **A plain function as a module, called in the injection context** (`rails = railsOnTheMap(…)` in a field initializer): it can `inject(Api)` and create `resource`s and `effect`s that die with the component (primer, *A function that makes a resource and an effect*). | A `@Bean` factory method, which may only run while the context is built. |
| **`TestBed.runInInjectionContext(() => railsOnTheMap(…))`** tests it without a component; its effects are then root effects, and `ApplicationRef.whenStable()` waits for the resources and the effects they set off (primer). | Like testing a Spring bean factory method with an `ApplicationContextRunner` instead of a whole `@SpringBootTest`. |

## Technical choices to overrule

- **Member names:** `answer` and `designRisks` for the two rail answers (so the page reads `rails.answer`, not `rails.rails`), `shown` for whether the rail layer shows, `pickedDesignRisk` for the Rail design pick (was `pickedRailRisk` on the page).
- **The tab keys stay private constants** in the module; the page's templates still spell `appSidebarTab="rail-design"` and `"trains"` themselves, rather than binding to keys the module gives out (that would widen the agreed interface).
- **`attach(map)` draws at once** what's already loaded and highlights the open tab's pick, since the effects ran before the map existed. It's called where the page attached the rail layer, so the draw now comes before the page's `setView` rather than after; Leaflet holds layers added before the first view until the map loads.
- **The Trains tab's two message tests stay on the page** (*no trains run*, *doesn't hold the rails*): they test text in the page's tab template, which the module doesn't render. The ticket asked for one placement test per rail tab; these two are kept as the template's own tests rather than dropped.
- **The rail toggle and rails key tests stay on the page**, renamed *the rail toggle and the rails key*: the page keeps both.

## Checks

`check.sh spec` on the module spec (12) and the map page spec (73); `check.sh web` ok. `check.sh e2e`: every rail, rail design and pipe design page test passed; one failure, `define.spec.ts:74` on the tablet, a 3D page whose WebGL context came back null (`gl.getShaderPrecisionFormat`) in its `beforeEach`. Run alone twelve times (`--repeat-each=12 --workers=6`) it never failed: the machine short of WebGL contexts, not this change, which touches no 3D page.

After merging the integration branch (backend only: cards 1, 2 and 5): `check.sh web` ok, `check.sh e2e` ok (388 passed, 48 skipped).

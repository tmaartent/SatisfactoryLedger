# The 3D view's Info says a building or belt through the same module

Issue #452, card 3 of the architecture review of 2026-12-24 (second half; #451 did the map). Nothing visible changes.

## What was built

- **`buildableText`** (`web/src/app/world/buildable-text.ts`) now also says what only the 3D Info said: a machine's **recipe**, **why** it runs as it does (`limitParts`, with the items for their icons), *Not analysed yet* for a machine before the analysis, what a building **holds** and what is **waiting to leave** it, **every factory** a machine is in and *a machine belongs to one factory at most*. A bottleneck answers its title with its words (`{ title: 'Bottleneck', carries }`).
- **Its interface changed:** `building(piece)` takes the building (`id`, `kind`, `recipe`, its contents) instead of an id, and the names come in as `{ item, recipe }` (the page passes `CatalogNames`). The map passes `{ id, kind }`.
- **`area-page.ts`** lost `selectedFinding`, `selectedRefuelling`, `selectedTruckStation`, `selectedBottleneck`, `selectedPipeFlow`, `selectedOwner(s)` and the helpers `why`, `statusLabel`, `refuelling`, `pipeFlow`, `headLift`. It asks `selectedSays` and `selectedConveyorSays`. `sentence()` writes the module's *carries …* with a capital and a full stop, as the Info did.
- **`area-page.html`** lays out the module's words: labels, lines and items; the icons, links, *Explain why* and *Show on the map* stay its own.
- **Tests:** six new tests in `buildable-text.spec.ts` (recipe, *not analysed yet*, why, no why at full speed, holds / waiting to leave, every factory with the one-factory note); the bottleneck test asserts the title. No test moved: the 3D page has no unit test, and its Playwright tests pass unchanged.

## Framework points

No .NET in this step. `CatalogNames` is passed where the module asks for `{ item(id): string; recipe(id): string }`: TypeScript checks the shape, not the class, so a service fits a small interface without implementing it. In Java the service would have to declare `implements BuildableNames`.

## Design

- **`buildable-text.ts` owns what a pressed building or belt says, on both pages.** It hides the joins by id, which finding a building has, whether a station is a truck station or a drone port, which contents are held or waiting, and every sentence.
- **Deletion test:** without it, the map and the 3D view each join the findings and word them; *carries*, *connected to nothing*, *In the model* and *Bottleneck* would each be written twice again.

## Shortcuts

- **The map's contents still say *In: / Out: / Holds:*,** the 3D view *Holds / Waiting to leave / Holds* through the module. Making them one changes what the map shows; a choice for the owner. Left for #459.
- **The 3D page still joins the findings, owners and bottlenecks for the colours** (`findings`, `owners`, `bottlenecks` fed to `areaInTheScene`), one map each for the whole scene, beside the module's own. The deep version lets `areaInTheScene` ask the module per building. Left for #459, since the ticket is about what the Info says.
- **The map still writes its own limit line** with `limitText`, the 3D view the module's `why`; both come from `limit-text.ts`.

## Technical choices to overrule

- **The finding stays in the answer** for the status's CSS class (`status starved`) and the *Explain why* button, which need the limit.
- **Capital and full stop for *Carries …* are the 3D layout's** (`sentence()`), as #451 said; the map keeps lower case.
- **`kind` decides *Not analysed yet***: only a machine says it, as both pages did.

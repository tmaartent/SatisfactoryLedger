# A risk family's choice and tab, once for both pages (#457)

Ticket #457 of spec #449, card 5 of the architecture review of 2026-12-24. The owner decided on 2026-12-24 that none of the differences between the two pages' risk tabs were meant. Every family's tab is now alike on the map and in 3D. Only *See in 3D* stays on the map.

## What was built

**Which risk is lit.** `risks/risk-choice.ts` gains **`riskOfTheOpenTab`**. Each family hands it its tab, its picked risk, where a risk lies (`placeOf`) and how to take a link (`choose`). It gives back `lit`, which is the open tab's picked risk at its place, or nothing, and `choose`, which sends a *See in 3D* link to the family of the tab the link names. A second family is optional, so it covers a family with design risks only. The rails' `riskChoice` now uses it inside. The vehicles use it through **`vehicles/vehicle-risks.ts`** (`vehicleRisks`: Path design and Vehicles, each risk's place as `{paths, position}`). The pipes use it inside `pipeRiskChoice`, which now has `lit`. As a result, `vehicles-on-the-map.ts` and `area/vehicles-in-the-scene.ts` no longer read the open tab to decide what is lit. They read `lit()`. The 3D page sends a vehicle link through `vehicles.choose`.

**The chosen risk's details** for rails moved into `railRiskChoice`, as `designDetails` and `riskDetails`, so both pages have them. Its view takes the `TrainReport` instead of the trains. The map's rails gain `trainReport` and `trainsFailed` the way the 3D view has them.

**One tab per family**, used by both pages. The page only puts its own sentence in, and `[seeIn3d]="true"` on the map:

| Family | Tab | What it holds |
|---|---|---|
| Trains | `rails/train-risks-tab.ts` | failure, waiting, the chosen train risk's card, *not checked*, the page's *none* text, then the trains list (`TrainsTab`) |
| Rail design | `rails/rail-design-tab.ts` | the shared list (`DesignRisksTab`), the chosen risk's card, *not checked* |
| Path design | `vehicles/path-design-tab.ts` | the shared list with its tick boxes, the chosen risk's card |
| Vehicles | `vehicles/vehicles-tab.ts` | now holds the chosen risk's card itself |
| Pipe design | `design-risks/pipe-risks-tab.ts` | failure, waiting, the pipes' list (`PipeDesignTab`), the chosen pipe risk's card |

`map-page.html` and `area-page.html` hold only a `<section>` per tab, the family's tab, and the page's sentence. The `See in 3D` link under a picked risk in `TrainsTab`, `DesignRisksTab` and `VehiclesTab` is gone. It is now on the card, and only where the page asks for it. `ChosenRisk` draws its own frame (the line under it), which the map used to add with a page class.

Files: `risks/risk-choice.ts`, `risks/chosen-risk.ts`, `risks/design-risks-tab.ts`/`.html`/`.scss`, `rails/rail-risk-choice.ts`, `rails/rails-on-the-map.ts`, `rails/rail-design-tab.ts` (new), `rails/train-risks-tab.ts` (new), `rails/trains-tab.ts`/`.html`/`.scss`, `vehicles/vehicle-risks.ts` (new), `vehicles/path-design-tab.ts` (new), `vehicles/vehicles-tab.ts`/`.html`/`.scss`, `vehicles/vehicles-on-the-map.ts` (the risk choice only: #453 is changing its fitting), `design-risks/pipe-risk-choice.ts`, `design-risks/pipe-risks-tab.ts` (new), `design-risks/pipe-risks-on-the-map.ts`, `area/pipe-risks-in-the-scene.ts`, `area/rails-in-the-scene.ts`, `area/vehicles-in-the-scene.ts`, `area/area-page.ts`/`.html`, `map/map-page.ts`/`.html`/`.scss`.

## The differences that went

**On the map:**
- **Rail design** shows the chosen risk's card, with *See in 3D* on it. *See in 3D* is no longer under the picked risk in the list. When the snapshot's rail design risks weren't checked, it says why in place of the page's sentence.
- **Trains** shows the chosen train risk's card, with *See in 3D* on it rather than under the risk. When the train risks weren't checked, it says so above the trains. For a snapshot from before rails were read, that gives *The train risks weren't checked: The snapshot doesn't hold the rails: import the save again to check this.* instead of *This snapshot doesn't hold the rails.* A failure now reads *The trains' routes and risks couldn't be worked out: …* instead of *The rails couldn't be worked out: …*. *No trains run in this snapshot.* now sits inside the tab, above an empty list that is no longer drawn.
- **Vehicles**: *See in 3D* moved from under the picked risk onto its card.

**In 3D:**
- **Pipe design** shows the chosen pipe risk's card, and its waiting and failure lines look as they do on the map.
- **Path design** has its tick boxes per kind.
- **Vehicles** no longer shows a *See in 3D* link under the picked risk. It used to, linking to the view already open.
- **Trains, Vehicles, Path design and Rail design** are no longer in the page's `.panel`, whose padding came on top of the tab's own. They now sit in the sidebar the way they do on the map.
- An empty trains list isn't drawn as an empty box.

**Kept on purpose:** *See in 3D* (map only). The page's own first sentence and *none* text, which name the map or "here". The pipe parts that link to their place on the map (`partsLinkToPlace`): that is how the map shows a pipe part's place, while 3D lights it.

## .NET points worth noticing

None: this step is web only.

## Design

- **The module that owns which risk is lit** is `risks/risk-choice.ts`. Its interface grows by `riskOfTheOpenTab` and `RiskOfTheOpenTab`. It hides the open-tab rule and where a link's request goes. `riskChoice`'s interface doesn't change.
- **Rails' choice** (`railRiskChoice`) now also gives the chosen risks' details. The 3D view's `chosenDesignRisk` and `chosenTrainRisk` are gone.
- **Each family's tab** is a component that takes the family's choice, so a page doesn't lay out a tab's inside.
- **Deletion test:** delete `riskOfTheOpenTab` and the open-tab rule is written again in each vehicle module and in the pipes (it was twice for vehicles). Delete `vehicleRisks` and both vehicle pages wire the two families into it themselves. Delete one of the new tab components and both pages lay out that tab, which is the difference the owner didn't want. Each earns its place.

## Shortcuts

- **The vehicles still build their two choices apart.** `vehicleChoice` and `pathDesignChoice` are made by each page module, and `vehicleRisks` joins them. The deep version is one vehicle risk choice made like `railRiskChoice`, with both families inside it. That was left because `vehicleChoice` holds much more than the risk (listing, route, standing) and both page modules make it with page-specific inputs. Carded for #459.
- **Which pipe and path design risks are drawn while their tab is open** (all listed risks as markers or highlights) is still read from the open tab in `pipe-risks-on-the-map.ts`, `area/pipe-risks-in-the-scene.ts` and `vehicles-on-the-map.ts`. This is what is shown, not the lit risk. The deep version is a `shown while its tab is open` beside `lit` in `riskOfTheOpenTab`. Carded for #459.
- **The card is at the top of a long tab**, so after picking a risk far down the list it is out of view. This was already so in 3D and now holds on the map too. Scrolling the card into view, or showing it beside the picked risk, is a layout choice for the owner. Carded for #459.

## Tests

- **New:** `risks/risk-choice.spec.ts` *the risk of the open tab, for families chosen apart* (3 tests); `vehicles/vehicle-risks.spec.ts` (4); `rails/rail-design-tab.spec.ts` (4); `rails/train-risks-tab.spec.ts` (3); `vehicles/path-design-tab.spec.ts` (2); `design-risks/pipe-risks-tab.spec.ts` (4); `design-risks/pipe-risk-choice.spec.ts` *the picked risk › is lit while the Pipe design tab is open*.
- **Moved:**
  - `rails/trains-tab.spec.ts` *offers a See in 3D link under the picked risk when the page gives one* → `rails/train-risks-tab.spec.ts` *offers See in 3D on the card only where the page asks for it*
  - `rails/rail-design.spec.ts` *offers a See in 3D link under the picked risk when the page gives one* → `rails/rail-design-tab.spec.ts` *offers See in 3D on the card only where the page asks for it*
  - `vehicles/vehicles-tab.spec.ts` *links to 3D from the chosen risk only* → *shows the picked risk's card above the vehicles, with See in 3D only where the page asks for it*, in the same file
  - `map/map-page.spec.ts` *the Trains tab › says a snapshot imported before rails were read doesn't hold the rails* → `rails/train-risks-tab.spec.ts` *says why the train risks weren't checked, and what the page says when no train is listed*
- **Changed in place:** `area/rails-in-the-scene.spec.ts` *says the chosen risk's order, title, summary and place, …* and *says the chosen train risk's order, …* now read `rails.choice.designDetails()` and `rails.choice.riskDetails()`. `rails/rail-risk-choice.spec.ts` builds its choice from a `TrainReport`.
- **Journeys (page-evidence):**
  - `e2e/rail-design.spec.ts`: the chosen risk's card with *See in 3D*, the only such link in the tab. New shot `rail-design-chosen-risk`.
  - `e2e/rails.spec.ts`: the chosen train risk's card with *See in 3D*. New shot `train-risk-card`. The tab's texts for a snapshot without rails and for a failure are updated as listed above.
  - `e2e/vehicle-paths-3d.spec.ts`: Path design in 3D has its tick box ticked and no *See in 3D*. Shot `path-design-risk-in-3d` kept, now also compared on the tab.
  - `e2e/pipe-design-3d.spec.ts`: the chosen pipe risk's card in 3D without *See in 3D*. Shot `risk-framed-in-3d` kept, now also compared on the tab.

## Technical choices to overrule

- **`riskOfTheOpenTab` takes families that are already chosen** (their `picked` and `choose`) instead of making them, so the vehicles' and pipes' own choices stay as they are. `riskChoice` keeps making the rails' two.
- **The 3D view's factory mode** reaches `vehicleRisks` as "no tab open", as it used to through `factoryView()` checks.
- **The card is the one place for *See in 3D*** on every tab. The links under a picked risk were removed rather than kept beside it.
- **A tab component per family takes the family's choice as one input**, plus its report and failure for the rails, whose choice doesn't hold them.
- **The trains' *not checked* line** wins over *This snapshot doesn't hold the rails.* on both pages, because it also says to import the save again.
- **The page's sentence comes in by content projection** (`<ng-content />`) in place of the card, as `DesignRisksTab` already did.

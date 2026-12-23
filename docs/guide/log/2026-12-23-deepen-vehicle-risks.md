# 2026-12-23 · Deepening what the vehicle risks touched

Ticket #425, the last of spec #403. It starts from the *Shortcuts* in the spec's step logs, checks each against the code, and does or cards it. Apart from one fix, the pages look and behave as before.

## What was built

**A fix, in its own commit** (`fix(web): pressing a lit rail risk picks the track below it`): in the 3D view, pressing the yellow tracks of a chosen rail risk threw a `TypeError`. Now the press goes through to the track below, as it already did for a vehicle risk.

In `web/src/app/world/`:

- **`area/lit-risk-in-the-scene.ts`**, `litRiskInTheScene({ risk, area })`: draws a chosen risk in 3D, for rails and vehicles. It takes the lines, the place and any pieces of the family's own (a lit signal, a standing train). `area/route-drawing.ts` draws the dashed routes for both, and `area/standing-train-in-the-scene.ts` holds the train.
- **`area/see-in-3d.ts`**: one table of the risk families, read by both `linkTo` and `choiceFrom`. The addresses stay the same.
- **`risks/chosen-risk.ts`**, `<app-chosen-risk>`: the details, *See in 3D* and *Clear* of a chosen risk. The map and area pages held six copies.
- **`risks/kinds-not-checked.ts`**, `<app-kinds-not-checked>`: names each kind that wasn't checked, or not in full, with the reason. The Vehicles and Trains tabs use it, on the map and in 3D.
- **`risks/design-risks-tab.*`**: the design tab says itself that the risks are being worked out or couldn't be, and shows a kind's own reason beside its count.

In `src/Modules/World/SatisfactoryLedger.World.Results/`:

- **`RiskReports.cs`**, `WithRisksOf`: puts the risks of one kind, or the reason they weren't checked, into a stored report. `VehiclePathResults.WithFuelStops` only says which fuel stops can't keep up.

**Tests.** The new modules have their own specs: `lit-risk-in-the-scene`, `chosen-risk`, `kinds-not-checked` and `design-risks-tab`. "Names the kinds that were not checked, or not in full, with the reason" moved from `vehicles-on-the-map.spec.ts` to `kinds-not-checked.spec.ts`. `e2e/vehicle-paths-3d.spec.ts` now checks that the 3D view's Vehicles tab gives a kind's reason. `WithRisksOf` is covered through the existing fuel stop tests.

## Points worth noticing

- **A generic method on a generic record.** `WithRisksOf<TKind, TOrder, TRisk>` works on every risk report, and the compiler infers all three types from the arguments. As in Java, but the kind is compared with `Equals`: C# has no `==` for a type parameter that is only known to be an enum. See the primer.
- **A component's required input** (`input.required<string>()`) is checked when the template is compiled. In Spring terms: a constructor argument instead of a setter somebody can forget.
- **A table instead of an `if` per family**: each row holds a function that narrows the union type (`'trainRisk' in problem`), so no cast is needed. In Java this would be a `switch` over a sealed interface.

## Design

- **A lit risk in 3D** is owned by `litRiskInTheScene`. It hides the ribbon, the ring, the bounds, redrawing and disposing. Deletion test: all of that comes back in the rails and in the vehicles.
- **A chosen risk's section** is owned by `ChosenRisk`. Deletion test: six copies of the markup come back on two pages.
- **Why a kind wasn't checked** is owned by `KindsNotChecked` for a list without a row per kind, and by `DesignRisksTab` where each kind has its row.
- **The design tab's interface grew by `failed`** and takes a report that may be missing; in return both pages lost their own waiting and failed texts. `RailsOnTheMap` gives a `designReport` instead of the resource behind it.
- **A stored risk report** is owned by `RiskReports`, which now also hides the order and the count when one kind is filled in later.

## The spec's shortcuts

**Done here**

- `see-in-3d.ts` knows the rails only (*one risk choice*): one table of families.
- The chosen risk's card is written in the pages (*Path design tab*, *vehicle risks*): `ChosenRisk`.
- The tab markup is on both pages (*path design risks in 3D*, *vehicle risks in 3D*): `ChosenRisk`, and `DesignRisksTab` with its waiting and failed states. The tabs' own frame stays in the pages.
- Only the Vehicles tab shows a reason per kind (*vehicles that wait*): `KindsNotChecked` and `DesignRisksTab`.
- `RiskDrawing` and the rails' drawing are alike (*path design risks in 3D*, *vehicle risks in 3D*): `litRiskInTheScene`.

**Already settled by a later ticket**

- `Checked`'s `notChecked` without a caller, and the HTTP kind without a reason (*one risk report*).
- `rails/place.ts`, and what the vehicles still needed from the shared modules (*one risk choice*).
- No *See in 3D* on a path design risk (*Path design tab*).
- The chosen risk outside `riskChoice`, and 3D risks that can't be clicked (*vehicle risks*).
- `vehicleChoice`'s own way of choosing (*path design risks in 3D*).
- The generic card with one kind of details (*one layer module*).

**Left to #428**

- The pipes' own choice and listing (*one risk choice*), and with them the pipes' own chosen risk section.
- One risk layer for the map (*Path design tab*, *vehicle risks*).
- The pipe risks taking `defining` (*one layer module*).

**Carded**, below.

## Shortcuts

Each is a card for the next architecture review.

- **The page doesn't ask again after `/vehicles` answered** (from *fuel stop can't keep up*). A page opened during the flow analysis says *still being worked out* until it is reloaded. The answer only has a text as the reason, so the page can't tell waiting from any other reason. The deep version: the answer says which kinds still wait, the loader keeps asking, and the chosen vehicle and risk survive the new answer. Not now, because it changes the API and what the owner sees. Done in [the review's findings](2026-12-23-vehicle-risks-review-findings.md).
- **Whatever is on the fuel input's line counts as fuel** (from *no fuel on the route*). The deep version is a list in the Catalog of what a vehicle burns. Not now, because it's new Catalog data.
- **The solver's figure for what a fuel stop can get** (from *fuel stop can't keep up*). Not now, because each part changes what the flow analysis works out. [The review's findings](2026-12-23-vehicle-risks-review-findings.md) did the first and the last, and made the figure say why it is unreliable for the two between:
  - The spare pass is switched by a field; the deep version takes its way of offering as a parameter.
  - A plain splitter with mixed items divides the offer by the mixture.
  - A source behind belts of unknown speed offers no more than the burn reading.
  - A part of the flow that didn't settle gives its figure without saying it is approximate.
- **Buildings and belts keep their own framing and clipping** (from *one layer module*), decided in #426: they set the clips and carry the factory selection.

## Technical choices to overrule

- **A lit risk lets the press through** instead of picking the risk again.
- **The rails and vehicles keep their own module**, and share only the drawing of what is lit. Their choices, cards and routes differ.
- **A standing train and a signal are pieces the rails hand over**, so the shared drawing knows no trains.
- **The Trains tab can show a reason per kind**, though no train risk has one today. It shows none when the whole report wasn't checked, so the reason isn't said twice.
- **An area without vehicles shows no reasons**, as before: its tab only says that no vehicle's route passes through.
- **A train risk without tracks or a place still draws its routes** in 3D. Before, nothing was drawn. I didn't check whether such a risk occurs.
- **The label of a standing train is disposed** when the 3D view is left; it stayed in memory before.
- **The design tab looks up its panel** (`:host-context(.panel)`) to keep the spacing it had on each page.

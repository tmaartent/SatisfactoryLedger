# 2026-12-23 · One risk choice and design listing on the web

Ticket #417 of spec #403. The Rail design tab, its listing and the rails' risk choice no longer know they're about rails, so the Path design tab (#418) and the vehicles' risks (#419) can use them. Nothing visible changes.

## What was built

`web/src/app/world/risks/` is the new home, with nothing of the rails in it:

- **`risk-choice.ts`**, `riskChoice(view)`: which risk is chosen, what is lit and the *See in 3D* links, for a design tab and a tab whose risks hang under one chosen thing (a train now, a vehicle later).
- **`design-listing.ts`**: the listed risks, the unused count, the kinds under their orders, and a risk's texts for the 3D card.
- **`design-risks-tab.ts`**: the tab itself, was `rail-design-tab.ts`. It takes a `family`.
- **`risk-kind.ts`**: was `rails/rail-kind.ts`.

What is the rails' own stays in `rails/`:

- **`rail-design.ts`**: the rails' `DesignRiskFamily`: order titles, colours, the tab's two sentences, how a place reads and which trains it concerns.
- **`rail-risk-choice.ts`**: the two tab keys, what a rail risk lights (tracks, signals, a standing train) and its links.

Tests: `risk-choice.spec.ts` and `design-listing.spec.ts` use a made-up family of trucks and paths, so they hold for any. They replace the rail specs of the same behaviour; `rail-risk-choice.spec.ts` keeps what rails light and link to. `rail-design.spec.ts` is the old tab spec, its expectations unchanged.

## Points worth noticing

This step has no .NET. In TypeScript and Angular, seen from Java:

- **A generic component gets its type arguments from the template.** `<app-design-risks-tab [family]="railDesign" [report]="…">` makes `R` and `Order` the rails' types, so binding a vehicle report beside the rails' family doesn't compile. Nothing names the types, as with Java's diamond. In a spec there is no template, so they're written out: `createComponent(DesignRisksTab<RailDesignRiskResponse, RailDesignRiskOrder>)`.
- **The API's types satisfy `DesignRisk` without saying so.** `RailDesignRiskResponse` is generated and declares no interface; having the members is enough. In Java the generated class would need `implements`, or an adapter.
- **`Record<R['kind'], string>`** is a map that must hold every kind: a new kind in the API stops the build until it has a colour. The nearest in Java is an exhaustive `switch` over an enum.

## Design

- `riskChoice` owns the concept. It hides letting go (another report, another train, hiding the unused), holding a link's choice until its answer has loaded, and turning the unused toggle on for it.
- Its callers give, per tab, where the risks come from, what one lights and its link.
- Deletion test: without it, the vehicles would repeat the held choice and the letting go, the part with the most cases.

## Shortcuts

- **`area/see-in-3d.ts` still knows the rails only.** `linkTo` and `choiceFrom` write and read the rails' URL parameters. The deep version lets a family give its parameter names; #423 brings the second family and shows what differs.
- **The pipes keep their own choice and listing** until #428.
- **`rails/place.ts` stays with the rails**, since its sentence for an unknown place is about tracks. #418 sees whether the vehicles need the same words.
- **What the vehicles still need from these modules**, left until a vehicle ticket shows its shape:
  - #418: tick boxes per kind, its own wording for the unused toggle (the template says "Show N more …"), and a design tab without a second tab, since `riskChoice` asks for both.
  - #419: `vehicles/vehicle-choice.ts` already holds the chosen vehicle, and `riskChoice` makes a `chosen` of its own. One has to give way.

## Technical choices to overrule

- **The choice's members are neutral:** `chosen` and `pickedRisk`, were `chosenTrain` and `pickedTrainRisk`. The URL still says `train`.
- **The tab component is shared too**, which the ticket doesn't ask for in so many words: its template was the listing's only reader.
- **The CSS class `.trains` in the tab is now `.concerns`**, so two locators in `web/e2e/rail-design.spec.ts` changed with it. What they expect did not.
- **No tick boxes per kind.** The ticket mentions them, but the Rail design tab only has the toggle for the unused, and this step changes nothing visible.

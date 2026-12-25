# 2026-12-25 · A risk family without a design tab or See in 3D

Ticket #476 of spec #473. The drones will have no design risks and nothing in the 3D view. The shared risk choice now takes such a family. Nothing visible changes, and the rails and vehicles are set up as before.

## What was built

- **`web/src/app/world/risks/risk-choice.ts`**: `riskChoice(view)` may be called without `design`. The family then gives no *See in 3D* link either, and gets back `chosen`, `pickedRisk`, `lit` and `choose`, and nothing else (`RiskChoiceWithoutDesign`).
- `riskOfTheOpenTab` in the same file takes a view without `design` too.
- **`risk-choice.spec.ts`**: a made-up family with a drone and a port without a flight as rows. Choosing a row, picking a risk, letting go of both, and a choice that waits for the list.

A row was already any id with risks under it, so a port without a flight needed no change.

## Points worth noticing

This step has no .NET. In TypeScript, seen from Java:

- **Overloads share one body.** `riskChoice` has two signatures and one implementation, which tells them apart at run time by `if (!design)`. In Java each overload has a body of its own. Callers see only the two signatures.
- **`never` as a type argument removes a member of a union.** `RiskChoice<never, never, Tab, …>` is the choice with no design risks: `never | Tab` is just `Tab`. Java has no type without values to pass here.

## Design

- The risk choice owns the concept. Its interface grows by one signature. It hides that the design half is missing.
- A page of such a family can't ask for a design risk or a link: the members aren't in its type, so it has no empty tab or missing link to work around. `ChosenRisk` already shows no button when it gets no link.
- Deletion test: without the second signature, the drones would hand in an empty design report, a tab that doesn't exist and a link that is always null, and each caller would have to know to ignore them.

## Shortcuts

- **No caller in production yet.** Only the spec uses a family without design risks, until the Drones tab gets its risks (#479).

## Technical choices to overrule

- **No design tab and no *See in 3D* go together.** Leaving out `design` leaves out the link as well. A family with only one of the two doesn't exist, and would need a third signature.
- **A narrower type instead of empty values.** The other way is one signature whose design members are always empty and whose link is always null; that is less code here and more to ignore in the pages.

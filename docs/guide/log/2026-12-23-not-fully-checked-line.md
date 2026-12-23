# 2026-12-23 · One line for what wasn't fully checked

The owner found the text on *fuel stop can't keep up* at the top of the Vehicles tab confusing: a paragraph of station names under the bold title of a risk, which read as if the risk was found.

## What was built

- **One closed line** above the vehicles, and above the trains: "Not fully checked: Fuel stop can't keep up". It opens to each kind of risk with its reasons (`web/src/app/world/risks/kinds-not-checked.ts`).
- **A line per reason.** The reasons were joined with a space, now with a line break (`VehicleRiskKinds`, `VehiclePathResults`), and the page splits them there.
- **`VehiclePathsResult` is version 8**, since the stored result holds that text: the vehicles are worked out again at the next start. No save has to be imported again.

## Points worth noticing

- **`string.Join('\n', reasons)`** has an overload for a `char` separator. Java's `String.join` takes only a `CharSequence`.

## Design

`KindsNotChecked` owns how this is shown; its interface stays the list of kinds, so neither tab changed.

## Shortcuts

- **The reasons are one text with line breaks.** The deep version is a list of reasons, each with its stations, in the contract, so the page could link each station to its place. It changes the shared risk report of rails and vehicles; #428 brings the pipes to that report first.

## Technical choices to overrule

- **Closed at first**, also while the flow analysis is still being worked out.
- **"Not fully checked"** also for a kind that wasn't checked at all; the reason inside says which.

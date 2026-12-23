# 2026-12-23 · One risk report for rails and vehicles

Ticket #416 of spec #403. The rails' risk report is now anyone's: neutral names, a home of its own, and a kind can say why it alone wasn't checked. Nothing visible changes: the rails' answers and stored results are the same.

## What was built

- **`World.Domain/Risks/`** holds `RiskReport`, `IRisk`, `RiskKindRow`, `RiskKindCount` and `RiskKindRanking`, moved from `Rails/` where each was called `RailRisk…`.
- **`World.Contracts/Risks/`** holds the stored shapes, `RiskReportResult` and `RiskKindDocument`. `RailsResult` stays at version 4.
- **`RiskReports.DocumentOf`** in `World.Results` turns a report into its stored document. It was a private method of `RailResults`.
- **A reason per kind.** `Checked` takes `notChecked`, a reason for each kind that couldn't be checked. Such a kind is counted 0 and carries its reason; the others show their counts. The reason for the whole report stays for when nothing could be checked. #422 is the first to need the new one.

Tests: `RiskKindRankingTests` (one kind not checked, the others counted) and `RiskReportsTests` (the reason is stored for that kind only; a kind stored without one still reads). Both use a made-up family of kinds, so they hold for any.

## .NET points worth noticing

- **An optional record parameter is an optional JSON property.** `string? NotCheckedBecause = null` at the end of a positional record lets `System.Text.Json` read a document that lacks it: the constructor's default fills in. Jackson does the same for a Java record with a missing nullable component, without a default in the code, since Java has no default parameters.
- **`WhenWritingNull` keeps old documents as they were.** The serializer leaves a null out, like `@JsonInclude(NON_NULL)`, so the rails' stored JSON doesn't gain a property.

## Design

- The risk report owns the kind order, the ranking, the counts and now which kinds weren't checked. The finders pass risks and reasons; they never build a count.
- The interface grew by one optional argument on `Checked` and one optional field on the kind count and the stored kind.
- Deletion test: without `RiskKindRanking`, the vehicles would write the ranking, the counts and the not-checked rows a second time.

## Shortcuts

- **`Checked`'s `notChecked` has no caller in `src/` yet.** The ticket asks for it ahead of #422.
- **The HTTP answer's kind is still `RailRiskKindResponse`, without a reason per kind.** Renaming it changes the OpenAPI document and the generated web models, and this ticket keeps the rails' answers as they are. The first vehicle answer needs a neutral one.

## Technical choices to overrule

- **The names drop the family** (`RiskReport`, not `TransportRiskReport`). The pipes' `DesignRiskReport` stays apart until #428.
- **Reasons come as a dictionary from kind to reason**, so a kind can't have two.
- **A risk of a kind passed as not checked isn't refused**: it would be listed and counted beside the reason. A finder that gives a reason doesn't look for the kind.

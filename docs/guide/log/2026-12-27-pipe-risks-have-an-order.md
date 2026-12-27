# Pipe risk kinds have an order, like the other five families (#521, spec #516)

**Kind:** feature

Card 9 of the architecture review of 2026-12-27, apart from the shared tab (#522).

## What was built

**The order.** Each of the 16 kinds of pipe risk has BR-A24's order: *stops the flow*, *can stop a machine later*, *works badly*, *needless*. Kinds and risks are listed in that order, whether or not a kind has risks or was checked. When a risk is found doesn't change.

- **Domain:** `Pipes/DesignRiskKinds.cs` gives each kind the shared `RiskKindRow` (title, summary, source, order, address), and has a `Ranking` as the other families do. `FactsNeededBy` says which facts a kind needs; that and the reasons stay the pipes' own. `DesignRiskKindRow` is gone, and so is `DeclaredRiskOrder`, the ranking only the pipes used: its count moved into `RiskKindRanking`.
- **Stored result:** `PipeResult.DesignRisks` is the shared `RiskReportResult`, made by `RiskReports.DocumentOf`. Its version goes from 3 to 4, so every snapshot's pipes are worked out again at the next start. `DesignRiskKindDocument` is gone.
- **`/design-risks`:** a kind is the shared `RiskKindResponse`: `source`, `sourceUrl` and `order` in place of `pages`; no `checked`, since a kind without a reason was checked. A risk says `unused` in place of `unconnected`.
- **MCP server:** `list_design_risks` and `get_design_risks_summary` give the pipe risks' order, the worst first. A risk's `where` says *unconnected* ("Fluid Buffer, on an unconnected pipe network with no machines"), also for a network that has only stations on it, which it didn't before. The tools' descriptions say it too.
- **Pipe design tab:** the kinds stay in World's order. Until now it put those with risks first and those not checked last.

ADR-0029 is amended: a pipe risk has an order.

**The recorded answers** (`web/e2e/fixtures/api.json`) were converted by a script: only the four `/design-risks` answers changed, each with the same number of risks as before.

## .NET points

- **Static initialisers run from top to bottom.** `Ranking { get; } = new(Of)` calls `Of` for every kind, which uses the static `PipelineManual`; that field has to stand above it (primer, *.NET basics*).
- **An enum's order is its number.** `RiskKindRanking` sorts by order and then by the kind itself, which compares the enum's values, as Java's `Enum.compareTo` compares ordinals. So the kinds are declared in BR-A24's order. The JSON has their names, so moving them breaks no stored answer.
- **A pattern with `or`** (`A or B => …`) in `FactsNeededBy` is Java's `case A, B ->`. C#'s `switch` expression only warns about an enum value it misses, so it keeps a last arm that throws.

## Design

- **The shared risk family owns what a risk kind is.** The pipes had a second shape for it from the domain to the MCP server; that is gone, and no interface got wider for it.
- **`RiskKindRanking` got deeper:** it hides the counting that another class did for it.
- **`DesignRisks.Find` keeps its interface.** The rules' tests are unchanged, apart from the kinds' rows and order.

## Shortcuts

- **The domain's `DesignRisk` still says `Unconnected`,** and the stored result `Unused`: `PipeResults` turns one into the other. *Unconnected* is the domain's word for a pipe network, and the rules' tests use it.
- **The Pipe design tab is still the pipes' own,** without headings, and a picked risk's card still has no summary and no order: #522.

## Technical choices to overrule

- **The source is "Pipeline Manual, p. 5",** with the wiki's PDF from `docs/domain/possible-enhancements.md` as its address. The tab shows the text, not yet a link.
- **`/design-risks` has no `notCheckedBecause` for the whole answer,** as the rail and vehicle path answers have: the pipes only have reasons per kind, so it would always be `null`. The stored report does have the field, since its shape is shared.
- **The order's names in the code:** `stopsTheFlow`, `canStopAMachineLater`, `worksBadly`, `needless`.
- **The risks of one kind stay in the order they are found,** network by network, with no order of their own.
- **The MCP server keeps `unused: true` and `unusedLeftOut`** as its field names for every family, and says *unconnected* in words.

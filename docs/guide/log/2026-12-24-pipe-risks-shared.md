# Pipe risks use the shared risk report and choice (#428)

Ticket #428 of spec #449, card 6 of the architecture review of 2026-12-22. The design-risks answer stays the same, and so does the order of its risks and kinds. `PipeResult.CurrentVersion` stays as it was.

## What was built

**Domain.** `DesignRisks.Find` now returns the shared `RiskReport<DesignRiskKind, DesignRisk>` instead of `DesignRiskReport`, which is deleted. Each kind is a `RiskKindCount` holding its count and its own *not checked because*: the missing facts are put into words (`DesignRiskKinds.NotCheckedBecause`) where they are found, in the domain. `DesignRisk` implements `IRisk<DesignRiskKind>`. The mapper `PipeResults` now only copies: each `RiskKindCount` becomes a `DesignRiskKindDocument`, with `Checked` meaning "it has no reason it wasn't checked". It no longer counts risks or words reasons.

**How the pipes keep their own order.** The shared `RiskKindRanking.Checked` sorts risks by kind rank and kinds by `RiskKindRow.Order`. Pipes have no rank, and the ranking would change the answer's order. So `DesignRisks.Find` builds the `RiskReport` itself, without a ranking: the kinds in the order `DesignRiskKind` declares them (the order the answer has always had), and the risks in the order they are found (network by network, then part, secondary output and pump risks). Two new domain tests pin this down. One uses a liquid line whose needless pump is found before a gas line's buffer, although *buffer on a gas line* comes first in the enum.

**Web.** A new module, **`design-risks/pipe-risk-choice.ts`** (`pipeRiskChoice`), is the one choice of a pipe design risk. The map and the 3D view both use it. It wraps the shared `designRiskChoice` (`risks/risk-choice.ts`) and adds what is the pipes' own: the stored answer, the listing for the tab (listed risks plus the unconnected count), the names of pieces and buildings, and the chosen risk's details for the map's card (title, piece, machines, numbers and *See in 3D*). The 3D view passes `kept` to keep only the risks standing in its area. The chosen risk now has one name on both pages, `picked`, the shared choice's name. The tab's model `focused` is renamed `picked` too.

- `design-risks/pipe-risks-on-the-map.ts` keeps only the markers. It draws `choice.shown()` while the tab is open and exposes `choice`.
- `area/pipe-risks-in-the-scene.ts` keeps only the highlights, the framing and the count. It lights `choice.shown()` and turns a *See in 3D* link's `{kind, piece}` into the shared `{kind, sitsAt}`.
- `design-risks/design-risk-list.ts` gains `PipeRisk` (the wire's `DesignRiskResponse` plus the shared `sitsAt` and `unused`) and `pipeRisksOf`, which copies `piece` into `sitsAt` and `unconnected` into `unused`.

Files: `World.Domain/Pipes/DesignRisk.cs`, `DesignRisks.cs`, `DesignRiskReport.cs` (deleted), `World.Results/PipeResults.cs`; `web/src/app/world/design-risks/pipe-risk-choice.ts` (new), `pipe-risks-on-the-map.ts`, `design-risk-list.ts`, `pipe-design-tab.ts`/`.html`, `area/pipe-risks-in-the-scene.ts`, `area/design-risk-highlights.ts` (takes a `readonly` list), `map/map-page.html`, `area/area-page.html`.

## .NET points worth noticing

- **A positional record implements an interface through its parameters**: `record DesignRisk(DesignRiskKind Kind, …) : IRisk<DesignRiskKind>` needs no body, just like a Java record whose accessor `kind()` implements an interface method. Added to the primer.
- **`CountBy(...).ToDictionary()`** (.NET 9) counts the risks per kind in one pass. It is Java's `Collectors.groupingBy(kind, counting())`.

## Design

- **The module that owns a risk report** is `World.Domain/Risks` (`RiskReport`, `RiskKindCount`). Its interface doesn't change. Pipes are its third family, beside rails and vehicles. It hides how a kind's count and reason are kept from `PipeResults`.
- **The module that owns the choice of a design risk** is `risks/risk-choice.ts` (`designRiskChoice`). Its interface doesn't change. `pipeRiskChoice` is the pipes' adapter over it, like `pathDesignChoice` is for vehicles.
- **Deletion test:** delete `pipeRiskChoice` and both pages would each rebuild the stored answer, the listing, the names and the shared choice, which is the duplication the card removes. It earns its place. `PipeRisk`/`pipeRisksOf` is the one place the pipes' wire names meet the shared ones.
- **What stays the pipes' own**, as the ticket asks: the risk record (piece, machines, unconnected), the list in `kindGroups` (found kinds, then none, then not checked, without the rails' headings), and the tick boxes per kind in `PipeDesignTab`.

## Shortcuts

- **The pipes build their kind counts beside the ranking** (`DesignRisks.Find`), with the same count-per-kind as `RiskKindRanking.Checked`. The deep version is one way to make a report "in the order declared, risks as found" in `World.Domain/Risks`, which both would use. It was left because the pipes are the only family without a rank. Carded for #459.
- **The map's chosen pipe risk card is still written inline in `map/map-page.html`**, and the 3D view has none. The rails and vehicles use `risks/chosen-risk.ts`. This belongs to card 5 (#457, a risk family's choice and tab, once for both pages), which comes after this ticket.
- **`PipeRisk` copies two fields onto each wire risk** to speak the shared choice's names (`sitsAt`, `unused`). The deep version is a wire record that already uses those names, but that would change the answer, and the ticket keeps it.

## Tests

- **Domain:** the `DesignRiskReport.Unchecked` assertions now read each kind's `NotCheckedBecause` through a test helper, `KindOf` (`Pipes/PipeRiskReports.cs`). This covers `DesignRiskKindsTests`, `PumpOnAGasLineTests`, `PumpThatLiftsNothingTests` and `ShortOfHeadLiftTests`. `A_kind_lacking_several_facts_stores_each_one_and_no_fact_it_has` is renamed `…names_each_one_and_no_fact_it_has`. New: `The_report_counts_each_kind_and_lists_every_kind_in_the_kinds_own_order`, `The_report_keeps_the_risks_in_the_order_they_are_found_not_by_kind`.
- **Moved to `design-risks/pipe-risk-choice.spec.ts`:**
  - `pipe-risks-on-the-map.spec.ts` *lists the risks of connected networks, and counts the unconnected ones* → *lists the risks of connected networks in the answer's own order, and counts the unconnected ones*
  - `pipe-risks-on-the-map.spec.ts` *lists the unconnected risks too once they are shown* → same name
  - `pipe-risks-on-the-map.spec.ts` *names a piece by the building the world map says it is, …* → same name
  - `pipe-risks-on-the-map.spec.ts` *the chosen risk › says what it is, …* → *the picked risk › says what it is, …*
  - `pipe-risks-on-the-map.spec.ts` *the chosen risk › is nothing until a risk is chosen* → *the picked risk › is nothing until a risk is picked*
  - `pipe-risks-on-the-map.spec.ts` *the chosen risk › is let go of once the list no longer holds it* and `pipe-risks-in-the-scene.spec.ts` *lets go of the focused risk once it is no longer listed* → one test, *the picked risk › is let go of once the list no longer holds it*
  - `pipe-risks-in-the-scene.spec.ts` *chooses only once, so a later listing leaves the focus as the player set it* → *the picked risk › is chosen by a link only once, …*
  - New there: *shows the listed risks of the kinds left ticked*, *lists only the risks the view keeps, such as those standing in an area*, *the picked risk › is the risk a link names once the risks are worked out, showing the unconnected ones for it*.
- **Renamed in place:** `pipe-risks-in-the-scene.spec.ts` *focuses the risk a link names …* → *picks the risk a See in 3D link names by its piece once the risks are worked out*, and *frames the focused risk …* → *frames the picked risk …*. `pipe-design-tab.spec.ts` *focuses a part when it is clicked …* → *picks a part …*, and *opens the kind of a part focused from outside …* → *… picked from outside …*.
- The Playwright tests pass unchanged (`check.sh e2e`: 493 passed).

## Technical choices to overrule

- **The pipes keep their order by building the `RiskReport` in `DesignRisks.Find`**, not through `RiskKindRanking`. Kinds come in the enum's declared order and risks in the order they are found. The ranking would sort both.
- **The shared choice's rules now hold for pipes too.** Unticking the kind of the picked risk lets go of it (before, both pages kept it, hidden). A *See in 3D* link also ticks its risk's kind again. The Playwright journeys don't depend on the old behaviour.
- **`PipeRisk` adapts the wire record** by adding `sitsAt` and `unused`, instead of making the shared choice generic over field names.
- **One name, `picked`**, taken from the shared choice, on both pages and in the tab's model. The tab keeps its `showUnconnected` model (the pipes' word) and binds it to the choice's `showUnused`.
- **The pages reach the choice as `pipeRisks.choice`**, the way they reach `rails.choice`.
- **The 3D view filters by area through a `kept` parameter** of `pipeRiskChoice`, as `pathDesignChoice` does with `listed`.

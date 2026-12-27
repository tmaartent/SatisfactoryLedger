# Train risks through the MCP server (#503, spec #500)

## What was built

An agent can now sum up a snapshot's design risks and list its **train risks**, apart from the findings.

- **`get_design_risks_summary(snapshotId?)`**: per family its status (`ready`, `pending`, `failed` with the reason), its total, why the family wasn't checked, and per kind its title, order, count and why it wasn't checked. A pending or failed family is reported, never thrown.
- **`list_design_risks(family, kind?, includeUnused?, limit?, snapshotId?)`**: one family's risks in the one risk shape, the worst order first, 20 at most by default. A wrong family or kind gets an error naming the valid ones; a pending family says to ask again; a failed one gives the reason.
- **`get_findings_summary`** ends with `designRisks: { total, more }`, which points at `get_design_risks_summary`.
- **ADR-0029** amended: the two tools, and one summary and one list with one shape for every family.

Files:

- `src/SatisfactoryLedger.Mcp/DesignRisks/`: the new module.
  - `DesignRiskFamilies` is its interface: `SummaryAsync`, `ListAsync`, `InBriefAsync`.
  - `IDesignRiskFamily` is the seam a family plugs into, and `TrainRisks` is its first adapter.
  - Also `FamilyRisks` and `Wording`.
- `src/SatisfactoryLedger.Mcp/Tools/DesignRiskTools.cs` holds the two tools. They only choose the snapshot and hand over.
- `src/SatisfactoryLedger.Mcp/LedgerApi/`:
  - `LedgerClient.GetRailsAsync` and `WorkedOut<T>`;
  - the records `RailsResponse`, `TrainResponse`, `TrainRiskResponse`, `StopResponse`, `RiskKindResponse`, `DesignRiskNumber`, `DesignRiskPosition` and `ProblemResponse`.
- `src/SatisfactoryLedger.Mcp/Answers/`: `DesignRiskAnswer` (the one shape), `RiskNumber`, `DesignRiskKindAnswer`, `DesignRiskFamilySummary`, `DesignRisksSummary`, `DesignRisksPage`, `DesignRisksInBrief`; `FindingsSummary` gains `DesignRisks`.
- Tests:
  - `tests/SatisfactoryLedger.Mcp.Tests/DesignRiskToolsTests.cs`.
  - `IronWorldTrains.cs`: Iron Valley's three trains and their risks, with a pending, a failed and a 25-train variant.
  - `SnapshotToolsTests.Points_at_the_design_risks_with_their_total_and_none_of_them`.
  - `FakeLedgerApi` and `ApiDescription` now answer a 500 as `application/problem+json`, as the API declares it.

### How a family is read

`GET …/rails` gives the train risks on each train, so a risk of two trains comes twice. `TrainRisks` takes each risk once and turns it into the one shape:

- `where`: the trains it concerns, the stops it runs between and the trains it holds up, as in "Iron Express, between Coal Mine and Steel Works, holding up Coal Runner";
- `names`: the trains, the trains held up and the stations;
- `positionMetres` and the numbers as the API gives them;
- no ids.

`DesignRiskFamilies` does what is alike for every family: the status, the counts without the unused risks, the kind check, the order, the unused filter and the limit.

## .NET points

- **`IEnumerable<IDesignRiskFamily>` in a constructor** gets every registration of the interface, in registration order. It is Spring's `List<Interface>` injection, and a new family is one more `AddScoped` line in `LedgerMcp`. Asking for a single one silently gets the last one; Spring would fail instead. This is in the primer.
- **`WorkedOut<T>`** is a closed set of nested records: `Ready`, `Pending` and `Failed`, under a private constructor. This is the primer's *closed set of outcomes*, like a Java `sealed interface … permits`. Its `Map` keeps the pending and failed cases while it turns a `RailsResponse` into the risks.
- **`ReadFromJsonAsync` reads a `application/problem+json` body as well.** It doesn't check the media type, so the 500's `detail` is read with the same call as a 200.

## Design

- **Owning module:** the new design risks module, `DesignRisks/DesignRiskFamilies`, beside `Answers` and `LedgerApi`, as the spec names it.
  - **Its interface:** the summary, the list of one family, and the summary in brief for `get_findings_summary`.
  - **What it hides:** the `/rails` endpoint, a 202 or a problem, the per-family fields, the `where` wording, the dropping of ids, and the unused filter.
  - **The deletion test:** deleting it would put the status handling and the ordering into each tool, so it earns its keep.
- **`IDesignRiskFamily` is a seam with one adapter today.** That makes it hypothetical by the codebase-design rule. Tickets #504–#507 add five more, which makes it real. The ticket asked for it: a family is added, not the module rewritten.
- **`LedgerClient.GetWorkedOutAsync`** is a second way to read a background result beside `GetAnalysedAsync`. That one throws on a 202 and loses the reason of a 500. This one returns them, because the summary must not fail for one family.

## Shortcuts

- **Positions and numbers are copied into the answer inside `TrainRisks`:** `new Metres(...)` and `new RiskNumber(...)`. The deep version is one place in the module that turns an API position and number into the answer's, for all six families. It waits for #504, where the second family needs it.
- **The answer's `Order` and `Kind` are plain strings.** The module ranks risks by their kind's place in the kinds list the API gives, which is ranked already. Pipe kinds have no `order`, so #504 must decide what a pipe risk's `order` says.

## Technical choices to overrule

- **The counts are worked out by the module, not copied from the API.** A kind's count and a family's total are counted from the risks, without the unused ones. The API's `count` includes unused risks, and the spec asks for totals without them.
- **A pending family in the summary** gets `status: "pending"` and a `reason` saying to ask again. A failed one gets `status: "failed"` and the API's `detail` as its `reason`.
- **`unusedLeftOut`** appears on a family only when some risks were left out. For trains it never does.
- **`get_findings_summary`'s pointer** is `designRisks: { total, more }`. `more` says design risks aren't findings, names `get_design_risks_summary`, and lists the families not counted yet when some are pending or failed. `total` counts the ready families only.
- **The `where` sentence for a train risk:**
  - the trains it concerns, joined by "and";
  - then ", between A and B", or ", at B" or ", from A" when the API gives only one stop;
  - then ", holding up …" when it holds up other trains.
- **A 404 from a family's endpoint** throws "No such snapshot.", as `GetAnalysedAsync` does. The snapshot was chosen from the list, so a 404 means it is gone.
- **The position field is named `positionMetres`**, as on the machine answers.
- **`FakeLedgerApi` sends a 4xx or 5xx as `application/problem+json`.** `ApiDescription` checks it against that media type's schema.

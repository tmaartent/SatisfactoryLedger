# Pipe risks through the MCP server (#505, spec #500)

## What was built

The **pipe** family joins the design risks an agent can read.

- **`get_design_risks_summary`** gives the pipe family first: per kind its title, count and why it wasn't checked. The risks on **unconnected** networks aren't counted; `unusedLeftOut` says how many there are.
- **`list_design_risks(family: "pipe")`** gives pipe risks in the one shape. `where` names the piece and the machines on its network: "Pipeline Pump Mk.1, on the pipe network of Coal-Powered Generator ×2 and Water Extractor". With `includeUnused`, the risks on unconnected networks come too, marked `unused: true`.
- **`get_findings_summary`** counts them in its total.

Files:

- `src/SatisfactoryLedger.Mcp/DesignRisks/PipeRisks.cs`: the second adapter of `IDesignRiskFamily`, registered in `LedgerMcp.cs`.
- `src/SatisfactoryLedger.Mcp/LedgerApi/`: `LedgerClient.GetPipeRisksAsync`, with the records `PipeRisksResponse`, `PipeRiskResponse` and `PipeRiskMachine`. `RiskKindResponse` serves both families, its `Order` now optional.
- `src/SatisfactoryLedger.Mcp/Answers/DesignRiskAnswer.cs`: `DesignRiskAnswer.Of` turns an API risk's kind, position and numbers into the one shape. `TrainRisks` uses it too.
- Tests: `PipeRisksTests.cs`, with Iron Valley's pipes in `IronWorldPipes.cs`. `LedgerMcpTestServer.SummaryOfFamilyAsync` picks one family from the summary.

## .NET points

- **`CountBy`** (.NET 9) is Java's `Collectors.groupingBy(f, counting())` without the intermediate groups. It gives `KeyValuePair<TKey, int>`s, here "Coal-Powered Generator, 2". In the primer.
- **`[GeneratedRegex]`** builds the regex at compile time, so `PipeRisks` is a `partial` class. Java compiles a `Pattern` at run time. Already in the primer.
- **A missing JSON field becomes `null`**, also for a non-nullable `string`: pipe kinds have no `order`, so `RiskKindResponse.Order` had to be a `string?` for the compiler to know. Jackson does the same for a record component.

## Design

- **Owning module:** `DesignRisks/DesignRiskFamilies`. Its interface doesn't change: a family was added, not the module rewritten.
- **`IDesignRiskFamily` now has two adapters**, so the seam is real.
- **`DesignRiskAnswer.Of`:** without it, every family would copy the position and numbers itself. It does the shortcut that #503's log left for the second family.

## Shortcuts

- **The piece's building is read from its id** (`….Build_PipelinePump_C_2147…`), since `GET …/design-risks` gives only the id. The web app does the same when its map doesn't have the piece (`classInTheId` in `web/src/app/world/design-risks/design-risk-list.ts`). The deep version: World's pipe risk carries the piece's class name, as its machines do, and both clients drop their regex. Left because this ticket doesn't change World.
- **A pipe risk has no `order`:** the API's pipe kinds have none. The list follows the order in which the API gives the kinds. The deep version: World's pipe kinds get an order as the other families have, which is a domain decision for the owner.

## Technical choices to overrule

- **`order` is left out** of pipe risks and pipe kinds, rather than filled with a made-up value.
- **The machines in `where`** are all the machines on the network, grouped by building, the most numerous first, with "×2" for more than one. `names` holds each building once. The recipes aren't named.
- **A piece whose id doesn't show its building** is called "Pipe piece", so no id reaches the answer.
- **Unconnected risks are marked `unused: true`**, the one shape's field for both unused and unconnected networks.
- **A secondary output's placement** ("comes last", "shares evenly") isn't in the answer: the one shape has no field for it. The risk's numbers say how far the output sits above the lowest other source.
- **The families come in the spec's order** in the summary: pipe before train.

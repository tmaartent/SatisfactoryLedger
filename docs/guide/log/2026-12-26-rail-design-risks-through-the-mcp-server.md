# Rail design risks through the MCP server (#504, spec #500)

## What was built

The **rail** family joins the design risks an agent can read, between pipe and train in the summary.

- **`list_design_risks(family: "rail")`** gives rail design risks in the one shape. `where` is the risk's title and its **nearest station** with the distance: "A dead end 340 m from Coal Mine". On a network with no station it gives the position: "A dead end at x 1250 m, y -30 m, z 4 m".
- **`get_design_risks_summary`** covers the family per kind, and counts the risks on **unused rail networks** in `unusedLeftOut`. `includeUnused` lists them, marked `unused: true`.
- **`get_findings_summary`** counts them in its total.

Files:

- `src/SatisfactoryLedger.Mcp/DesignRisks/RailDesignRisks.cs`: the family's adapter, registered in `LedgerMcp.cs`.
- `src/SatisfactoryLedger.Mcp/DesignRisks/Wording.cs`: `Wording.Place` words a nearest station or a position.
- `src/SatisfactoryLedger.Mcp/LedgerApi/`: `LedgerClient.GetRailDesignRisksAsync`, with `LayoutRisksResponse`, `LayoutRiskResponse` and `NearestStationResponse`.
- Tests: `RailDesignRisksTests.cs`, with Iron Valley's rail design risks in `IronWorldRailDesign.cs`.

## .NET points

- **A `switch` on a tuple**, `(nearest, position) switch { ({ } station, _) when … => …, (null, { } at) => … }`, picks by which of the two is there. `{ } station` means "not null, call it `station`". Java 21's record patterns come close, but need a record to hold the pair.
- **`Math.Round` rounds a midpoint to even** (already in the primer), so 340.5 m reads as 340 m.

## Design

- **Owning module:** `DesignRisks/DesignRiskFamilies`, with its interface unchanged. The adapter only turns a rail design risk into the one shape.
- **The distance is World's.** The MCP server copies `nearestStation` and rounds it for the sentence; it measures nothing.
- **`LayoutRiskResponse` is named after what rails and vehicle paths share,** since the two APIs answer in the same shape. #506 reuses it, rather than adding a twin.

## Shortcuts

None.

## Technical choices to overrule

- **`where` starts with the kind's title,** so it reads as the spec's example. It repeats `title`, but the sentence stands on its own.
- **Whole metres in the sentence.** `positionMetres` keeps the API's decimals. The exact distance isn't given separately.
- **"at Coal Mine"** instead of "0 m from Coal Mine" when the distance rounds to 0, as for a risk of the station itself.
- **The trains of a rail design risk** (a ring of blocks, a dead-end station) are in `names`, after the station, and not in `where`.
- **The site** (track end, signal, block, stretch or station) isn't in the answer: the kind's title says it.

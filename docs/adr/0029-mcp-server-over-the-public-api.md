# ADR-0029: An MCP server over the public API, read-only

- **Status:** Accepted
- **Date:** 2026-11-20

## Context
AI enhancement 1 ([ai-enhancements.md](../domain/ai-enhancements.md)): let a model investigate a world in a conversation. *"Why are my cell makers at 76%?"* The investigations of step 25 were done by hand with throwaway scripts. The Model Context Protocol (MCP) is the standard way to give a model tools; Claude Code and other clients speak it.

Three questions to settle: where the server runs, how it reaches the data, and what it may change.

## Decision
- **Its own project in the AppHost:** `SatisfactoryLedger.Mcp`, an ASP.NET Core app with the official C# SDK (`ModelContextProtocol.AspNetCore` 2.4.0). It speaks MCP over HTTP (*Streamable HTTP*, stateless) at `/mcp`, on port 5280. The AppHost starts it after the API. *(Decided 2026-11-20.)*
- **It reads the public API,** `/api/v1/…`, through service discovery, as the web app and any other client would. It references no module and no `*.Contracts`. The API is the contract (ADR-0006); the server's own records hold only the fields its tools use.
- **Read-only.** Every tool is marked `ReadOnly`, and none calls a POST, PUT or DELETE. Importing a save or changing a factory stays with the player. *(Decided 2026-11-20.)*
- **The tools speak the player's language:**
  - in-game names (`Iron Plate`), not class names; a name that isn't clear gets an error listing the likely ones;
  - rates per minute, shares and utilisation in percent, positions in metres;
  - findings grouped and summed up first (`get_findings_summary`), details on request, so an answer fits a context window.
- **The model explains, the solver computes.** The tools give the solver's numbers and the Catalog's recipes, so the model can check against them rather than recall them.
- **Errors a model can act on.** An unknown snapshot names `list_snapshots`; an analysis still running says to ask again; an unknown factory lists the factories there are.

The first tools (step 55): `list_snapshots`, `get_findings_summary`, `list_findings`, `list_factories`, `get_factory_findings`, `find_machines`, `find_items`, `get_recipes`, `get_transport_tiers`. Tracing up and downstream (step 56) needs new World endpoints first.

*Amended 2026-11-20 ([step 56](../guide/log/56-where-a-shortage-starts.md)):* `trace_upstream` and `trace_downstream`, over World's new public endpoints `GET /snapshots/{id}/traces/shortage` and `/traces/blockage` (BR-A20, BR-A21). The rules are World's, in its domain; the MCP server only translates names, as for every other tool.

*Amended 2026-12-26 ([step](../guide/log/2026-12-26-train-risks-through-the-mcp-server.md), spec #500):* the **design risks** get two tools of their own, apart from the findings: `get_design_risks_summary` (per family, ready, pending or failed with the reason; per kind its title, order, count and why it wasn't checked) and `list_design_risks(family, kind?, includeUnused?, limit?)`, the worst order first. `get_findings_summary` ends with their total and a pointer to the summary, with no risks in it. **One summary and one list for every family, with one risk shape** (family, kind, title, order, a `where` sentence in names, the names involved, a position in metres, the numbers; no track, signal, block or path ids), over a list tool per family: two tools are easier for a small model to choose between than seven, and the one shape removes the reason a shared tool would confuse it. If the Assistant ever uses these tools, its evals will show whether a tool per family is needed after all. A family still being worked out or failed is reported in the summary rather than failing it. All six families are in (#503–#507). A rail or vehicle path design risk's `where` names its nearest station and the distance, or its position when its network has no station. ~~A pipe risk has no `order`, since World gives its kinds none.~~ *(amended 2026-12-27, below)* **Lookups by name:** `find_trains` (#508) gives a train by its name or part of it: its cars, its stops in order with each leg's length, the legs it can't drive, and its risks in the same shape. `find_vehicles` (#509) does so for trucks and tractors, with their fuel, where they refuel, the round trip and the game's error. `find_drone_ports` (#510) gives a port's pairing, the drones that use it and queue there, and the risks of both. Several matches are all given, up to a limit; a name that matches nothing gets the closest names, as `find_machines` and the other tools that take a name now give too. **Not checked is not none** ([step](../guide/log/2026-12-27-review-findings-on-the-mcp-design-risks.md)): `list_design_risks` and the three lookups carry `risksNotChecked`, why the family or which of its kinds weren't checked, and leave it out when everything was.

*Amended 2026-12-27 ([step](../guide/log/2026-12-27-pipe-risks-have-an-order.md), spec #516):* **a pipe risk has an `order`**, as every other family's does: World gives the pipe kinds BR-A24's order (*stops the flow*, *can stop a machine later*, *works badly*, *needless*), and the two tools give the pipe risks the worst first. One field says *unused* for every family; for a pipe network the `where` sentence and the tools' descriptions say *unconnected*, the page's word.

## Alternatives considered
- **A stdio console tool,** started by the MCP client: no AppHost change, but it needs the API's address passed in, and it lives outside the dashboard and its traces.
- **Inside the API,** calling the modules' Contracts in-process: the fewest moving parts, but it puts the MCP SDK into the API and couples the tools to the modules' internals instead of the published contract.
- **Write tools** (define a factory, delete a snapshot): useful, but a model acting on the player's data is a decision of its own, with confirmations to design. Left for later.

## Consequences
- **The server needs the AppHost running.** Claude Code connects to `http://localhost:5280/mcp` (the repository's `.mcp.json`).
- **A second client of the API.** A change to the API's responses can break the server's records. The tests answer with the API's response shapes, so a renamed field shows up there, not in a conversation.
- **The Catalog's names are cached for five minutes,** since every tool call needs them and they change only with an import.
- **No authentication,** like the internal endpoints (ADR-0018): it runs locally under Aspire. A server reachable by others would need it.
- **`Microsoft.Bcl.Memory` is pinned at 10.0.14,** the version the SDK needs; it was 9.0.14 for CUE4Parse.

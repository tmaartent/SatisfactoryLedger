# Drone risks through the MCP server (#507, spec #500)

## What was built

The **drone** family joins the design risks an agent can read, last in the summary.

- **`list_design_risks(family: "drone")`** gives drone risks in the one shape. `where` names the port, and the flights the risk concerns from home port to paired port:
  - "Port 4, with the drone from Port 4 to Coal Port";
  - "Port 4, with the drones from Port 4 to Coal Port and from Oil Port to Port 4" for a crowded port;
  - "Port 4" for a risk of no flight, such as a drone without a pairing.
- **`get_design_risks_summary`** covers the family. A kind that wasn't checked at some port says so with the port's name, and a snapshot whose drones weren't read says why nothing was checked.
- **`get_findings_summary`** counts them in its total.

Files:

- `src/SatisfactoryLedger.Mcp/DesignRisks/DroneRisks.cs`: the family's adapter, registered in `LedgerMcp.cs`.
- `src/SatisfactoryLedger.Mcp/LedgerApi/`: `LedgerClient.GetDronesAsync`, with `DronesResponse`, `DroneResponse`, `DronePortResponse` and `DroneRiskResponse`.
- Tests: `DroneRisksTests.cs`, with Iron Valley's drones in `IronWorldDrones.cs`.

## .NET points

- **`Select((risk, index) => …)`** hands the lambda each element's index. The API's drones point at their risks by index, so this pairs them up. Java's streams have no counterpart: you'd use `IntStream.range`. In the primer.
- **`ToLookup`** builds a multimap from risk index to drones, and gives an empty sequence for a risk no drone points at (already in the primer).

## Design

- **Owning module:** `DesignRisks/DesignRiskFamilies`, with its interface unchanged.
- **What the adapter hides:** `GET …/drones` lists each risk once and lets the drones point at it by index. The drones have no names, so the flights stand in for them.

## Shortcuts

None.

## Technical choices to overrule

- **The port comes first in every `where`,** also when the flight starts there. Without it, "from Port 4 to Coal Port" wouldn't say which of the two ports is crowded.
- **Every flight at a crowded port is named,** with no limit, so a busy hub gives a long sentence.
- **A port the player gave no name** is "a port without a name", the words World uses in its reasons. It isn't in `names`; the position still places it.
- **`names`** holds the port first, then the ports at both ends of the flights.

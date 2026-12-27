# Vehicles by name through the MCP server (#509, spec #500)

## What was built

**`find_vehicles(name, limit?, snapshotId?)`** finds trucks, tractors and the other vehicles by name, as `find_trains` does. Per vehicle:

- its type, and the error the game shows on it;
- its fuel, `refuelsAt` by truck station name, and its round trip in seconds;
- `stops` in order by truck station name, `legs` with each length in metres, and `cannotDrive` with why;
- its vehicle risks in the one shape, the worst order first, also those where another vehicle holds it up.

Files:

- `src/SatisfactoryLedger.Mcp/Tools/LookupTools.cs`: the tool.
- `src/SatisfactoryLedger.Mcp/Answers/VehicleAnswer.cs`: the answer. `LegItCannotDrive.Of` now words why a leg can't be driven, for trains and vehicles.
- `src/SatisfactoryLedger.Mcp/DesignRisks/`: `DesignRiskFamilies.RisksOf(vehicle, vehicles, game)`.
- `src/SatisfactoryLedger.Mcp/Names/NameSearch.cs`: an error of its own for when there are candidates but none has a name.
- `src/SatisfactoryLedger.Mcp/LedgerApi/`: the vehicle's type, error, fuel, legs, round trip and refuelling stations.
- Tests: `FindVehiclesTests.cs`.

## .NET points

- **`or` in a switch pattern:** `"equalRoutes" or "tie" => …` is one arm for two values, as `case "equalRoutes", "tie" ->` is in Java.

## Design

- **`NameSearch`, `Found<T>` and `LegAnswer` are reused as they are.** The one addition to `NameSearch` is the error for candidates without names.
- **`Wording` took over two names** that `VehicleRisks` worded privately, a vehicle without a name and a stop without a truck station, so the risks and the lookup say the same.

## Shortcuts

- **`VehicleAnswer` pairs each leg with its stops by place:** leg n runs from stop n to the next one, and the last back to the first. World knows the ends but doesn't answer them for vehicles, as it does for trains. The deep version: a vehicle's legs carry `from` and `to`.
- **The vehicle's type is the API's word** (`fluidTruck`), not the game's name for it.

## Technical choices to overrule

- **An empty name gives all vehicles,** up to the limit, since a vehicle needn't have a name. When none has one, the error says to ask that way.
- **The error is World's wording of it,** as the web page shows it.
- **The route's total length** isn't given: the ticket doesn't ask for it, and the legs add up to it.

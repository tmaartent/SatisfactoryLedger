# Vehicle path design risks and vehicle risks through the MCP server (#506, spec #500)

## What was built

The last two families of design risk an agent can read: **vehiclePath** and **vehicle**. With them the summary covers all six, in the order pipe, rail, train, vehiclePath, vehicle, drone, and the total in `get_findings_summary` counts all six.

- **`list_design_risks(family: "vehiclePath")`** names the **nearest truck station** and the distance ("Dead end 120 m from Coal Yard"), or gives the position on a network with no station. A station off the paths is named itself: "Station off the paths at Depot". Risks on **unused vehicle path networks** are left out, counted in `unusedLeftOut`, and listed marked `unused: true` with `includeUnused`.
- **`list_design_risks(family: "vehicle")`** names the vehicles and their stops:
  - "Coal Truck and Plate Tractor, between Coal Yard and Steel Yard" for a station that can't be reached;
  - "Coal Truck, on its route along Coal Yard and Steel Yard" for a route without fuel;
  - "…, waiting at Coal Yard and Steel Yard" for a wait cycle;
  - "Coal Truck, at Steel Yard, holding up Plate Tractor" for a station on a through path;
  - "Coal Truck, at Coal Yard" for a fuel stop that can't keep up, with the fuel needed and what the belts could bring in `numbers`.
- **`get_design_risks_summary`** says why a kind wasn't checked, such as a fuel stop whose figure is too unreliable to compare (BR-A30).

Files:

- `src/SatisfactoryLedger.Mcp/DesignRisks/`:
  - `LayoutRisks.cs` replaces #504's `RailDesignRisks.cs` and serves both rails and vehicle paths. It is registered twice in `LedgerMcp.cs`.
  - `VehicleRisks.cs` is the vehicle family's adapter.
  - `Wording.cs` gains `Counted` ("Truck ×2"), `Station` and `Sentence`. `PipeRisks` and `DroneRisks` use them too.
- `src/SatisfactoryLedger.Mcp/LedgerApi/`: two more calls on `LedgerClient`, the vehicle records, and `Station` on `LayoutRiskResponse`.
- `src/SatisfactoryLedger.Mcp/Answers/DesignRiskAnswer.cs`: `Of` leaves blank names out of `names`, for every family.
- Tests: `VehiclePathDesignRisksTests.cs` and `VehicleRisksTests.cs`, with Iron Valley's vehicles in `IronWorldVehicles.cs`.

The stops' names come from World's `/vehicles` answer (`2026-12-26-world-facts-for-the-lookups.md`).

## .NET points

- **A registration by factory**, `AddScoped<IDesignRiskFamily>(services => new LayoutRisks("rail", …))`, builds an object whose arguments the container can't supply. Spring's counterpart is a `@Bean` method. In the primer.
- **A method as an argument:** `LayoutRisks` takes a `Func<…>` and gets `ledger.GetRailDesignRisksAsync`, like Java's `ledger::getRailDesignRisks` (method groups, already in the primer).
- **`DistinctBy(KeyOf)`** keeps the first of each key. Java's streams need a `toMap` or a filter with a `Set` for that.

## Design

- **Owning module:** `DesignRisks/DesignRiskFamilies`, with its interface unchanged through all six families.
- **One adapter for two layouts:** the two APIs answer a layout risk in the same shape, so two classes would have been twins. What differs is the name and the call, and those are its two arguments.
- **What `VehicleRisks` hides:** a risk of several vehicles comes once per vehicle in `/vehicles`, and vehicles come as ids.

## Shortcuts

- **`VehicleRisks` knows one kind by name,** `noFuelOnTheRoute`: World gives only the vehicle's first stop with it, while the risk is about the whole route, so the adapter takes all the vehicle's stops. The deep version: World's risk carries the stops it concerns. Left because this ticket doesn't change World.
- **A risk of several vehicles is recognised by its fields,** as `TrainRisks` does for trains. The deep version: `/vehicles` and `/rails` list each risk once and let the vehicles point at it, as `/drones` does.

## Technical choices to overrule

- **A fuel stop's figures are two numbers**, "Coal needed" and "Coal its belts could bring", in items/min. The API gives them apart from its numbers. Each vehicle's share isn't in the answer.
- **Alike vehicle names are counted:** "Truck ×2", since the game gives vehicles the same default name.
- **Words for what has no name:** "a vehicle without a name", "a station without a name", and "a stop without a truck station". They aren't in `names`.
- **Not in the answer:** whether a dead end can only be arrived at or left, and whether an incompatible station is a fluid one.

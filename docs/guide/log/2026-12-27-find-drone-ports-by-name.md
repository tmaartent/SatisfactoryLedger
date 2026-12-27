# Drone ports by name through the MCP server (#510, spec #500)

## What was built

**`find_drone_ports(name, limit?, snapshotId?)`** finds drone ports by name, as the other two lookups do. Per port:

- `pairedWith` and `flatDistanceMetres`, both left out when it has no pairing;
- `dronesBasedHere`, a count, and `dronesFlyingInFrom`, the home port of each drone that flies to it;
- `queueing`: the drones queueing there, each by its home port with the seconds it has waited; left out when none does;
- `refuels`: whether it can refuel drones;
- its own risks and those of the drones using it, each once, in the one shape, the worst order first.

Files:

- `src/SatisfactoryLedger.Mcp/Tools/LookupTools.cs`: the tool.
- `src/SatisfactoryLedger.Mcp/Answers/`: `DronePortAnswer` and `QueueingDroneAnswer`.
- `src/SatisfactoryLedger.Mcp/DesignRisks/`: `DesignRiskFamilies.RisksOf(port, drones)`.
- `src/SatisfactoryLedger.Mcp/LedgerApi/`: the ports, the queueing, and `DronesResponse.BasedAt` and `FlyingInto`.
- Tests: `FindDronePortsTests.cs`.

## .NET points

- **`drone.Queueing?.Port.Id == id`** is `false` when `Queueing` is null: `?.` skips the rest of the chain, and comparing null with a string is allowed. In Java it takes an `Optional` or a null check first.
- **`params string[]` in an xUnit theory:** `[InlineData("Coal Port", "crowdedPort", "nothingToCarry")]` puts the values after the first in the array, as a varargs method would in Java.

## Design

- **The design risks module says which risks belong to a port:** its own, those of the drones based there and those of the drones flying in. The tool never sees the indexes the API links risks with.
- **`DronesResponse` answers which drones use a port,** so the answer and the risks can't disagree about it.
- **`Wording.DronePort`** took over the name for a port without one from `DroneRisks`.

## Shortcuts

- None that this step added.

## Technical choices to overrule

- **A drone counts as using a port** when it's based there or flies to it. A drone's risk can sit at the other port of its flight, and is then given here too: its `where` says at which port it sits.
- **A queue is given at the port where the drone waits,** not at its home port.
- **Drones are named by their home port,** since a drone has no name of its own.
- **The port's position** isn't given: the ticket doesn't ask for it, and its risks carry theirs.

# `/vehicles` answers each vehicle risk once, and a drone port has one shape (#520, spec #516)

**Kind:** other

Cards 1 (the vehicles; the trains were #519) and 7 of the architecture review of 2026-12-27.

## What was built

**The vehicle risks.** `/vehicles` has one list, `vehicleRisks`, in the order of the risk kinds. Each vehicle points into it with `riskIndexes`; its `risks` and `riskCount` are gone. The fuel stops join the same list once the flow analysis is ready. The list is ranked again then, so an index can point at another risk in the next answer; the endpoint's description says so.

- **World:** `Vehicles/VehiclesResponse.cs`, `VehicleResponse.cs`, `VehicleEndpoints.cs`. The stored result already had this shape and doesn't change.
- **Web app:** `vehicles/fleet.ts` turns the answer into a `Fleet` of vehicles with their risks, where a shared risk is one object. When the page asks again, `keepingTheRisksOf` compares the two lists of risks once, instead of the risks of every vehicle, so a picked risk stays picked while the fuel stops come in.
- **MCP server:** `VehicleRisks` reads by index. `FamilyRisks.EachOnce`, which compared risks as JSON, had no caller left and is gone. So are `sitsAt` on its vehicle risk and `station` on its vehicle stop, which nothing else read.

**The drone port.** `DronePortResult` and `DronePortResponse` now hold everything about a port: id, name, place, pairing, distance, whether it can refuel, its drones and its risks. A drone, a risk or a queue names a port with `DronePortReferenceResult` / `DronePortReferenceResponse` (id, name, position). The shape named for a port's risks is gone from the stored result, the answer, the web app and the MCP server.

**The stored JSON's property names changed** (`port.id` is now `id`, and so on), so the drones' result goes from version 6 to 7 and every snapshot's drones are worked out again at the next start. `HandBuiltDrones.json` was written anew, and differs only in that.

The web app, `find_vehicles` and `find_drone_ports` show nothing new, so there is no new screenshot.

**The recorded answers** (`web/e2e/fixtures/api.json`) were converted by a script. The vehicles' list came from World's own answer on the truck test world; the script checked that every vehicle is otherwise the same, that its indexes give exactly the risks it had, in the same order, and that the list is as long as the kinds' counts together (11). The hand-built rails answers of two page tests also got the `trainRisks` they missed since #519.

## .NET points

- **A record of a stored shape is its JSON contract:** the property names of `DronePortResult` are the names in the database, as with a Jackson-mapped Java record without `@JsonProperty`. Renaming the type costs nothing; moving a property costs a version.
- **`with` keeps the rest:** `vehicle with { RiskIndexes = … }` in `VehiclePathResults.PointingAt` gives a copy with only the indexes new, when the fuel stops join the list. Java records have no such copy; you'd write a `withRiskIndexes` method.

## Design

- **World's `/vehicles` answer owns who has which risk.** With #519, the three answers that share risks (trains, vehicles, drones) read one way.
- **`fleet.ts` owns the answer over time:** which risk of a new answer is one the page already had. Its callers get a vehicle with its risks, and never an index.
- **`FamilyRisks` loses a member** and is left with finding a risk's kind and the worst first.
- **`fleet.testing.ts`** gives the specs an answer from a fleet. Without it, four specs would each number their risks by hand.

## Shortcuts

- **`fleet.ts` and `rails.ts` resolve indexes with the same line of code.** A shared function for it would be as wide as what it hides. If a third family needs it, or the pages start keeping a picked train risk over a new answer, it gets a module of its own.
- **The web app's `ListedVehicle.riskCount`** is a count beside a vehicle that has its risks. It's the list's own row, with nothing else about the risks, so it stays.

## Technical choices to overrule

- **The drone port is flat** (its id, name and position beside the rest) instead of keeping a nested `port`, which would have left the stored JSON and its version alone.
- **The reference is called `DronePortReference…`.**
- **The list is called `vehicleRisks`,** beside `vehicleRiskKinds`, as in `/rails`.
- **A picked risk is kept by comparing risks as text over the one list,** never by index, since the indexes shift. It's the one text comparison left.
- **The MCP server's own `DronePortResponse` leaves out a port's id and position,** which no tool reads.

# World's facts for the lookups

Part of spec #500, ahead of the MCP server's tickets #506, #508, #509 and #510: World's answers gain what those lookups need, so the MCP server copies it and never measures or joins anything itself. The web app shows nothing new.

## What was built

| Answer | New field | Where it comes from |
|---|---|---|
| `GET /rails`, `trains[].legs[]` | `lengthMetres`, to 0.1 m | `Leg.LengthMetres` in World.Domain: the leg's tracks together |
| `GET /vehicles`, every stop (`stops[]`, a risk's `from` and `stop`, `waits[].stop`) | `name`, `null` exactly when `station` is | the truck station docking at the stop's path node |
| `GET /drones`, `ports[]` | `pairedWith` (id, name, position) and `flatDistanceMetres`, both `null` without a pairing | `DronePort.Route`: the port's own pairing, with the distance the save reader measured |
| `GET /drones`, `ports[]` | `canRefuel` | `DronePort.CanRefuel`: fuel in the slot, or on the belts into its fuel input |

- **The stored results** hold the same fields: `LegResult`, `VehicleStopResult` and `PortRisksResult` in World.Contracts, filled in World.Results. `DronesResult.CurrentVersion` goes from 5 to 6 (ADR-0037), so every snapshot's drones are worked out again at the next start. `RailsResult` 5 and `VehiclePathsResult` 9 were raised earlier in this same spec (#501, #502) and stay.
- **`refuelsAt` stays a list of station ids.** A station is listed only when the vehicle stops at its docking node, and the save gives each truck station a docking node of its own, so its name is on one of the vehicle's stops.
- **`FuelNeedResult.StationName` is gone:** its stop now has the name.
- **Fixtures written anew:** `HandBuiltDrones.json` (the version, and each port's pairing, distance and `canRefuel`) and `TruckTestWorldVehicles.json` (a name on each stop, `stationName` gone). `api/openapi.json` and the web specs' hand-built answers have the new required fields.
- **Tests:** `RouteTests` (a leg's length leaves out the 100 m per station passed), `RailsTests`, `VehiclesResultTests`, `DronesResultTests`, `WorldVehiclesApiTests` and `WorldDronesApiTests`.

## .NET points

- **A cast that keeps `null`:** `(double?)port.FlatDistanceMetres` turns a `decimal?` into a `double?`, and `null` stays `null`. Java would need a null check around `BigDecimal.doubleValue()`. In the primer.
- **A computed property on a record:** `Leg.LengthMetres => Tracks.Sum(…)` is worked out on each read and is no part of the record's equality, like a method on a Java record.

## Design

- **The owning modules keep their concept.** A leg's length is the rail domain's (`Leg`), beside its tracks; the distance and the refuelling were already the drone domain's and only had to be answered. World.Results rounds and copies, the endpoints copy.
- No new module. The interfaces that widen are `Leg` by one property, `LegResult` and `VehicleStopResult` by one field and `PortRisksResult` by three.

## Shortcuts

- **`PortRisksResult` and `PortRisksResponse` now hold more than a port's risks.** The deep version is one drone port shape with everything about a port, and a plain reference (id, name, position) wherever a drone or a risk names one. Left now because the rename would run through the API, the web app and the MCP server being built beside this.

## Technical choices to overrule

- **A leg's length counts all the tracks it lists**, the tracks of both its train stations included, so a timetable's legs together count each station's track twice. The 100 m the game adds per station passed is a cost, not a length, and stays out.
- **The leg's length is rounded to 0.1 m**, a vehicle's leg stays at 0.001 m, and the drone's distance at the 0.01 m the save reader rounds to.
- **The distance is on the port, not on its drone.** The pairing is the port's own, also without a drone, and each port says its own: the port it's paired with may be paired with another. The drone keeps its `pairedWith`, which the map draws.
- **The three new port fields sit on the entry in `ports[]`**, not on the port inside it, so a port named by a drone or a risk stays an id, a name and a position.
- **A truck station without a name gives `""`**, as it does elsewhere in the API; `null` means there is no station at the stop.

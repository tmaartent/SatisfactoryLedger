# What the MCP design risks touched, deepened (#511, spec #500)

The last ticket of the spec. It goes through the *Shortcuts* of the spec's step logs: each one is done here, was already done, or is a card for the next architecture review.

## What was built

**World says what its clients worked out for themselves:**

- A pipe design risk carries `pieceClassName`. The MCP server and the web app no longer read the building from the piece's id, and the web app no longer looks it up on the map.
- A vehicle's leg carries `from` and `to`, as a train's does.
- A vehicle risk carries `routeStops`: every stop of the route for "no fuel on the route", and empty for the other kinds.

**The train station's place is worked out once,** in `RailLayout.PlaceOf`. The map's station and platform buildings ask it and round once, so one can move by a centimetre.

**A bug fixed: the nearest station of track ends that aren't joined.** Such a gap usually lies between two rail networks, but only the first track's network was searched, so the answer depended on the order of the tracks. Both networks count now. The log of #501 says a risk's tracks all lie on one network, which isn't true for this kind.

**The MCP server's own module:** `FamilyRisks.Of` finds each risk's kind and puts the worst first. `LedgerClient` builds the path of a snapshot's result in one place. The help text for `snapshotId` sits on `SnapshotChoice`, for all the tools.

The web app shows nothing new.

Files:

- `World.Domain`: `Rails/RailLayout.cs`, `Rails/RailDesignRisks.cs`, `VehiclePaths/VehicleLeg.cs`, `ShortestWay.cs`, `VehicleRisk.cs`, `VehicleRisks.cs`.
- `World.Contracts`, `World.Results` and the World API: the new fields; `RailShapes.cs` asks the layout.
- `src/SatisfactoryLedger.Mcp/`: `DesignRisks/`, `LedgerApi/`, `Tools/`, `Answers/VehicleAnswer.cs`.
- `web/src/app/world/design-risks/` and `vehicles/vehicle-details.ts`.
- `api/openapi.json`, the recorded answers in `web/e2e/fixtures/api.json`, and `TruckTestWorldVehicles.json`.

**The recording** differs in three answers, and only by the new fields: the pipe design risks of two snapshots (`pieceClassName`) and the vehicles of the truck test world (`from`, `to`, `routeStops`). This was checked by comparing both recordings with those fields left out.

## .NET points

- **A record only its factory can make:** `FamilyRisks` has a `private` constructor and get-only properties, so every instance is ranked. A Java record can't hide its canonical constructor. In the primer.
- **Type arguments are inferred from the arguments:** `FamilyRisks.Of(…, of.Distinct().Order(), index => drones.Risks[index].Kind, …)` makes `TRisk` an `int` without naming it, as Java infers a generic method's.

## Design

- **World owns what a risk, a leg or a piece is about.** The interface gains four fields, and the clients lose a regular expression, a map lookup, a kind known by name and the arithmetic that paired legs with stops.
- **`RailLayout` owns where a train station and a platform stand.** Its interface gains `PlaceOf(Platform)`.
- **`FamilyRisks` is deeper:** it was a bag of three lists that five adapters filled the same way and `DesignRiskFamilies` sorted afterwards. Delete `FamilyRisks.Of`, and the kind lookup returns in five places and the ranking in two.

## The spec's shortcuts

| Step log (2026-12-26 and 27) | Shortcut | |
|---|---|---|
| nearest train station | A station's place worked out twice | Done |
| pipe risks | The piece's building read from its id | Done, in both clients |
| pipe risks | No `order` for pipe kinds | Card 1 |
| train risks | Positions and numbers copied inside `TrainRisks` | Already done: `DesignRiskAnswer.Of` does it for every family |
| train risks | `Order` and `Kind` are plain strings; what a pipe risk's `order` says | Settled in the pipe risks ticket (left out); the rest is card 1 |
| vehicle risks | `VehicleRisks` knows `noFuelOnTheRoute` by name | Done: `routeStops` |
| vehicle risks | A risk of several vehicles or trains recognised by its fields | Card 2 |
| world facts for the lookups | `PortRisksResponse` holds more than a port's risks | Card 3 |
| find trains | `TrainAnswer` knows the API's words for a car's kind and a leg's problem | Card 4 |
| find vehicles | Legs paired with stops by place | Done, in World, the MCP server and the web app |
| find vehicles | The vehicle's type is the API's word | Card 4 |

The other step logs of the spec have none.

## Shortcuts

Cards for the next architecture review:

1. **Pipe kinds get an order.** Every other family's kinds say how bad they are; the pipe kinds only come in a fixed sequence, so the MCP server leaves `order` out and the web app can't group them. The deep version: World's pipe kinds carry an order as the others do. Which kind gets which order is a domain decision for the owner.
2. **`/rails` and `/vehicles` list each risk once.** A risk that concerns several trains or vehicles is repeated on each of them, so `TrainRisks` and `VehicleRisks` in the MCP server recognise it by comparing fields, and the web app looks for it under every train or vehicle (`risks/risk-choice.ts`). The deep version is what `/drones` does: one list of risks, with the trains and vehicles pointing at it by index. Not now, because it reshapes the web app's train and vehicle modules.
3. **One shape for a drone port.** `PortRisksResult` and `PortRisksResponse` also hold the pairing, its distance and whether the port can refuel. The deep version: one drone port shape with everything about a port, and a plain reference (id, name, position) wherever a drone or a risk names one. Not now, because the rename runs through the API, the web app and the MCP server.
4. **World answers in words what is now a code.** `TrainAnswer`, `LegItCannotDrive` and `MachineFacts` in the MCP server translate the API's words for a car's kind, a leg's problem and a machine's limit, the web app has its own texts for them, and a vehicle's type (`fluidTruck`) reaches the reader untranslated. The deep version: World gives the text, as it does for the titles of risk kinds. Not now, because it changes texts the web app shows.

## Technical choices to overrule

- **A gap between two networks has its nearest station on either.** The glossary says "the train or truck station on the same network", which doesn't cover this case. The glossary is left as it is, for the owner to decide its wording. The same risk still counts as unused when either network is, as before this step, so a gap between a used and an unused network is left out unless asked for.
- **The field names** `pieceClassName` and `routeStops`. `routeStops` is empty for the other kinds, not `null`.
- **`stop` stays the first stop of the route** for "no fuel on the route", so the web app shows what it did.
- **`PipeResult` goes up to version 3,** so stored pipe results are worked out again. The versions of the rails, vehicle and drone results were already raised in this spec.
- **The platforms' places** come from the layout too, not only the stations'.

# Review findings on the MCP design risks (spec #500)

The review of the spec's pull request found wrong answers and a few places where a client still worked out what World knows. All findings were right except one half: the vehicle risks were already told apart.

## What was built

**Wrong answers fixed in World:**

- **A leg that signals keep the train from** says so: its `problem` is `stationUnreachableWithSignals`. The route itself stays the one that ignores the signals, as before.
- **A train that can't drive itself** has every leg listed without a route, with `invalidLocomotivePlacement` as the reason. It used to have no legs and no reason.
- **The same stop twice in a row** no longer gives a false "station unreachable with signals" when the train can reach it by driving round a loop. The train risk now reads the leg's problem, where it used to search the signals a second time with other rules.
- **A rail design risk at a train station** names that station, at 0 m. It used to measure from the track end to the middle of the station's track, so it said "8 m from" its own station, or named another one (BR-A32).

**Wrong answers fixed in the MCP server:**

- **Train risks at one place on other tracks** are listed and counted apart. Two rooms behind one path signal, or two wait cycles that share a first track, were taken for one.
- **`find_trains`** lists the legs a train can't drive because of signals or its locomotives under `cannotDrive`.
- **Trains, stations and ports without a name** are described in words everywhere: "a train without a name". They also count in `names`, which used to leave them out.
- **`risksNotChecked`** in `list_design_risks` and the three lookups says why the family or a kind of it wasn't checked. It is left out when everything was.
- **`get_findings_summary`** says "Failed, so not counted" of a failed family, and "Not counted yet" only of one still being worked out.

**World says more, and its clients copy it:**

- A drone port points at the drones based there, flying in and queueing there: `basedIndexes`, `flyingInIndexes`, `queueingIndexes`.
- A vehicle's `refuelsAt` holds stops with their name, not station ids.
- A fuel stop's need and what its belts could bring are among the risk's `numbers`.
- `RailLayout.NetworkOf` and `VehiclePathLayout.NetworkOf` say on which network something lies.

The web app shows nothing new. It leaves the legs of a train that can't drive itself to that train's risk.

**Docs:** BR-A32 (the nearest station), the glossary, ADR-0029 and the idea "explain a design risk too" in `docs/domain/ai-enhancements.md`.

Files:

- `World.Domain/Rails/`: `RailLayout.cs`, `RoutePrediction.cs`, `TrainErrors.cs`, `StationRisks.cs`, `RailDesignRisks.cs`; `VehiclePaths/VehiclePathLayout.cs`, `VehiclePathDesignRisks.cs`.
- `World.Contracts`, `World.Results` and the World API: the new fields. `FuelStopResult` is gone.
- `src/SatisfactoryLedger.Mcp/`: `DesignRisks/`, `Answers/` (new: `RisksNotChecked.cs`, `KindNotChecked.cs`), `Names/NameSearch.cs`, `Tools/`, `LedgerApi/`.
- `web/src/app/world/rails/trains-tab.ts`, `vehicles/vehicle-details.ts`, `vehicles/vehicle-risk-facts.ts`.
- `api/openapi.json`, the recorded answers, `HandBuiltDrones.json` and `TruckTestWorldVehicles.json`.

**The recording** differs in four answers, compared field by field:

| Answer | What differs |
|---|---|
| Train Test World, rail design risks | `nearestStation.metres` is 0 where it was 8, on the 17 risks that sit at a station |
| Train Test World, rails | `problem` on every leg: set on both legs of "A9 Wrong", `null` on the others. The two legs of "T6 Wrong", which can't drive itself, are listed with their reason |
| Development world, drones | The three new index lists on its one port, all empty |
| Truck Test World, vehicles | `refuelsAt` holds stops |

## .NET points

- **Records with lists aren't equal to their copies.** `Distinct()` on the train risks would keep every repeat, so `FamilyRisks.EachOnce` compares their JSON. A Java `record` with `List`s compares by content. In the primer.
- **`with` on a new object:** `RailDesignRisk.Found(…) with { NearestStation = … }` makes a copy of what a factory returns with one property set. Java has no such expression for a record; you'd write a `withNearestStation` method.
- **`is not (null, LegProblem.NoWay)`** matches both parts of a tuple in one pattern. Java's record patterns come close, in an `instanceof`.
- **A local function** (`Left` in `DesignRiskFamilies.InBriefAsync`) can stand below the `return` that calls it. Java would need a private method or a lambda above it.

## Design

- **`RailLayout` owns why a train can't drive a leg.** Its interface gains `Leg.Problem`, two values of `LegProblem` and `NetworkOf`. `TrainErrors` lost its own search. Delete `Leg.Problem`, and the train risks and the MCP server each have to find out again whether signals allow the route.
- **`DroneResults` owns who uses a port.** The MCP server lost `BasedAt` and `FlyingInto`.
- **`Wording` is the one owner** of what something without a name is called. Its four names share one private method.
- **`RisksNotChecked` is new:** without it, five answers would each combine the family's reason with those of its kinds.

## Shortcuts

- **The risks of trains and vehicles are still repeated** on each train and vehicle, and the MCP server recognises the repeats by comparing everything it reads of them. The deep version is card 2 of the [step before](2026-12-27-what-the-design-risks-touched-deepened.md): one list with indexes, as the drones have.
- **The new leg problems are codes** that `LegItCannotDrive` puts into words: card 4 of that same step.
- **A leg with two equal routes, both of which signals forbid,** still says "two routes of equal length" and gives no train risk, as before. The deep version: `RoutePrediction` says that signals forbid it before it says the routes are equal. Not now, because it needs an owner's decision: BR-A27 says nothing about a leg that is both.

## Technical choices to overrule

- **A truck station off the paths has no nearest station.** The risk already names the station it sits at, so `where` reads "at" that station without it.
- **A failed or pending family** in `get_findings_summary` is named, without its reason: the reason is in `get_design_risks_summary`.
- **With a `kind` given,** `risksNotChecked` is about that kind only, and about the family when nothing of it was checked.
- **The fuel moved into `where`:** "Coal Truck, refuelling with Coal at Coal Yard". The numbers are World's own: "needed" and "the belts could bring", in items/min. The web app shows them in the same sentence as before, not a second time as numbers.
- **`refuelsAt` in `find_vehicles`** follows World's order of the stations, not the order of the stops.
- **A train's name at the start of `where` gets a capital,** as a vehicle's already did.
- **The versions of the stored results stay** as this pull request already raised them.

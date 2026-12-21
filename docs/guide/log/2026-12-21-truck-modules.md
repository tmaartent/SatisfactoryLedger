# Where trucks go in the modules

Grilling on #388, branch `docs/388-truck-modules`. Docs only.

## What changed

- **`docs/adr/0037-…`**: an amendment for a fourth kind, `vehicles`, and for *fuel stop can't keep up*, the one risk that needs the flow analysis's supply.
- **#388**: a comment with the modules, their interfaces and what each hides. These seams are the trucks spec's.

## Why

The owner decided in two rounds where each concept the trucks touch lives, so that trucks deepen the modules the rails grew instead of copying them:

| Concept | Module | Interface |
|---|---|---|
| Vehicle path layout | `World.Domain/VehiclePaths/` (new) | `VehiclePathLayout`: networks, unused, `RouteOf(vehicle)`, intersection groups, `DockingNodeOf(station)` |
| Risk reports | the rails' report types under shared names | one generic report for rails and vehicles |
| Refuelling | `DroneRefuelling`, deepened | `FuelBurns` for drone ports and truck stations (BR-A28) |
| Save reading | `World.SaveFile` | a vehicle path part in the snapshot document, new snapshot version; the fork's `BP_FluidTruck_C` |
| Stored result | fourth kind `vehicles` | `VehiclePathLayoutDocument` → `World.Results` → `VehiclePathsResult` |
| Endpoints | `World` | `/vehicles`, `/vehicle-path-design-risks`; map shapes on request |
| Web | one risk choice for rails and vehicles; `seenPart` unchanged | |
| Tests | Truck Test World save as a fixture | save reader, each BR-A30 kind, stored-result guard |

## Shortcuts

- **The pipes' `DesignRiskReport`** stays apart from the shared report types the rails and vehicles will use. The deep version: one report module for pipes, rails and vehicles, so a kind order and its counts live in one place. Left for the next architecture review, by the owner's decision on #388.

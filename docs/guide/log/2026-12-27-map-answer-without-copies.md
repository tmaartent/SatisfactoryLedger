# The map answer is built without copies

**Kind:** other

Ticket #528 of spec #516, card 6 of the architecture review of 2026-12-27. A refactor: `/map` answers the same, and no stored result or version changes.

## What was built

- World's map module builds the rails' and vehicle paths' shapes as the map's answer, straight from the domain layouts: `Map/RailsOnTheMap.cs` (`MapRails.From`), `Map/VehiclePathsOnTheMap.cs` (`MapVehiclePaths.From`), `Map/MapPositions.cs` (a domain point as the answer's point).
- Gone: the twelve shape records of `World.Results` (`RailShapes`, `VehiclePathShapes` and their parts) and the two files that copied them into the answer (`RailShapesToMap`, `VehiclePathShapesToMap`).
- The rounding the stored results share stays in `World.Results`, as `RoundedPoint.Of`. It was `RailShapes.Answered`.
- `DocumentToLayout` is `public`, as `DocumentToVehiclePathLayout` already was: the map reads the layout itself.
- The existing map tests (`World.Tests`, `WorldMapApiTests`) are the safety net, unchanged.

## .NET points

- `internal` is per assembly (a project), not per package as in Java. `World` could not call `DocumentToLayout` in `World.Results` without it being `public` or `World` being named in `InternalsVisibleTo`.
- `track.Curve.Select(MapPositions.Of)` passes an overloaded method group; the compiler picks the overload from the element type, as Java does for `MapPositions::of`.

## Design

World's map module owns the map's shapes. Its interface is `MapRails.From(rail layout document)` and `MapVehiclePaths.From(vehicle path layout document, stations in the flow)`; it hides the domain layout, the networks' numbering and the rounding of what only the map shows. Deletion test: the shape records passed it in the wrong direction, since deleting them removed only copying. `MapVehiclePaths` is the one new record, the twin of `MapRails`: it holds what one layout gives the map.

## Shortcuts

- **The map converts a point twice.** `MapPositions` rounds a domain point to a `PointResult` and converts that with `RailsResultToResponse.PositionOf`. The deep version has the conversion from the contract's point to `TrackPosition` in a module both the rail answers and the map use, not at the end of the rail answers' file. Left there because #519 edits that file in the same run; a candidate for #529.

## Technical choices to overrule

- `RailsResultToResponse.PositionOf` is used where it is, not moved (the run's decision).
- The rounding is named `RoundedPoint.Of` and is `public`; the decimals of a heading, a yaw, a length and a rate that only the map shows moved to the map module.
- `DocumentToLayout` is `public` rather than `World` being added to `World.Results`' `InternalsVisibleTo`.

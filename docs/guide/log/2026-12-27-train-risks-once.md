# `/rails` answers each train risk once (#519, spec #516)

**Kind:** other

Card 1 of the architecture review of 2026-12-27, for the trains. The vehicles follow in #520.

## What was built

`/rails` has one list, `trainRisks`, in the order of the risk kinds. Each train points into it with `riskIndexes`, as a drone does in `/drones`. A risk of several trains is listed once, and each of its trains points at it. A train's `risks` and `riskCount` are gone, and the endpoint's description says how trains point at risks.

- **World:** `Rails/RailsResponse.cs`, `TrainResponse.cs`, `RailsResultToResponse.cs`, `RailEndpoints.cs`. The stored rails result already had this shape, so it and its version (5) are unchanged.
- **Web app:** the new `rails/rails.ts` turns the answer into trains with their risks (`railsOf`), and `rails/rail-analysis.ts` calls it once, as the answer comes in. Everything behind it still gets a train with its risks, and a shared risk is now one object. The Trains tab counts the risks it has.
- **MCP server:** `DesignRisks/TrainRisks.cs` reads by index, as `DroneRisks` does, and no longer compares risks as JSON. `sitsAt` and `tracks` are gone from its `TrainRiskResponse`: it kept them only to tell risks apart.
- **`scripts/agent/owner-counts.sh`:** it counts the one list. Its train risk counts are now per risk; a risk of three trains used to count three times. Don't compare them with counts from before this step.

The web app shows nothing new, so there's no new screenshot.

**The recorded answers** (`web/e2e/fixtures/api.json`) weren't recorded anew, since that changes every id in the file. World's code worked out the rail test world's answer, and a script put its list and indexes in place. It checked that every train is otherwise the same, that its indexes give exactly the risks it had, in the same order, and that the list is as long as the kinds' counts together (25).

## .NET points

- **`Distinct(ReferenceEqualityComparer.Instance)`** in the MCP tests' `IronWorldTrains` finds the risks that are the same object, as a Java `IdentityHashMap` would. Anonymous types compare by value, so two risks that look alike would otherwise become one. The comparer is already in the primer.
- **A method as the argument:** `rails.Trains.Select(TrainOf)` is Java's `map(this::trainOf)`. It works now that `TrainOf` needs only the train.

## Design

- **World's `/rails` answer owns who has which risk.** Its interface loses a count and the copies; the clients lose the question which copies are the same risk.
- **`rails.ts`** is new and small. Delete it, and each reader of a train's risks (the tab, the map, the 3D view, the risk choice) has to look indexes up. The generated `TrainResponse` is now read only there.

## Shortcuts

- **The stored `RiskCount` has no reader left in `src/`** (`World.Contracts/Rails/TrainResult.cs`). The deep version drops it from the stored result, since `RiskIndexes` already says it. Not now: the ticket keeps the stored result and its version as they are. For #529.
- **`FamilyRisks.EachOnce` still compares risks as JSON,** for the vehicles only. It goes in #520.

## Technical choices to overrule

- **The list is called `trainRisks`,** beside `trainRiskKinds` and `trainRisksNotCheckedBecause`; `/drones` says `risks`.
- **The web app's own types are called `Rails` and `Train`,** and the indexes are resolved while loading, so a risk stays the same object for as long as the answer does.
- **Within one kind the MCP server follows World's order,** no longer the trains' order. The spec allows it.
- **The recorded answers were converted by a script** instead of recorded anew, as said above.

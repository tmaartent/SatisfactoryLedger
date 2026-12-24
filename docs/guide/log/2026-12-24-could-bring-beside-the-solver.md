# What a fuel stop's belts could bring, beside the solver (#458)

Card 7 of the architecture review of 2026-12-24, part of spec #449. The code moves only: every figure, every reason for *unreliable* and the analysis version (`AnalysisDocument.CurrentVersion`, 18) stay as they were. `World.Simulation.Tests`' guard on the stored analyses passes without the fixtures being written anew.

## What was built

What a fuel stop's belts **could bring** (BR-A30) was worked out inside `World.Domain/Flow/Solver.cs`: a fuel stop field, a pass after settling, and fuel stop lookups. It is now a module beside the solver.

- **`Flow/FuelBelts.cs`** (new, internal): `FuelBelts.WhatTheyCouldBring(part, solver, settled)` finds the fuel stops of a part, the fuels each unknown source offers for a station down its line, has the solver offer once more with each splitter giving every output its turn, and reads what is offered on each fuel belt. It also says why a figure is unreliable (`WhyUnreliable`: unknown belt speed, mixed items, not settled). Moved from the solver: `FuelStops`, `FuelsFrom`, `FuelsAt`, `WhyUnreliable`, `BringsItsFuel`, `MixesItsFuel`, `ReachedBackFrom`.
- **`Flow/Solver.cs`**: loses `_fuelStops`, `WhatBeltsCouldBring` and the fuel stop lookups. Its one new internal seam is `OfferedInTurn(fuels)`: a forward pass with `Offering.TheTurnOfEach`, given per unknown source the fuels it offers, returning what is offered on each connection. `Run(maxSweeps)` → `PartResult` keeps its signature; `PartResult` loses `CouldBring`, which the solver no longer fills.
- **`Flow/SteadyState.cs`**: after `solver.Run`, asks `FuelBelts.WhatTheyCouldBring(part, solver, result.Settled)` and merges the answer into `FlowResult.CouldBring`, as it merged `result.CouldBring` before.
- **`Flow/Objects/FlowNetwork.cs`**: the network now gives what both the solver and `FuelBelts` need of its shape: `Into` and `OutOf` (the connections into and out of each node), `CanCarry` (what a connection carries, from both its ends) and `ReachedFrom` (the connections an unknown source's line reaches). These were the solver's private `_in`, `_out`, `_carries`, `CarriesOf` and `ReachedFrom`; moving them is what keeps the second module from copying them.
- **`Flow/Objects/FlowUnknownSource.cs`**: `Supplies(wanted)` and `Holds()`, the solver's static `SuppliedBy` and `HeldBy`, used by the solver's `AskedItems` and by `FuelBelts`.
- **`Flow/README.md`**: §2c and the table in §8 name `FuelBelts`, `OfferedInTurn` and the network's lookups.

## Tests

Every test passes unchanged in its body. One move:

- `FuelBeltFlowTests` (`tests/SatisfactoryLedger.World.Domain.Tests/FuelBeltFlowTests.cs`) → `FuelBeltsTests` (`tests/SatisfactoryLedger.World.Domain.Tests/FuelBeltsTests.cs`), all 15 tests, named after the module they test. They reach `FuelBelts` through `SteadyState.Of`, the only public way in: the module and the solver are internal, and `World.Domain.Tests` has no `InternalsVisibleTo`.

The guard `AnalysisFixturesTests` and `FuelStopsTests` in `World.Simulation.Tests` pass as they were.

## .NET points

- **A read-only view without a copy** (primer, *.NET basics*): `OfferedInTurn` returns the solver's `Dictionary<ItemId, double>[]` as `IReadOnlyList<IReadOnlyDictionary<ItemId, double>>`. `IReadOnlyList<out T>` is covariant, so no copy is made, as Java's `List<? extends Map<…>>` would allow. `FuelBelts` copies only the fuel belt's offer it keeps.
- **`internal` members on a `public` class**: `FlowNetwork` is public (the World module and the simulation build one), but `Into`, `OutOf`, `CanCarry` and `ReachedFrom` are `internal`: only `World.Domain` sees them, much as package-private members of a public Java class, with the assembly as the package (primer, *`internal` / `InternalsVisibleTo`*).

## Design

- **Owner:** `FuelBelts` owns *could bring* and its reasons; the solver owns the flow and the forward pass, which `FuelBelts` asks for once through `OfferedInTurn`. The network owns its own shape (what goes into and out of a node, what a connection carries).
- **Interface:** `SteadyState.Of` → `FlowResult.CouldBring` is unchanged. The solver's interface widens by one internal member, `OfferedInTurn`, the one seam the ticket allowed; `PartResult` narrows by `CouldBring`.
- **Deletion test:** deleting `FuelBelts` would put the fuel stops back into the solver, or spread them over `SteadyState`: it earns its keep. `OfferedInTurn` is a hypothetical seam (one adapter, `FuelBelts`); it is there because the pass needs the solver's forward machinery.
- **Bit for bit:** the fuels per unknown source are worked out before the pass instead of during it; they depend only on the network, so they're the same sets, built in the same order, and the stored analyses compare equal.

## Shortcuts

- **The forward machinery for the turn of each stays in the solver** (`Offering.TheTurnOfEach` in `Send` and `SendSorted`, `RoomForFuel`, `KnownBeltsCarry` in `SendAsked`). The deep version would have the solver know only "offer each in turn" and `FuelBelts` hand it the fuels' room; splitting `SendAsked` would take a second seam, which the ticket ruled out.
- **The simulation keeps its own copy of what a connection carries** (`World.Simulation/ItemsOnConnections.cs`, `CarriesOf`, `CarriedBetween`, `_out`). The network's `CanCarry` is `internal` to `World.Domain`, so the simulation can't ask it yet; the deep version makes it public on `FlowNetwork` and deletes the copy. Left for #459: this ticket moves only the solver's code.
- **An unreliable figure is not made better** (`2026-12-23-vehicle-risks-review-findings.md`): still open, as the owner decided.

## Technical choices to overrule

- **`PartResult` lost `CouldBring`** and `SteadyState` asks `FuelBelts` after `Run`, rather than the solver calling `FuelBelts` from `Run`: a solver that calls it would still know fuel stops exist.
- **The network's shape moved onto `FlowNetwork`** (`Into`, `OutOf`, `CanCarry`, `ReachedFrom`), worked out once in its constructor, and the unknown source's `Supplies`/`Holds` onto `FlowUnknownSource`, rather than copied into `FuelBelts`. Not seams into the solver, so within the ticket's one-seam rule.
- **The fuels go into the pass as a dictionary per unknown source** (`OfferedInTurn(fuels)`), rather than a callback the solver calls during the pass.
- **The test file is renamed after the module** (`FuelBeltsTests`), its cases unchanged, rather than tests written against the internal `FuelBelts` through a new `InternalsVisibleTo`.

# 2026-12-23 · Fuel stop can't keep up

Ticket #422 of spec #403, rule BR-A30, with the owner's three decisions of 2026-12-23. The Vehicles tab now says at which truck station the vehicles need more fuel than its belts could bring.

## What was built

- **The need** (`World.Domain/VehiclePaths/FuelNeeds.cs`): per vehicle its virtual length × 5 MJ ÷ its fuel's energy ÷ its time between docks, split evenly over the stops that can refuel it. When it isn't known, `FuelNeedUnknown` says why.
- **The fuel's energy** comes from the Catalog: `Item.EnergyMegajoules`, a new column with its migration. The import copies the energies of the vehicles' fuels into the snapshot, now version 20.
- **What the belts could bring** (`World.Domain/Flow/Solver.cs`, `CouldBring`): the flow analysis works it out per truck station and stores it, version 17. A stored analysis of an older version is worked out again. BR-A28's supply and findings don't change; the regenerated test analyses differ only in the version and the new figure.
- **The comparison** is made when `/vehicles` answers (`World.Results/VehiclePathResults.cs`, `WithTheFlow` and `WithoutTheFlow`). The stored `vehicles` result holds the needs, version 6. Without a flow analysis only this kind is *not checked*.
- **The Vehicles tab** shows the fuel, the need, what the belts could bring and each vehicle's share.

**On the Truck Test World** f1 needs 24.78 Coal a trip, as its screen showed. The working routes aren't flagged, with both figures known:

| Station | Needed a minute | Could bring a minute |
|---|---|---|
| IO IN, IO OUT | 0.062 | 600 |
| E1 IN | 0.126 | 600 |
| r1 IN | 0.170 | 599.27 |
| r2 in | 0.142 | 599.27 |

The first version said E1's belts could bring almost nothing: another consumer on that line takes everything, and the solver offered the station what was left. A splitter gives each output its turn, so the figure now counts that turn.

## Points worth noticing

- **`_offeringFuel`, a private field set around one call,** changes what `Forward()` does for that pass. The solver is made anew per part and used by one thread, so this is safe, as in a Java object that isn't a shared Spring bean.
- **`settled with { CouldBring = … }`** adds the figure to an immutable record. The flows are copied before it, because `with` makes a shallow copy, as a Java record's canonical constructor would.
- **A tuple pattern, `(_offeringFuel, takes[k]) switch { (true, true) => … }`,** covers the four cases in one expression. Java 21 needs a record to match on for this.
- **`dotnet ef migrations add`** wrote the new column from the model, where Flyway wants the SQL by hand.
- **Two `extension` blocks in one class** fail the build (CA1708); see the primer.

## Design

- `FuelNeeds` owns the need and the comparison; `VehiclePathResults` only joins it to the flow analysis. Without `FuelNeeds`, the formula, the split and the five reasons would land in the result mapping.
- The flow analysis owns what a belt could bring. Its interface grows by one figure per truck station.
- `VehicleRisks.Find(layout)` keeps its interface: this kind can't be found from the layout alone.

## Shortcuts

- **The spare figure is one forward pass after the sweeps**, inside `Solver`, switched by a field. The deep version is a pass that takes its own way of offering as a parameter. The solver's passes would all have to change for it. Done in [the review's findings](2026-12-23-vehicle-risks-review-findings.md).
- **On a plain splitter with mixed items** the offer is divided by the mixture, so the figure can be too low. [The review's findings](2026-12-23-vehicle-risks-review-findings.md): the figure now says it is unreliable, and why.
- **A source that reaches the station only over belts of unknown speed** still offers no more than the burn reading. [The review's findings](2026-12-23-vehicle-risks-review-findings.md): the figure now says it is unreliable, and why.
- **A part of the flow that didn't settle** gives its figure without saying it is approximate. Done in [the review's findings](2026-12-23-vehicle-risks-review-findings.md).
- **The page doesn't ask again** after `/vehicles` answered, so *still being worked out* stays until a reload. Done in [the review's findings](2026-12-23-vehicle-risks-review-findings.md).

## Technical choices to overrule

- **"All it was offered" at a splitter is the station's even turn** beside the other outputs, not the whole belt.
- **Two truck stations on one belt** each count the same spare supply.
- **An empty container, or one that holds only something else, still counts as able to bring the fuel**, as the flow analysis already assumes. The source container of the Truck Test World's working routes reads as empty.
- **A station filled by hand, without a belt, could bring 0**, so it has the risk.
- **A belt that brings only another fuel than the vehicles burn** counts as 0.
- **Vehicles with different fuels at one station**, or another fuel in its slot, make the station *not checked*. BR-A30 doesn't name this case.
- **A vehicle whose own fuel isn't known** falls under "no fuel energy", and a snapshot too old to know a stop's fuel has its own reason.
- **A vehicle that stops twice at one station** has two shares there, added up.
- **An existing database** needs the Catalog imported again and then the save, before the energies are known.
- **Rates in the tab have two decimals.**
- **The recorded answers for the page test** weren't made with `record-e2e.sh`, because the owner's app held its port. The four `/vehicles` answers were taken from this branch's API in an integration test on the same saves and put into `api.json`; the difference is only the new kind and `fuelStop`. The page test sets the risk itself in the answer, since no route of the save has it.

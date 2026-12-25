# Drone risks: a crowded port (#481)

The sixth drone risk (BR-A31): a port whose one dock is asked for more than 100% of the time. It needs the speed of the fuel each drone flies on, which the ledger didn't have.

**Import the game file again before a save.** The Catalog in the database has no speeds until then, and a snapshot copies what the Catalog holds at that moment. A save imported before that says *not checked* for this kind at every port a drone uses.

## What was built

- **The Catalog** gives a drone fuel a speed in metres per second. The game file doesn't hold it, so it comes from a table of seven fuels in our code, `SpeedsInTheDronesBlueprint`: the name says where the figures come from. A fuel that isn't in it has no speed.
- **The snapshot** copies the speed next to the energy. The field is optional, so older snapshots stay readable and the snapshot version stays the same.
- **`DroneLayout.DockUseOf(port)`** answers how busy a dock is. The trips are computed, never taken from the latest one, which already contains the queueing. The two provisional times, 51 s and 102 s, are constants in `DockUse` and nowhere else.
- **Not checked is per port:** one line for each, naming the drone and whether its fuel or only that fuel's speed is unknown. When the other drones alone pass 100%, the port is crowded and the figure says *at least*.
- **A drone risk has numbers now:** how many drones, and how busy the dock is. The stored result is at version 4 and the drones document at version 3, so stored drones are worked out again.
- **On the page:** a colour, the figures with the chosen risk, and *Not fully checked* above the rows, with the component the vehicles use.

**No migration.** `dotnet ef migrations has-pending-model-changes` finds none: the fuels are one `jsonb` column. A trial migration had an empty `Up` and `Down` and added one line to `CatalogDbContextModelSnapshot.cs`, so it was thrown away. The next Catalog migration will bring that line along.

**The saves**, counted with the speeds in the Catalog by a test that was thrown away:

| Save | Drones | Ports | Crowded | Not checked | Busiest dock |
|---|---|---|---|---|---|
| `Clean Stop.sav` (a copy) | 16 | 28 | 0 | 0 | 69% |
| `Development.sav`, `Generators.sav` | 0 | 1 each | 0 | 0 | none used |
| Pipe, Rail and Truck Test World | 0 | 0 | 0 | 0 | none used |

**The spec expected 52%, not 69%.** The busiest dock is *Copper Powder - Consumer*, with three drones. The third has energy left but no active fuel. The spec's count left it out; the rule takes its speed from the energy it has left. Without that drone the busiest is *Aluminium Ingots - Production* with 51.57%, which is the spec's figure.

**The recording:** the kind was added to the four `/drones` answers in `web/e2e/fixtures/api.json` by a script, with a count of 0, as in #480. None of them holds a drone with a flight.

## .NET points worth noticing

- **A new property inside a `jsonb` collection needs no migration.** EF Core compares tables and columns, and the column stays. A row stored without the property reads it back as `null`, as Jackson does for a missing field, so the property has to be nullable.
- **A `private const` in a record** can stand next to its positional parameters. It is Java's `private static final`, filled in at compile time.
- **`init` with a default** (`DroneRisk.Numbers`) lets the kinds without numbers leave it out: `new DroneRisk(…) { Numbers = … }`. A Java record would need a second constructor.

## Design

- **`DockUse`** hides the formula and its two times. Callers ask `IsCrowded`, `IsChecked` and `Percent`. When the Drone Test World (#470) has measured the times, only this file changes.
- **`DroneLayout`** hides which fuel counts: the burnt one, then the one with energy left, then the one in the slot where the drone refuels.
- **The sum is an exact `Rate`,** so a dock at exactly 100% isn't crowded because of rounding. `Percent` is a `double`, only for showing.

## Shortcuts

- **The drone risks borrow `DesignRiskNumber` from the pipes' namespace,** which now also carries a percentage. Its place is with the shared risks.

## Technical choices to overrule

- **A drone with energy left of several fuels** flies at the speed of the one it has most of.
- **A drone that stays home** isn't counted at its port's dock.
- **The last line of *not checked*** says to import the game file and then the save again. It appears only when a fuel is known but its speed isn't.
- **The risk's text says the times are lowest estimates,** so the dock can be busier than the figure.
- **Red `#ff5252`** from the prototype is also close to the red of *Bottleneck* in the map's legend. A flight is a bent line with an arrow and a bottleneck is a belt, so the shape tells them apart.

## Tests

- `CrowdedPortTests` (new): just under, at and just over 100% with the port's own drone, each step of which fuel counts, and an unknown speed with and without the others passing 100%.
- `SatisfactoryTranslatorTests`, `DronePortTests`, `CatalogQueriesTests`: the speeds from the game data to the Catalog's answer.
- `DronesInTheSnapshotTests`: the copied speeds, and a snapshot without them giving *not checked*.
- `DronesResultTests` and its fixture at version 4; `WorldDronesApiTests`: the kinds of the endpoint.
- `drones-tab.spec.ts` and `e2e/drones.spec.ts`: the colour, the figures and the reasons.

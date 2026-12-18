# A tool that prints what a save holds of trucks

From the wayfinder map #379, ticket #383 "A truck test world". The owner asked for it, to see what the Truck Test World saves before our reader reads vehicles. Branch `chore/save-trucks`.

## What was built

- **`tools/SatisfactoryLedger.SaveTrucks`**, a console tool beside `SaveTrains` (ADR-0015: tools run by hand, never part of the app). For each truck and fluid truck station it prints the name, the fuel slot, the saved per-vehicle records (`mVehicleTracking`) and its docking node (network, paths arriving and leaving); for a docking node no path joins, the nearest other path node and how far. For each vehicle it prints its identifier as saved, its stops resolved to station names, its fuel tank, and where it is docked when it is. The game leaves a property at its default value out of the save (no error, not docked), so the tool prints only what's there, and its help says so. `--all` prints every saved property of those objects.
  - `SaveContents.cs` reads the save with the parser fork and finds stations, their identifiers, vehicle identifiers and inventories.
  - `SavedValue.cs` writes any saved value on one line. The parser reads the 1.2 structs it doesn't know (`DockingStationVehicleTracking` among them) as generic property lists, so this walks them by reflection instead of naming each type.
- **`scripts/agent/save-trucks.sh <save> [--all]`**, or `--game "<session>"` for the newest save of that session, autosaves included. The page-evidence skill points at it, as it does at `save-trains.sh`.

## What it showed on the Truck Test World

- **22:59, right after the truck refuelled from an empty tank at IO IN** (the file has since been overwritten; the ledger kept it as snapshot `01a28b2a`): IO IN's record for the truck held **100 fuel per dock and 49.4 s between docks**, which is 121.4 per minute. The station screen showed 121.
- **23:03, four minutes later:** the same record held **6.25 fuel per dock** (49.4 s between docks, so about 7.6 per minute). 100 to 6.25 is four halvings, so the average looks like it halves on every dock without a refuel. Unconfirmed: the screen wasn't read at 23:03.

So `AverageFuelConsumptionPerDock` counts **items**, the screen's number matches the record at least once, and a refill from an empty tank fades out in a few laps. Whether it settles on what the truck burns is still open on #383.

## .NET points

- **Reflection over unknown types** (`SavedValue.WriteMembers`): `GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)` and `GetValue`, as Java's `getClass().getMethods()` plus `invoke`, or what Jackson's bean serializer does. It's fine in a tool. In product code the reader names each property it reads, so a renamed property fails a test instead of printing something else.
- **A `switch` expression with type patterns** picks how to write a value (`TextProperty text => …`, `IEnumerable items => …`): Java 21's pattern `switch`, where the first matching arm wins, so the specific types come before `IEnumerable`.

## Design

A tool, not a module: nothing in the app changes. The reader (`World.SaveFile`) will read these records when the trucks' spec builds it. This tool only checks what's there.

## Shortcuts

- **Reading the save is copied from `SaveTrains`** (`Read`, the lookup by path, `TypeOf`). Two hand-run tools, each standalone (ADR-0015); a shared tools library would be the deep version, but two copies of fifteen lines don't pay for one yet.

- **The tool walks properties by reflection** instead of reading them by name. That's deliberate for an exploration tool, and doesn't need deepening.

## Technical choices to overrule

- A new tool beside `SaveTrains` rather than growing `SaveTrains` into a general save dump: they answer different questions about different test worlds.
- No tests for the tool, as `SaveTrains` has none.

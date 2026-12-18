# A tool that prints what a save holds of trucks

From the wayfinder map #379, ticket #383 "A truck test world". The owner asked for it, to see what the Truck Test World saves before our reader reads vehicles. Branch `chore/save-trucks`.

## What was built

- **`tools/SatisfactoryLedger.SaveTrucks`**, a console tool beside `SaveTrains` (ADR-0015: tools run by hand, never part of the app). For each truck and fluid truck station it prints the name, the fuel slot and the saved per-vehicle records (`mVehicleTracking`). For each vehicle it prints its identifier (name, stops, autopilot, error), its stops resolved to station names, its fuel tank and where it is docked. `--all` prints every saved property of those objects.
  - `SaveContents.cs` reads the save with the parser fork and finds stations, their identifiers, vehicle identifiers and inventories.
  - `SavedValue.cs` writes any saved value on one line. The parser reads the 1.2 structs it doesn't know (`DockingStationVehicleTracking` among them) as generic property lists, so this walks them by reflection instead of naming each type.
- **`scripts/agent/save-trucks.sh <save> [--all]`**, or `--game "<session>"` for the newest save of that session, autosaves included. The page-evidence skill points at it, as it does at `save-trains.sh`.

## What it showed on the Truck Test World (saved 22:59)

IO IN saved one record for the truck: **100 fuel per dock, 49.4 s between docks**, which is 121.4 per minute. That's the 121 per minute the station screen showed right after the truck refuelled from an empty tank. So `AverageFuelConsumptionPerDock` counts **items**, and the screen's number is this record. It doesn't show what the truck burns (0.76 per minute on the truck's own screen).

## .NET points

- **Reflection over unknown types** (`SavedValue.WriteMembers`): `GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)` and `GetValue`, as Java's `getClass().getMethods()` plus `invoke`, or what Jackson's bean serializer does. It's fine in a tool. In product code the reader names each property it reads, so a renamed property fails a test instead of printing something else.
- **A `switch` expression with type patterns** picks how to write a value (`TextProperty text => …`, `IEnumerable items => …`): Java 21's pattern `switch`, where the first matching arm wins, so the specific types come before `IEnumerable`.

## Design

A tool, not a module: nothing in the app changes. The reader (`World.SaveFile`) will read these records when the trucks' spec builds it. This tool only checks what's there.

## Shortcuts

- **The tool walks properties by reflection** instead of reading them by name. That's deliberate for an exploration tool, and doesn't need deepening.

## Technical choices to overrule

- A new tool beside `SaveTrains` rather than growing `SaveTrains` into a general save dump: they answer different questions about different test worlds.
- No tests for the tool, as `SaveTrains` has none.

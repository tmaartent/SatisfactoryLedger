# Trains by name through the MCP server (#508, spec #500)

## What was built

**`find_trains(name, limit?, snapshotId?)`** finds trains by the name the game shows, or part of it, in any case. Per train:

- its locomotives and freight wagons, its length and whether it's two-headed;
- `stops`: its timetable stops in order, by train station name;
- `legs`: each leg it can drive, from station to station, with its length in metres;
- `cannotDrive`: each leg it can't, with why ("no path", "unpredictable: two routes of equal length", "the train station is gone");
- `risks`: its train risks in the one shape, the worst order first, also those where another train holds it up.

Several matches are all given, up to the limit (5 by default). `total` counts them all, and `leftOut` says how many the limit cut off. A name that matches nothing gets an error with the closest names.

Files:

- `src/SatisfactoryLedger.Mcp/Names/NameSearch.cs`: the new owner of name matching, which `find_vehicles` and `find_drone_ports` will use too.
- `src/SatisfactoryLedger.Mcp/Tools/LookupTools.cs`: the tool.
- `src/SatisfactoryLedger.Mcp/Answers/`: `Found<T>`, `TrainAnswer`, `LegAnswer`, `LegItCannotDrive`. `Wording` moved here from `DesignRisks/`, since answers outside that module name stations too.
- `src/SatisfactoryLedger.Mcp/DesignRisks/`: `DesignRiskFamilies.RisksOf(train, rails)`.
- `src/SatisfactoryLedger.Mcp/LedgerApi/`: `WorkedOut<T>.OrThrow`, and the train's cars, stops and legs.
- `src/SatisfactoryLedger.Mcp/Catalog/GameData.cs` now matches names through `NameSearch`.
- Tests: `FindTrainsTests.cs`, and one in `MachineToolsTests.cs` for the closest names of an item.

## .NET points

- **.NET has no edit distance built in,** and neither has Java: `NameSearch.EditsBetween` is the textbook Levenshtein distance over one row.
- **A generic record as a tool's answer:** `Found<TrainAnswer>` is written as plain JSON, with the type argument known at run time. In Java the argument is erased, and Jackson needs a `TypeReference` to read one back.
- **`OrderByDescending(bool)`** puts `true` first, since `false < true`. Java's `Comparator.comparing` on a `Boolean` sorts the same way.

## Design

- **`Names/NameSearch` is new and owns name matching:** a part of the name, in any case, an exact name first, the limit, and the closest names on a miss. Without it, three lookup tools and `GameData` would each hold a copy. `GameData.Find` was the first copy: it still wants exactly one item or building, but the matching and its errors are `NameSearch`'s.
- **`DesignRiskFamilies` widens by one call,** the third the spec names: word the risks of one train. `TrainRisks.Of` words both the whole family's and one train's, so there is one wording.
- **`WorkedOut<T>.OrThrow`** holds the "still being worked out" and "couldn't be worked out" errors that `ListAsync` held, now that a second caller needs them.

## Shortcuts

- **`TrainAnswer` knows the API's words** for a car's kind and a leg's problem, as `MachineFacts` does for a machine's limit. The deep version: World answers the reason as text, as it does for risk kinds.

## Technical choices to overrule

- **The limit is 5** when left out, since each train comes with its whole route and risks.
- **An exact name comes first,** and then the others that hold it, by name: "Train 2" before "Train 20".
- **An empty name matches every train,** up to the limit.
- **The closest names** are the 10 with the fewest typing errors, against the whole name or one word of it.
- **`find_machines`, `get_recipes` and the trace tools** give the closest names on a miss too. Before, they only said to use the name the game shows. `find_items` puts an exact name first.
- **The legs are a list of their own** beside the stops, as the API gives them, instead of a length on each stop: a leg it can't drive has no length.
- **Which way a car faces** isn't given; `twoHeaded` says what matters for docking.
- **A snapshot whose trains weren't read** says so in the error, with World's own reason.

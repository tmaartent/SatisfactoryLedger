# World words a leg's problem and a vehicle's type (#523, spec #516)

**Kind:** feature

Card 4 of the architecture review of 2026-12-27. The web app and the MCP server each had their own words for why a leg can't be driven, and the MCP server passed a vehicle's type on as a code (`fluidTruck`). World now answers the text beside the code, and both copy it.

## What was built

| Problem | Was, in the web app | Was, in the MCP server | Now, everywhere |
|---|---|---|---|
| no way | no way there | no path | no path |
| tie | two routes (vehicles: ways) of equal length | unpredictable: two routes of equal length | two routes of equal length, so not predicted |
| station gone | its train station is gone | the train station is gone | the train station is gone |

- **World's domain** has the texts: `Rails/LegProblemWording.cs`, `VehiclePaths/VehicleLegProblemWording.cs` (which takes the trains' texts) and `VehiclePaths/VehicleTypeName.cs`.
- **The answers:** in `/rails` a leg has `problemText` beside `problem`, and a leg without a route `whyText` beside `why`. In `/vehicles` a leg has `problemText` and a vehicle `typeName`. In `/map` a path's verdict has `vehicleTypeName`, and a vehicle that stops at a truck station `typeName`.
- **The stored results are unchanged.** The text is added when World answers, so no version goes up and nothing is worked out again.
- **The MCP server:** `LegItCannotDrive` lost its translation, and the server's copies of the shapes read only the text, so it has no code to pass on. `find_vehicles` now says *Truck*, not *truck*.
- **The web app:** `trains-tab.ts`, `vehicle-details.ts` and `vehicle-path-facts.ts` lost their texts. A leg in the Trains tab reads "A → B: two routes of equal length, so not predicted", as in the Vehicles tab.
- **Docs:** BR-A27 quotes the new line.

**The recorded answers** (`web/e2e/fixtures/api.json`) weren't recorded anew, since that changes every id. A script put World's texts beside the codes; the diff has nothing else.

**Page tests:** the journeys of the Trains tab (`rails.spec.ts`) and the Vehicles tab (`vehicle-paths.spec.ts`) assert the new lines. One line of text differs, so there's no new screenshot.

## .NET points

- **An extension property on an enum:** `problem.Wording` reads like a method on a Java enum constant. A C# enum is only a named number and can't have members, so the text sits in an `extension(LegProblem problem)` block beside it.
- **`problem?.Wording`** is `null` when there is no problem, as `Optional.map` would be empty.
- **`using static` on a class of extensions** brings in only that class's extensions. It is new in the primer.

## Design

- **World's domain owns the wording,** as it owns the titles of the risk kinds. The answers get wider by one text per code; the clients lose three tables and a translation.
- **Deletion test:** without `LegProblemWording` the texts would be back in the web app and the MCP server, where they had drifted apart.

## Shortcuts

- **The Trains tab knows which problems a train risk already explains** (`shownByTheirRisk` in `trains-tab.ts`, two codes). The deep version has World say so on the leg. Not now: the ticket asks for the text beside the code, and only this tab leaves legs out.
- **The domain has two enums for a leg's problem,** the vehicles' a subset of the trains' under another name (`Tie` for `EqualRoutes`). One enum would change the stored vehicles. Now only the texts are shared.

## Technical choices to overrule

- **Two texts the owner didn't give** are the MCP server's, moved to World unchanged: *station unreachable with signals: there is a way, but the signals don't let the train take it* and *invalid locomotive placement: the train can't drive itself*. Only `find_trains` shows them; the Trains tab leaves those legs to their risk.
- **The Trains tab's line is "A → B: text",** without *not predicted* in between, which the tie's text now says itself. A leg with *no path* no longer says *not predicted*.
- **A field of its own for each text** (`problemText`, `whyText`, `typeName`, `vehicleTypeName`), beside the code, rather than an object of code and text: nothing that reads the code changes.
- **`/map`'s vehicles have no `typeName`:** the page takes a vehicle's type from `/vehicles`, and `/map`'s code only gives the size of its box in 3D.
- **A nameless vehicle at a truck station** still goes by its type, now with World's name for it.

# Passing siding too short

The third train risk kind (BR-A27, ticket #290 of spec #273): a train too long for a **passing siding** on its route, whose tail then holds the single track the oncoming train needs.

## What was built

- **`PassingSidingRoom.Risks`** (World.Domain, `Rails/`, internal), concatenated in `TrainRisks.Find`. Along each leg (with #289's `RouteSteps`), a passing siding is where the route leaves a **switch** onto one of its branches, stays on that **run of track**, and comes back onto the trunk at a second switch, while another branch of the first switch runs to another branch of the second: two tracks side by side between two switches. The track either side (the runs the two switches' trunk ends lie on) must be **two-way track**: no signal on it, or a point signalled both ways.
- **The room** runs from the first signal the train passes from the front on its way into the siding (its entry signal) to the next signal it passes (its exit signal), or to its own stop when it docks in the siding: `RouteSteps.LastOfRoom`, now shared with `PathSignalRoom`. A train longer than the room gets the risk.
- **The kind** `PassingSidingTooShort`: order *can lock*, source "Satisfactory Wiki, Train Signals: Tracks". The risk sits at the entry signal (`TrainRiskSite.Signal`), with its leg, the room's tracks and the numbers *train length* and *room*.
- **The Trains tab** shows it as #289 made it: "Signal at x, y · train length: 32 m · room: 12 m".
- **Recorded answers**: the new kind row added to both rails answers in `web/e2e/fixtures/api.json` after `tooLongAfterPathSignal`, by the same script as #289. The Playwright fixture's *Long Haul* gains a passing siding risk (count 3), asserted with its numbers in the Trains journey.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/PassingSidingRoom.cs`, `RouteSteps.cs`, `PathSignalRoom.cs`, `TrainRiskKind.cs`, `TrainRiskKinds.cs`, `TrainRisks.cs`; `api/openapi.json`; `web/e2e/rails.spec.ts`, `web/e2e/fixtures/api.json`. Tests: `World.Domain.Tests/Rails/PassingSidingTooShortTests.cs`.

## .NET points worth noticing

- **An `out` variable in an `||` chain**: `!switchAt.TryGetValue(end, out Switch? entering) || !entering.Branches.Contains(…)` uses `entering` on the right, and after the `continue`, because the compiler follows which side ran (primer, .NET basics). Java has no `out` parameters: a `Map.get` and a null check.
- **A local function over a captured lookup**: `bool TwoWay(int run) => !points[run].Any() || …` inside `Risks` reads `points` from the method; an `ILookup` answers an empty list for a key it doesn't hold, where Java's `Map.get` gives null.

## Design

- **Owner:** World.Domain's rail layout, beside `PathSignalRoom`; `TrainRisks.Find`'s interface is unchanged, the kind is one finder more.
- **No new public type**: the passing siding is found where it's used. If a later kind or the map needs sidings themselves, it moves out.
- **`RouteSteps.LastOfRoom`** moved the room's end out of `PathSignalRoom`, so both rooms end the same way.

## Technical choices to overrule

- **Two-way either side** reads the glossary: the run on each trunk side has no signal, or a point with signals facing both ways. A run with a signal facing one way only is one-way, and its sidings aren't checked.
- **Side by side** means the other branch's run meets the second switch too; the tracks' positions aren't compared.
- **A siding without a signal on the train's way into it** gets no risk: a train can't wait in it.
- **The entry signal** is the first passed from the front on the siding's run, the switch's own point included; the room may end before the second switch if another signal stands in the siding.
- **Kind title and source**: "Passing siding too short", source the wiki's Train Signals: Tracks (where two-way track with sidings is described).
- **The recording edited by script**, as for #289.

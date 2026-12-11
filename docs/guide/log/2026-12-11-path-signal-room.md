# Too long after a path signal

The second train risk kind (BR-A27, ticket #289 of spec #273): a train whose tail stays in the junction when it stops after a path block, and the map's white and red outline that shows where it stands.

## What was built

- **`PathSignalRoom`** (World.Domain, `Rails/`): for each leg of a train's route, wherever the train passes a **block signal** from the front out of a **path block**, the **room** runs from that signal to the next signal it passes, or to its own stop. Room is the sum of the whole tracks in between: a signal sits at a track end, and the stop's train station track counts to its far end, where the train's front stands when docked.
- **`PathSignalRoom.Of(layout, train, route)`** returns one `TrainStanding` per such signal: the signal, the room's tracks and metres, where the stopped train **stands** (its length back from the end of the room, at most the room) and its **tail** (the rest, back from the signal into the path block and on, up to the start of the leg). Each piece is a `RouteStretch`: a track and metres along it from its end 0.
- **`RouteSteps`** (internal) walks a leg's tracks with the end each is entered by, so it knows which signals are passed from the front (`Guarded` end left, `Observed` end entered) and can measure stretches back along the route. #290 builds on it.
- **The kind** `TooLongAfterPathSignal`: a value in `TrainRiskKind`, a row in `TrainRiskKinds.Of` (order *can lock*, source "Satisfactory Wiki, Train Signals: Path Signal") and `PathSignalRoom.Risks` concatenated in `TrainRisks.Find`. The risk sits at the signal (`TrainRiskSite.Signal`, new), with its leg, the room's tracks, the numbers *train length* and *room* in metres, and the signal's place.
- **`GET …/rails`**: each train gains `afterPathBlocks` (signal, room, stands, tail); `trainRiskKinds` gains the new row.
- **The Trains tab** names a risk at a signal "Signal at x, y" and lists every risk's numbers after its place ("train length: 64 m · room: 40 m").
- **The map** draws, for the chosen train, each standing over its route outline: **white** where the train stands, **red** where its tail is (`route-stands`, `route-tail`). `stretchLine` cuts a track's sampled line at two lengths along it.
- **Recorded answers**: the new kind row was added to both rails answers in `web/e2e/fixtures/api.json` (neither test world holds trains, so that is the whole change), by a script inserting the row as the API writes it, after `invalidLocomotivePlacement`. The Playwright fixture's *Long Haul* gets two standings: one after its first path block that doesn't fit (white over block 4, red back over blocks 3 to 1), and one edited to fit (white only): its line's blocks are all shorter than the train, so that room of 40 m is set by hand.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/PathSignalRoom.cs`, `RouteSteps.cs`, `RouteStep.cs`, `RouteStretch.cs`, `TrainStanding.cs`, `TrainRiskKind.cs`, `TrainRiskKinds.cs`, `TrainRiskSite.cs`, `TrainRisks.cs`; `src/Modules/World/SatisfactoryLedger.World/Rails/SnapshotRails.cs`, `TrainResponse.cs`, `TrainStandingResponse.cs`, `RouteStretchResponse.cs`; `api/openapi.json`; `web/src/app/world/rails/rail-layer.ts`, `route-stretch.ts`, `trains-tab.*`; `web/e2e/rails.spec.ts`, `web/e2e/fixtures/api.json`. Tests: `World.Domain.Tests/Rails/TooLongAfterPathSignalTests.cs`, `World.Tests/RailsTests.cs`, `route-stretch.spec.ts`, `trains-tab.spec.ts`.

## .NET points worth noticing

- **`is not { Kind: SignalKind.Block } signal`, then `continue`**: the variable declared in a negated pattern is definitely assigned after the `if`, because the only way past is the pattern matching (primer, .NET basics). Java 21's `if (!(o instanceof Signal s)) continue;` scopes `s` the same way, but can't check a property inside the pattern.
- **A tuple as a dictionary key**: `Dictionary<(TrackEnd Leaving, TrackEnd Entering), Signal>` uses a value tuple of two records as the key; both have value equality, so no key class is written. Java needs a `record Key(TrackEnd leaving, TrackEnd entering)`.
- **`Skip(step).Take(n)`** cuts a slice of a list lazily, like Java's `stream().skip(step).limit(n)`.

## Design

- **Owner:** World.Domain's rail layout, beside `TrainErrors`. `TrainRisks.Find` keeps its interface; the kind is one more finder joined in.
- **`PathSignalRoom.Of` is public** because the rails endpoint draws the standings of every path block exit, fitting or not, which the risks alone don't carry. Deletion test: without it the endpoint would walk the route again to find where the train stands.
- **`RouteSteps`** holds the walk along a leg with entry ends and signals passed; it is the second place that needs a direction per track (after the route prediction, which keeps it internal to its search), and #290's siding room needs the same walk.

## Technical choices to overrule

- **The docking end is the far end of the stop's train station track**, where a docked train's front stands: the room to its own stop counts the whole station track. The other reading, the end it enters by, would make every room ending at a stop one station track shorter.
- **The room is counted in whole tracks** between signals (a signal stands at a track end), so it ends at the next signal passed from the front, path or block, whichever comes first.
- **The tail stops at the start of the leg**: a train longer than everything back to the station it left is drawn red only that far.
- **Only a block signal ends a path block chain**: a path signal after a path block continues the chain and is not checked, as BR-A27 says.
- **A signal's place** is where it stands in the save, or else the track end it observes.
- **The outline** is drawn over the route outline at the same weight: white `#ffffff`, red `#e53935`; a standing where the train fits draws white only.
- **Numbers on the Trains tab** read "name: value unit" after the place, the rail design tab's style.
- **The recording edited by script**, not recorded anew (as #288 did, for the same reason: neither test world has trains, and the dev database doesn't hold them).
- **The fitting standing in the Playwright fixture is set by hand** (room 40 m on a 6 m track), as named above.

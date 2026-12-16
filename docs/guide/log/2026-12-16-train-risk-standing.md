# 2026-12-16 · A train risk carries where its train stands

Slice 6 of the spec *Deepening the rail modules* (#343), ticket #350; card 3 (#333). Branch `feat/350-train-risk-standing`, on the integration branch `feat/343-deepening-rail-modules`. Visible only on a world where one signal has two rooms: each risk now draws its own standing. The test worlds have no such signal, so nothing they show changes.

## What was built

- **Domain.** `TrainRisk` gets a `Standing` (`TrainStanding?`, an `init` property beside `HeldUp`). `TrainStanding.RisksOf`, which groups the trains that don't fit by signal and room, now takes the standing of the longest train, and of its standings there the first one found, which is the first in timetable order (the rooms are found leg by leg). Before, the risk's room and place came from whichever train came first in the group. The risk still names a leg only when every train stands there on one leg, and its train list keeps every train, longest first.
- **One pass.** `PathSignalRoom` and `PassingLaneRoom` lost their public per-train `Of(layout, train, route)`. `Risks` already found the standings and the risks in one pass, so only the extra call went. Both are now `internal`.
- **Stored result and answer.** `TrainRiskResult` and `TrainRiskResponse` gain `Standing` (`TrainStandingResult?` / `TrainStandingResponse?`, `null` for every other kind). `TrainResult` and `TrainResponse` lose `AfterPathBlocks` and `InPassingLanes`, and `RailResults` no longer works out each train's standings. The result stays on version 2 (#347 raised it within this spec).
- **Web.** `railsOnTheMap`'s `shownOfTrainRisk` hands the layer the standing the risk carries. The lookup by kind name and signal in the risk's first train's lists is gone, and so is its need for the rails answer.

Files: `World.Domain/Rails/TrainRisk.cs`, `TrainStanding.cs`, `PathSignalRoom.cs`, `PassingLaneRoom.cs`; `World.Contracts/Rails/TrainRiskResult.cs`, `TrainResult.cs`; `World.Results/RailResults.cs`; `World/Rails/TrainRiskResponse.cs`, `TrainResponse.cs`, `RailsResultToResponse.cs`; `api/openapi.json`; `web/src/app/world/rails/rails-on-the-map.ts`; `web/e2e/fixtures/api.json`.

## How

- **Domain tests** (`DoesNotFitAfterPathSignalTests`): *two risks at one signal with different rooms each carry their own standing* (a block signal after a path block that watches two tracks, 40 m and 30 m, one train held on each), and *a risk carries where its longest train stands on the first such leg of its timetable* (an 80 m train whose timetable passes the signal on two legs: the risk names no leg, its standing is the West Yard → Coal Mine leg). The standing tests that called the per-train `Of` now read `risk.Standing`. Two tests went, *a train that fits stands at the far end of the room* (path signal and passing lane): a train that fits makes no risk, so that standing is no longer worked out or drawn.
- **Result tests** (`RailsTests`): the two per-train standing tests became *a train risk … is stored with where its train stands* and *a train risk is answered with where its train stands*, both on the passing lane fixture; the junction fixture went, as nothing else used it.
- **Module test** (`rails-on-the-map.spec.ts`): the train risk fixture carries the standing and the train has no lists; *highlights a picked train risk …, drawing the standing the risk carries* counts its two cars. It failed to build first, then passed.
- **Recorded answers** recorded again: `recording-diff.mjs` named only the Rail Test World's `GET …/rails`. A script compared it with the old one: with the two per-train lists taken out of the old answer and `standing` out of the new, the answers are equal, and each doesn't-fit risk's `standing` equals what the old lookup found (one path signal, two passing lane signals).

## Design

- **The module that owns the concept:** the train risks (`TrainStanding.RisksOf` builds the risk from its standings). The concept *where the risk's train stands* moved from a web lookup over per-train lists into the risk itself, so the result stores what the map draws, and the map draws what it's given.
- **Interfaces:** `TrainRisk` grows one property; `PathSignalRoom` and `PassingLaneRoom` shrink to their `Risks`. The wire loses two lists per train and gains one field per risk.
- **Deletion test:** nothing new to delete. `Standing` replaces two lists and a lookup that guessed.

## .NET points

| C# | Java / Spring |
|---|---|
| **`new TrainRisk(…) { Standing = standing }`**: an object initializer on a positional record sets the extra `init` property; the other `new TrainRisk(…)` calls compile unchanged (primer, *A positional record with an extra `init` property*). | A Java record would need a second constructor or a wither. |
| **A nullable record property on the wire** becomes `oneOf: [null, $ref]` in OpenAPI and `T \| null` in the generated TypeScript, so the web bridges it to an optional field with `?? undefined` (primer, *A nullable C# property reaches TypeScript as `T \| null`*). | Jackson writes `null` unless `@JsonInclude(NON_NULL)` leaves it out. |

## Technical choices to overrule

- **`Standing` is an `init` property, not a constructor parameter**, as `HeldUp` is: only the two doesn't-fit rules set it, and the three other `new TrainRisk(…)` calls stay as they are.
- **The risk's room and place now come from the longest train's standing** too, not from the first train found. At one signal and one room they are the same tracks, so nothing recorded moved.
- **`PathSignalRoom` and `PassingLaneRoom` became `internal`**, since nothing outside the Domain calls them any more.
- **The tests of a fitting train's standing were deleted**, not rewritten: no risk carries that standing, so nothing shows it.
- **`PickedRisk.standing` stays optional** (`standing?:`) and the module passes `risk.standing ?? undefined`, rather than widening the layer's type to take `null`.
- **The result tests use the passing lane fixture**, which makes a risk with one train; the junction fixture needs a second train held up by the tail to make one.

## Checks

`check.sh dotnet Rails` and `check.sh spec` on `rails-on-the-map.spec.ts` (12) in the loop; then `check.sh dotnet` ok, `check.sh web` ok, `check.sh e2e` ok (388 passed, 48 skipped).

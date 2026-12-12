# The train drawn where it doesn't fit

Issue #303 (on PR #302, spec #273, BR-A27): picking a *train doesn't fit after a path signal* or *train doesn't fit in a passing lane* risk on the Trains tab now draws the train itself, stopped where it waits, with the part that doesn't fit in red. The owner settled the issue's open questions first: the drawn train shows only for the picked risk and the white/red outline after each path block stays; a passing lane gets no outline when nothing is picked; the label is "10 m of the train sticks out".

## What was built

- **Spans in travel direction.** `TrackSpan` keeps `FromMetres` and `ToMetres`, but they now mean the rear and the front: `RouteStep.Span` swaps them when the train runs against the track (it entered at the track's far end), so `From` is past `To` then. Spans are listed front first, as before. The web no longer has to guess which end is the front, which the prototype did from how the spans joined.
- **Where the train stands in a passing lane.** `PassingLaneRoom` is restructured like `PathSignalRoom`: a public `Of(layout, train, route)` gives a `TrainStanding` for every passing lane on the route (it stands back from the room's far end, and its tail runs back from the signal into the lane, past the entry switch onto the single track), and `Risks` keeps those where the room is shorter than the train. Its lookups (route steps, runs, signal points, switches) are built once, in a private constructor.
- **The vehicles front first.** A `TrainStanding` carries the train's vehicles in the order they travel (`Train.FrontFirst`): as saved when the first is a locomotive facing forward, reversed when the train drives from a locomotive at its back facing backwards. Without it the map would draw a grey wagon at the front of a train driven from its back (found in review).
- **The API**: a train answers `inPassingLanes` beside `afterPathBlocks`, both lists of `TrainStandingResponse` (signal, room, stands, tail, vehicles front first).
- **Review clean-ups**: the risk both room finders built is `TrainStanding.RiskOf(kind, train)`, and the standing both build is `RouteSteps.StandingIn(leg, steps, room, train)`.
- **The map**: `RailLayer.highlight` draws a picked risk's standing train in a pane of its own (`rails-standing`, z 451, above the rails' 450). `carPieces` (`web/src/app/world/rails/standing-train.ts`) cuts the train into its cars, front first: 16 m each, half a metre off each end for the coupling, stands then tail. A piece on a tail span is outside the room, so the cutter needs no room length and no geometry. Locomotives (by the standing's vehicles, front first) are dark grey, wagons light grey, outside pieces red, each on a black casing. The label sits at the rear end of the tail and gives the tail's length. `shownOfTrainRisk` finds the standing by the risk's signal in the list that matches its kind. A picked standing train fits the map to zoom 3 (8 px a metre) instead of 1.
- **`spanLine`** draws a span with `from` past `to` by cutting it the other way and reversing the points, so the existing outline after each path block still draws.

Files: `World.Domain/Rails/RouteStep.cs`, `PassingLaneRoom.cs`; `World/Rails/TrainResponse.cs`, `SnapshotRails.cs`; `api/openapi.json`; `web/src/app/world/rails/standing-train.ts`, `rail-layer.ts`, `track-span.ts`; `web/src/app/world/map/map-page.ts`; `docs/domain/business-rules.md` (BR-A27's **Shown**). Tests: `DoesNotFitAfterPathSignalTests` (spans of a track laid backwards), `DoesNotFitInPassingLaneTests` (the standing, and a train that fits), `RailsTests` (the endpoint), `standing-train.spec.ts`, `track-span.spec.ts`, and the Trains journey in `web/e2e/rails.spec.ts`.

## .NET points worth noticing

- **A static class turned into a sealed class with a private constructor and a static factory method.** `PassingLaneRoom` was `internal static`; now `public static Of(...)` does `new PassingLaneRoom(layout).Of(train, route)`, and the instance holds the lookups it needs. That's the Java pattern of a private constructor behind a static method. One thing differs: C# lets the static `Of(RailLayout, Train, Route)` and the private instance `Of(Train, Route)` share a name, because overloads are resolved by parameter list whether static or not. Java allows the same, but it's rarer there.
- **`is not { } room`** in an `if` with `continue` binds `room` for the rest of the loop body (primer, "`is not { … } name` binds after the `continue`").
- **`[.. Vehicles.Reverse()]`** on an `IReadOnlyList<Vehicle>` is LINQ's `Enumerable.Reverse`, a reversed copy. On a `List<T>` the same call would pick `List<T>.Reverse()`, which reverses in place and returns nothing (primer).

## Design

- **Owner:** World.Domain's rail layout (the standings), World's rails endpoint (the response), the web's rail layer (drawing). `TrainRisks.Find`'s interface is unchanged. `PassingLaneRoom` and `PathSignalRoom` now have the same shape, a public `Of` and an internal `Risks`.
- **Deletion test** on `standing-train.ts`: without it, the rail layer would hold the car cutting inline. It's a pure function of spans and a car count, tested without a map, so it earns its file.
- **Both room finders build the same `TrainStanding`** from a room and the route steps (stands back from the room's last step, tail back from the step before its first). If a third kind needs it, that construction moves into `RouteSteps`.

## Technical choices to overrule

- **The span's meaning changed rather than its names**: `From`/`To` stay, now rear and front. `RearMetres`/`FrontMetres` would say it louder but would rename the API's `from`/`to`.
- **A two-headed train stands in its saved order**: nothing predicts which head leads on a leg (routing only lets it drive either way), so its first saved vehicle is drawn at the front.
- **Which standing a risk shows**: the one in the risk's kind's list whose signal is the risk's `sitsAt`, on the risk's own train (`risk.trains[0]`). Two standings at one signal on different legs would show the first.
- **What sticks out** is the tail's length (train length − room, as the domain cuts it), not the cars drawn past the room: the couplings' half metres don't count.
- **A coupling gap of 1 m** (half a metre off each car end), wagons `#cfd8dc`, a car 11 px wide on a 15 px black casing: taken from the prototype.
- **Zoom 3** for a picked standing train, the map's deepest; the bounds still include the room, the signal and the risk's place.
- **The Playwright fixture**: Long Haul gains a *doesn't fit after a path signal* risk at its existing standing after the path block (track 3), `inPassingLanes` for its two passing lane risks, and those risks' places moved from past the line's end (-3,080 and -3,100) to the lanes' signals (-3,107 and -3,125). Its first risk along the route is now the path-signal one, so the route window opens on blocks 1–11; the wait-cycle blocks are asserted after the map click that shows blocks 5–15. The recorded answers (`api.json`) hold no trains, so they needed no change. Before the `train-stands-after-path-block` shot the journey chooses another train and Long Haul again, which clears the pick, so that shot still shows only the outline.
- **Screenshots**: `train-risk-picked` (the passing lane, existing name) and `train-stands-where-it-does-not-fit` (the path signal).

## Also fixed: longer than its platforms at exactly the same length

The owner saw *Longer than its platforms* on 80 m trains at 80 m stations (seven in "Desert Start Cleaned": "train length: 80 m · station length: 80 m"). A track's length is measured along its saved curve, and each 16 m station or platform piece comes out a hair short, so five of them sum to just under 80 m and `train > station` fired. `StopRisks` now flags a train only when it is more than 1 m longer (`MeasuredWithin`), the same 1 m the routes use for a tie; a real mismatch is a whole 16 m vehicle. Test: `StationLengthTests.A_train_as_long_as_its_platforms_fits_though_their_curves_measure_a_hair_short`. BR-A27 says so.

- **Technical choice to overrule:** the 1 m allowance, rather than counting the station's pieces at 16 m each.

## Also fixed: "0 m of the train sticks out"

The same hair-short measure hit the two *doesn't fit* risks: an 80 m train after a path signal with 79.8 m of room was flagged, and the map drew a 0.2 m red tail labelled "0 m of the train sticks out". The allowance moved from `StopRisks` to `Train.FitsIn(metres)` (the train is at most 1 m longer than the stretch), used by the platforms check, both room checks and `RouteSteps.StandingIn` (no tail when the train fits). Tests: `DoesNotFitAfterPathSignalTests.A_train_as_long_as_its_room_fits_though_the_room_measures_a_hair_short` (no risk, no tail) and `DoesNotFitInPassingLaneTests.A_train_as_long_as_its_passing_lane_fits_though_the_lane_measures_a_hair_short`. BR-A27 says so.

- **.NET point:** the architecture tests refuse comments in source (`NoCommentTests`), so why the allowance exists lives here and in BR-A27, not above the constant. In Java the same reasoning would usually sit in a Javadoc on the method.
- **Technical choice to overrule:** one allowance on `Train` for every "does the train fit" question, rather than a constant per check.

## Also changed: locomotives dark grey

The owner, 2026-12-12: a locomotive in the train's colour vanished on the train's route, which is drawn in that same colour. Locomotives are now dark grey (`#455a64`), wagons stay light grey (`#cfd8dc`). With no colour left to carry, a picked risk's `standing` is the `TrainStandingResponse` itself, no longer a `{ where, colour }` pair, and `shownOfTrainRisk` finds the train with `find` instead of `findIndex`.

- **Technical choice to overrule:** the shade `#455a64` (Material blue grey 700), dark against the light wagons and the white outline, still apart from the black casing.

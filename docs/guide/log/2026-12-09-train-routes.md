# 2026-12-09 · Rails: a train's predicted route

The fifth ticket of the spec *Rails and trains on the map* (#271), ticket #278. Branch `feat/278-train-routes`, on the integration branch `feat/rail-map`.

## What was built

The rail layout predicts each train's **route**, leg by leg, as BR-A27 says, and the map draws the chosen train's route.

- **Domain:** `RailLayout.RouteOf(train)` answers a `Route`: its `Legs` (`Leg`: from and to train station, the tracks in order, the blocks in order) and its `Unpredictable` legs (`UnpredictableLeg`: from, to, and `LegProblem` why). A leg runs from each stop to the next, the last back to the first; a train with fewer than two stops has none. The search is `RoutePrediction` (internal), over **track ends**: a train that enters a track at one end leaves at the other, onto every track end joined there. So it goes from a switch's single side onto any branch, and never from one branch to another, since branches aren't joined to each other.
  - **The rules:** the shortest way, with 100 m added for each train station whose track it passes (not its own start or stop). Two ways within 1 m of the shortest tie, and the tie goes to the one with fewer tracks, then to the leftmost branch at the switch where they split. A leg starts docked at its stop, facing that station's way, and ends entering the next station's track in that station's way. A one-headed train drives on from there. A **two-headed train** may also drive off backwards, and takes the end with the shorter route (then fewer tracks). The leg from where the train stands now isn't one of them: we don't read where it is.
  - **Unpredictable**, named and not drawn: `EqualRoutes` (the two ends of a two-headed train tie, or the search grows past 100 000 steps), `NoWay` (no way at all, or no locomotive), `NoTrainStation` (a stop at a train station no longer built).
- **Save reader:** a switch's branches keep their saved order, left to right. `SaveFileReader.RailsOf` now reads the track ends joined to more than one track first, so each switch's joins go into the list in its `mConnectedComponents` order. Before, a branch read first came first.
- **Endpoint:** each `trains[]` entry of `GET …/rails` gains `legs` (`from`, `to` as stops, `tracks` as track ids, `blocks` as the tracks' block numbers in order) and `unpredictableLegs` (`from`, `to`, either null for a station no longer built, and `why`: `equalRoutes`, `noWay`, `noTrainStation`). `api/openapi.json` changed with it.
- **Map:** with a train chosen, `RailLayer.draw` takes `MapPage.chosenTrain` and draws:
  - an outline in the train's colour (weight 21, under the stations) round each track of its legs;
  - the tracks off the route in their block colours, fainter (`off-route`, 0.55, casing 0.5);
  - a numbered circle in the train's colour at each train station it stops at (`route-stop`, "1 · 3" for a station stopped at twice, with the title "Stop 1, 3: name").

  With no train chosen, none of it is drawn. The **Trains tab** lists the legs not predicted under the timetable: "Tilburg → Skövde not predicted: two routes of equal length", "… no way there", "… a stop no longer built … its train station is gone".

## How

- **Domain tests** (`RouteTests`), on layouts built with `RailLayoutBuilder` (no change needed: `Join` gives any shape, and its stations face along their tracks), cover:
  - the shortest of two ways;
  - the 100 m added for a station passed (200 m past it loses to 180 m round it);
  - of 200 m in two tracks and 200.6 m in one, the one track;
  - two equal ways, the branch joined first (`outer`, not alphabetically first);
  - the last stop back to the first round a ring;
  - a two-headed train driving off backwards on the shorter way, and a one-headed train that can't;
  - a two-headed train with ways of 100 and 100.5 m from its two ends: unpredictable, named;
  - no way back, named;
  - a stop at a train station no longer built, named both ways;
  - a switch's two branches not joined to each other: no way;
  - the blocks of a leg in order;
  - fewer than two stops: no route.
- **Reader test** (`SavedRailsTests.A_switchs_branches_keep_their_saved_order_left_to_right`) on hand-built parser objects, the branches' tracks listed before the switch's: red before the reader change.
- **Endpoint tests** (`RailsTests`): `WithTrain` now joins its two stations' tracks with a block signal between. The train's one leg north → south has its tracks and both blocks in order, and the leg back is answered as `noWay`.
- **Unit spec** `trains-tab.spec.ts`: the unpredictable legs listed with why, and none listed when every leg is predicted.
- **Page test:** the trains journey in `e2e/rails.spec.ts` grew, rather than a new test. Its `page.route` answer gives *Fluid Express* one leg Timmersdala → Tilburg (their four tracks, blocks 0 and 1) and two unpredictable legs. No real route can run there, since the pipe test world's three train stations aren't joined. It asserts:
  - no outline, numbered stop or faint track before a train is chosen;
  - the two legs listed;
  - four outlined tracks in the train's colour, the block colour kept inside them, two fainter tracks off the route, stops numbered 1 to 3;
  - letting go of the train takes it all away;
  - choosing it again, then the screenshot **`train-route`**.
- **Recorded answers** unchanged: both recorded worlds answer `"trains": []`, still valid against the new contract.
- **Rule coverage:** `untested-rules.txt` keeps `BR-A27 #273`. BR-A27 is the train *risks* rule, and the route tests carry only its route part, so they aren't tagged `[Trait("Rule","BR-A27")]`; #273 tags the rule when its risks are tested.

## Design

- **The module that owns the concept:** the World module, in its domain: `RailLayout` answers routes, as it answers blocks and timetables, and `RoutePrediction` is its internal search (it needs the track ends' joins, the station tracks and which end a station is entered at, all of which `RailLayout` holds).
- **Interfaces:** `RailLayout` gains `RouteOf(Train)`; new public `Route`, `Leg`, `UnpredictableLeg`, `LegProblem`. `TrainResponse` gains `Legs` and `UnpredictableLegs` (`LegResponse`, `UnpredictableLegResponse`). `RailLayer.draw` gains an optional `chosenTrain`. `SaveFileReader`'s interface is unchanged; only the order of `SavedRails.Joins` changed.
- **Room for #279 and #273:** each leg's ordered blocks are in the answer (`legs[].blocks`, the numbers `tracks[].block` uses), so the window of 11 blocks and clicking the route can work from the page; the risks start from `RailLayout.RouteOf`.
- **Deletion test:**
  - `RoutePrediction` earns its place: without it `RailLayout` would hold a 120-line search beside its blocks.
  - `Leg.Blocks` earns its place: the window (#279) and the risks (#273) both walk blocks, not tracks.
  - `UnpredictableLeg` keeps a leg that isn't drawn from vanishing.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A group of an `ILookup` keeps its source order** (primer): a switch's branches, joined left to right, come out of `ToLookup` left to right. | `Collectors.groupingBy` into lists keeps encounter order too. |
| **`OrderByDescending` on a `bool`** (primer): puts the switches first in the reader, stable for the rest. | `Comparator.comparing(...).reversed()` on a `Boolean`. |
| **A `switch` on a tuple with `when` guards** (primer): choosing between the two ends' ways in one expression. | Java 21 record patterns with `when`, but no tuples. |
| **`All` stops at the first `false`** (primer): the leftmost-first walk gives up as soon as it grows too big. | `allMatch` short-circuits. |
| **`PriorityQueue<TElement, TPriority>`** without decrease-key, as `BeltRouter` uses it: the backward Dijkstra queues a track end again and skips the stale copy. | `java.util.PriorityQueue` with a record of both. |

## Technical choices to overrule

- **How a way is searched:**
  - A backward Dijkstra from the stop gives each track end its distance to go.
  - A walk from the start then tries the branches leftmost first, keeping only ways within 1 m of the shortest. The first way found with the fewest tracks is the leftmost.
  - "Within 1 m" is measured from the shortest way, not pairwise.
  - A walk past 100 000 steps (a lattice of equal ways) makes the leg unpredictable (`EqualRoutes`) rather than slow.
- **A leg's start and end:**
  - A train docks travelling along its train station's facing (the actor's x axis, #276), so it enters the station's track at the end that facing points away from, and leaves by the other.
  - A two-headed train driving off backwards leaves by the end it came in at, measured from the station track: its length and the platforms behind it aren't counted.
  - The leg's tracks start with the station's own track and end with the next station's, whose lengths aren't counted.
- **The station penalty** counts each train station track the way passes, its own start and stop excepted. Platforms add nothing, and the wiki's "a station's segments count as 0" for the track tie-break isn't applied.
- **Signals are ignored by the search:** the game's one-way rule (a signal from behind) belongs to #273's *station unreachable with signals*.
- **A train that can drive** is one with any locomotive. A train with none has every leg `noWay`, until #273's *invalid locomotive placement*. A two-headed train is `Train.IsTwoHeaded` (a locomotive facing each way, anywhere in the train), not "a locomotive at each end".
- **Unpredictable beyond ties:** the leg with no way (`noWay`) and the leg to or from a stop no longer built (`noTrainStation`) are listed with the unpredictable legs, each with its reason. BR-A27 calls only a tie unpredictable: **flagged for the owner**. *No path* will be a risk of #273, and a stop no longer built was left out silently by `TimetableOf` (#277), which still leaves it out of the stops list.
- **The reader's switch order** comes from reading switch ends first. Two switch ends joined to each other could still come out in a mixed order; not seen in a save yet.
- **The drawing:**
  - The outline is 21 px wide and drawn under the stations and platforms (17 and 15 px), so it rims them.
  - The prototype's outline was 15 px, round thinner station markers.
  - A stop's number sits at the middle of its station's track.
  - Off-route tracks keep their weight.
- **The page test** draws a route the pipe test world can't have (its stations aren't joined), through `page.route`. The recorded answers needed no edit.

## Checks

`check.sh dotnet` ok, `check.sh web` ok, `check.sh e2e` ok (338 passed, new screenshot `train-route`, `trains-tab` retaken).

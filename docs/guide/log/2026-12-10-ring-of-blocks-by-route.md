# Ring of blocks by the trains that drive it, and spare pieces under the line

On the owner's world (snapshot "Desert Start Cleaned", 30 timetabled trains on one main network) the Rail design tab listed 133 *rings of blocks*. The owner picked "Stretch at -2,471, -1,967": it was five different rings (4, 8, 10, 11 and 18 blocks) that all share the signal with the lowest id, and the 18-block one is the whole main line. The rule counted every train that stops anywhere on the network, so any loop of up to 30 blocks was reported, though most trains never enter it. The owner decided (2026-12-10) on three changes.

## What changed

- **Only trains that drive through the ring count** (domain, the owner's decision). A train counts when its predicted route (BR-A27, `RailLayout.RouteOf`) runs through one of the ring's blocks a train can stop in. A ring is reported when at least that many trains drive through it as it has blocks. `StructuralDeadlocks.RingsOfBlocks` works out each train's blocks once (`Leg.Blocks` of every predicted leg) and the ring's `Trains` lists those trains only. BR-A26, the kind's summary and the glossary's *Ring of blocks* say so. Tests: `Trains_whose_routes_keep_out_of_a_ring_are_not_counted` (three trains circling a loop of their own beside the ring); the ring fixture now gives its trains a second station, since a one-stop timetable has no legs.
- **Each ring once.** Rings were told apart by the set of their signals, so the same blocks reached through two tracks side by side came out twice. They are now told apart by their blocks. Test: `A_ring_through_the_same_blocks_by_two_tracks_side_by_side_is_reported_once`.
- **The tab names a ring by its size**: "Ring of 4 blocks at -2,471, -1,967" instead of "Stretch at …", so rings at one place differ in the list.
- **Counts in words**: "4 blocks · 1 train" instead of "blocks: 4 pieces · trains: 1 piece", for every rail risk's count (a measured number keeps "length: 120 m"). The pipe design tab keeps its own wording.
- **A train with no name** shows as "unnamed train" in a risk's trains.

## Second round: steps, and spare pieces under the line

With the first round, the owner's world went from 133 rings to 11. The owner found it still too strict: the big station hub by the desert factories was a ring, but its trains come and go. And most of the 12 dead ends were wrong: "as you can see on the map, it is supposed to be connected". The owner decided (2026-12-10):

- **A ring is reported only when each step can be given a train of its own.** A step is one block of the ring into the next (path blocks between them left out). A train makes a step when its predicted route drives from the one block into the other. A lock needs a train standing in every block, each waiting for the next block of the ring; a train that crosses part of the ring and leaves waits for a block outside it, and can't close the circle. So `StructuralDeadlocks` gives each train the steps its route makes (`StepsDriven`: the blocks along its legs, path blocks dropped, round from last to first) and asks whether the ring's steps can each get a different train (`EachStepHasATrainOfItsOwn`, a bipartite matching). The ring's trains are those that make at least one of its steps. This replaces the first round's "as many trains through it as it has blocks". Test: `A_ring_whose_steps_no_train_makes_all_of_is_fine_though_trains_cross_it` (three trains cross two blocks of a ring and leave; the loop they do drive round is reported, the ring they cross is not).
- **A spare piece under the line is no dead end.** All 12 dead ends on the owner's world are tracks placed from a blueprint (each has an `mBlueprintProxy` in the save). Nine are 12 m straight pieces joined at a switch the game built (a `Build_RailroadSwitchControl` at the joint) and lying along the track the line really runs on, within about 1.5 m of it: you can't see them, and the line is joined. The other three are 40 m pieces 8 m beside a station (SAM - Ficsite Trigons, SAM - Spire Coast, Nuclear - Caterium), ending in nothing: they stay dead ends. The rule now leaves out a dead end whose track lies on other track along its whole length, within 2 m (`RailDesignRisks.LiesOnAnotherTrack`, using the new `PointInMetres.DistanceToSegment`). Tests: `A_spare_piece_lying_on_another_track_from_a_switch_is_no_dead_end`, `A_spare_piece_leaving_the_track_beside_it_is_a_dead_end`.
- **How the save was read**: a throwaway xUnit test (deleted, not committed) opened the owner's autosave with SatisfactorySaveNet and printed every object at those tracks and every switch control, with their object references.

## Third round: the tab's chips, and the unnamed train

- **No chips at the top of the Rail design tab.** The owner found the row of chips (a dot, the kind and its count) redundant: the folding list below shows the same kinds, colours and counts. Removed with its styles; the unit tests and the e2e journey now read each kind's count from its fold's summary and check that no chip is left.
- **"Unnamed train" everywhere.** One train in the owner's save has an empty name (a coal train, Coal Central to Coal). `trainName` in `web/src/app/world/rails/train-name.ts` gives "Unnamed train" for it, and the Trains tab's pills and heading, the route tooltip on the map and the rail risks' trains all use it. Test: `trains-tab.spec.ts` picks the unnamed train by that name.
- **A locomotive points the way it faces.** The Trains tab draws a train front first, left to right, so it travels to the left; a locomotive facing forwards was drawn "L▶", pointing into its own wagons, which read as built the wrong way round. It is now "◀L", and one facing backwards "L▶". Tests: `trains-tab.spec.ts`, `web/e2e/rails.spec.ts`.
- **The trains as a scrollable list.** The owner expected the wrapping pills to fill a phone screen on a world with 31 trains. The picker is now a list, one row per train with a dot in its colour, about five rows high (`max-height: calc(5 * 36px)`) and scrolling for the rest; the chosen row is highlighted. Still a `radiogroup` of `radio` buttons, so the tests pick a train as before. Tests: `trains-tab.spec.ts` (each row has its dot), the e2e journey (the list scrolls); the `trains-tab` screenshot shows it.

## Fourth round: which signals, and the wiki links

- **The signals that need attention are ringed on the map.** A *junction guarded by block signals* named its block, but not which signals to change. A rail risk now carries `Signals` (domain `RailDesignRisk.Signals`, answer `signals`): for a junction its entry block signals, for a *path signal where a block signal would do* the path signals into its block (the same question, so the same answer); every other kind leaves it empty. `RailLayer.highlight` draws each again as a yellow arrow of the same shape and place on top (`picked-signal`), also when zoomed out, where the signals themselves aren't drawn, and fits the map to them too. (A first try ringed them in yellow; the owner wanted the arrows themselves coloured.) Tests: `SignalPatternTests` (the junction's two block signals, the path block's one path signal), the e2e journey (a mocked junction: its two signals drawn yellow; screenshot `junction-signals`).
- **Each kind links its source.** Checking the links showed that six of our wiki citations named sections the wiki doesn't have ("Buffer stop" and "Building" on Railway, "Bi-directional railways" and "Deadlocks" on Train Signals, and a "Trains" page that redirects to Electric Locomotive, without "Turning around"). Each kind now cites a section that exists and links it: `RailDesignRiskKindRow.SourceUrl`, answered as `sourceUrl`; the tab shows the source as a link opening in a new tab. The recorded answers got the new sources, links and empty `signals` by script (both recorded worlds hold only dead ends, so nothing else changes).

| Kind | Source now |
|---|---|
| the game's signal errors | Train Signals: States (unchanged) |
| *dead end* | Buffer Stop (its own page) |
| *track ends not joined* | Railway: Construction |
| *station reached only backwards* | Train Station: Docking (unchanged) |
| *two-way track signalled one way*, *two-way track split into blocks* | Train Signals: Tracks |
| *junction guarded by block signals* | Train Signals: Junctions |
| *dead-end station* | Train Station: Double-headed trains |
| *ring of blocks* | Train Signals: Advanced description |
| *path signal where a block signal would do* | Train Signals: Path Signal (unchanged, capital S in the link) |

## Fifth round: spare pieces leave the layout

The owner found the two *no exit signal* risks false too. Both blocks are a single track, and both tracks are spare pieces from the second round: the signal at the switch guards the line and observes both the line onward and the spare piece, so the spare piece is a block of its own with no way out. Rather than teach each rule about spare pieces, `RailLayout`'s constructor now leaves them out before anything else (`SparePieces.Of`, the geometry that was in `RailDesignRisks`): their tracks, their joins and their ends in signals go, so they are in no block and no rule sees them; the dead-end rule lost its exception. BR-A26 and the glossary (*Spare piece*) say so. Tests: `A_signal_at_the_switch_onto_a_spare_piece_puts_it_in_no_block_and_in_no_risk`; `RailsTests`' switch fixture had a branch lying exactly on top of the other track (a spare piece by this rule), so its branch now leaves at an angle. A throwaway test confirmed both test worlds' recorded rails and rail-risk answers still equal what is computed.

**The ring's summary in plain words.** The owner found the kind's summary hard to follow after the step rule went in. It now reads: "A circle of blocks that trains drive round, from each block into the next. If every block in the circle holds one of those trains at the same time, each one waits for the block ahead to clear, and none can move. Make some of its signals path signals, or add blocks to the circle." (kinds table, recorded answers, the e2e journey's check).

## Sixth round: a signal on no track

The owner asked whether a *signal on no track* can stop a train, and noticed that picking one neither centred the map nor showed anything. All four on the owner's world guard and observe no track end at all: leftovers from track that was torn down. No train passes such a signal, so it stops nothing; and we placed a signal only by the track end it stands at, so these had no place.

- **Minor** (the owner's decision): `RailDesignRiskKinds` gives *signal on no track* the order Minor and the summary "\"Signal has missing connections\": no track runs on past the signal, so no train drives past it and it stops nothing. Remove it, or finish the track." BR-A26's order and the glossary's *Signal error* say so. Tests: `RailDesignRiskKindsTests` (the four that stop trains come first; this one is minor).
- **Where it stands**: the save holds each signal actor's own position. `SaveFileReader` now reads it into `Signal.StandsAt` (metres), the snapshot document keeps it (`SignalDocument.At`, centimetres like every other position there; optional, still version 17, as the earlier rail steps did), and `SignalErrors` places a signal on no track by its track end or else where it stands. A snapshot imported before this has no `At`, so its signals on no known track still say "place not known": the owner imports the save again. Tests: `SavedSignalsTests` (the position in metres), `SignalErrorTests` (a signal on no known track sits where it stands), `RailDesignRisksTests` (through the snapshot document and the answer).
- **Recorded answers** recomputed with a throwaway test, as before: the kinds' order and the summary changed; both rails answers were unchanged.

## Seventh round: every summary in plain words

The owner asked for the kinds' summaries to be easier to read. Each now says, in short sentences, what is wrong, what happens to trains, and what to do; the five game errors still open with the game's own wording in quotes. Twelve changed (the ring's and *signal on no track*'s were already rewritten above); their meaning, and so the rules, did not change. The recorded answers got the same texts, and the e2e journey's check on the dead-end station quotes the new sentence.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/StructuralDeadlocks.cs`, `RailDesignRiskKinds.cs`, `RailDesignRisks.cs`, `PointInMetres.cs`, `SparePieces.cs`, `RailLayout.cs`, `Signal.cs`, `SignalErrors.cs`; `World.SaveFile/SaveFileReader.cs`; `World/Snapshots/SignalDocument.cs`, `RailsDocument.cs`; `World/Rails/SnapshotRails.cs`; `web/src/app/world/rails/rail-design-tab.ts`, `rail-design-tab.html`; `web/e2e/rail-design.spec.ts`, `web/e2e/fixtures/api.json` (the kind's summary only: neither recorded world has a ring); `docs/domain/business-rules.md`, `GLOSSARY.md`. Tests: `World.Domain.Tests/Rails/StructuralDeadlockTests.cs`, `RailDesignRisksTests.cs`, `rail-design-tab.spec.ts`.

## .NET points worth noticing

- **A local function that calls itself** (`Give` inside `EachStepHasATrainOfItsOwn`): the matching's augmenting path is a recursive function declared in the method body, capturing the method's dictionary. Java has no local functions; it would be a private method taking the map as an argument, or a recursive lambda through a field.
- **Tuples as set elements** (`HashSet<(Block From, Block Into)>`): value tuples compare by their parts, so a step is found in a set without a record of its own; Java needs a record or `Map.entry`.
- **A dictionary built from a collection** (`layout.Trains.ToDictionary(train => train, train => …)`): Java's `Collectors.toMap(identity(), …)`. A record as the key works because records compare by value; `Train` holds lists, which compare by reference, so two trains are equal only when they share those very lists: fine for a key looked up by the same instances.

## Technical choices to overrule

- **Steps skip path blocks**: a train in a block waiting at a path signal waits for the block after the path block, so the step runs from block to block over it.
- **The new sources are the nearest sections that exist** (table above), chosen from the sections' headings, not from reading each section through.
- **Signals only for two kinds**: a junction's entry block signals and a needless path block's path signals. Others could follow (a ring's entry signals) when a kind needs it.
- **The signal's own position is stored in centimetres** in the snapshot document, as the tracks' curves are, and turned into metres when the layout is built.
- **No arrow is drawn for a signal on no track**: its direction would come from the actor's rotation, which nothing reads yet; picking the risk marks its place with the yellow circle and centres the map there.
- **2 m for "lies on other track"**: the nine spare pieces lie within about 1.5 m of their track; a track laid beside another stands further out (the three beside stations are 8 m out).
- **Only predicted legs count.** A train with an unpredictable leg counts by its predicted legs alone; on the owner's world every leg is predicted.
- **Rings with the same blocks are one ring**, whatever signals join them; it is reported at the signal of the first one found.
- **"unnamed train"** is the tab's text, not the API's: the answer keeps the save's empty name.

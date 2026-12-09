# How the game routes trains and holds them at signals

Research for [#263](https://github.com/tmaartent/SatisfactoryLedger/issues/263), under the map [#260](https://github.com/tmaartent/SatisfactoryLedger/issues/260). Researched 2026-12-09, for Satisfactory 1.x (1.0 to 1.2).

## Sources

Ranked by trust.

1. **The game's own C++ headers** (Coffee Stain's code, shipped to modders in the SML repo): [satisfactorymodding/SatisfactoryModLoader](https://github.com/satisfactorymodding/SatisfactoryModLoader/tree/0170e5feece4bebcb4baa2ec4806587300160285/Source/FactoryGame/Public) at commit `0170e5f` (2026-11-21). Read in full or in part: `FGRailroadSignalBlock.h`, `Buildables/FGBuildableRailroadSignal.h`, `FGRailroadTrackConnectionComponent.h`, `RailroadNavigation.h`, `FGTrain.h`, `FGTrainScheduler.h`, `FGRailroadSubsystem.h`, `FGRailroadTimeTable.h`, `Buildables/FGBuildableRailroadStation.h`. Headers give the types, enums, doc comments and which fields are `SaveGame`; they don't give the `.cpp` bodies, so a cost function or a tick order is known only from its comment.
2. **Coffee Stain patch notes**, as quoted by the wiki: [Patch 0.5.0.0](https://satisfactory.wiki.gg/wiki/Patch_0.5.0.0) (signals introduced) and the patch-history lists on [Train Signals](https://satisfactory.wiki.gg/wiki/Train_Signals) and [Electric Locomotive](https://satisfactory.wiki.gg/wiki/Electric_Locomotive).
3. **The official wiki** (wiki.gg, community-written, the one Coffee Stain links): [Train Signals](https://satisfactory.wiki.gg/wiki/Train_Signals) (Usage, Pathfinding, Blocks, States, Railway signaling examples, Current issues) and [Electric Locomotive](https://satisfactory.wiki.gg/wiki/Electric_Locomotive) (the pathfinding rules). wiki.gg blocks scripted downloads, so these were read through a page summariser: the short quotes below are its exact quotes, but a whole section couldn't be read word for word.
4. **Community guides, secondary:** the [Train Signal Manual](https://docs.ficsit.app/satisfactory-modding/latest/CommunityResources/TrainSignalGuide.html) (Lynkfox, kept on docs.ficsit.app, written for Update 5/6), the [Switchblade Gaming train network guide](https://www.switchbladegaming.com/strategy-games/satisfactory/train-network-guide/) (claims to be checked against 1.2), and a [Steam thread on block signals](https://steamcommunity.com/app/526870/discussions/0/4031347072448549292/).

Tried and not read: the Coffee Stain Q&A site (questions.satisfactorygame.com, TLS error), the wiki's raw wikitext (blocked), Update 5 dev videos (no transcript found).

## 1. Route choice

**Rule (wiki, Electric Locomotive, "Pathfinding"):** "trains search for the shortest path to the next station in their timetable. They are only able to travel to stations in their arrival direction". "There is no dynamic pathfinding. The path with the shortest distance is the one taken every time, regardless of other trains or signal states." Tie-breaks, in order:
- "If two paths are equal in length, the one with the lower amount of Railway segments is chosen."
- "If the paths are still equal, the leftmost path on a Railroad Switch Control is chosen."
- "If the path passes through a Train Station, the number of segments is set 0, and each station adds a 100 m penalty to the path length."

Train Signals, "Pathfinding": "it does not re-route. A path is determined by the shortest distance to the destination, regardless of whether it is occupied by other trains." The community manual agrees: trains "will not change their path after they start moving" (secondary).

**What the code adds** (`RailroadNavigation.h`):
- It's an A* search (`FGraphAStar`) over **track connections** (`FRailroadGraphAStarPathPoint` holds one `UFGRailroadTrackConnectionComponent`), with a `GetTraversalCost` and a heuristic. The cost function's body isn't in the header, so the wiki's distance + 100 m per station + tie-breaks can't be checked against the code.
- The filter has `IgnoreSignals`: a search with signals respected, and a fallback without them for diagnostics (see the errors below). A one-way rule: a connection with a trailing signal and no facing signal can't be traversed against it (`FGRailroadTrackConnectionComponent.h`, `mTrailingSignal`: "If this is set but the facing signal is null, traversing is disallowed based on the one-way rule of signalling").
- **No penalty for occupied or reserved blocks** exists in the filter; its only parameters are `AcceptsPartialSolution` and `IgnoreSignals`. That agrees with the wiki.
- **Reversing:** `FindPathSync`: "note that a locomotive can not reverse". But `AFGTrain::FindPath`: "Try to find a path for this train, in any direction." So a train with a forward-facing locomotive at each end may path from either end; a train with one cannot turn except through a loop. The wiki: the autopilot drives "a locomotive at either end of a train and only if it is facing forwards". **Not confirmed:** how it picks between the two ends when both have a path (the shorter one, presumably; the `.cpp` isn't public).
- **When it plans again:** `FTrainSelfDrivingData.TimeOfLastFindPath` exists, so the path is found again at times (at least per new stop, and likely when the track graph changes). Since the cost ignores trains and signal states, planning again over an unchanged layout gives the same route. **Not confirmed:** the trigger for a re-plan.

**Can it be predicted from the layout, consist and timetable alone? Mostly yes.** The route of each timetable leg is a pure function of the track graph (lengths, switch order, stations and their direction, one-way signals), the stop it goes to, and where and which way the train starts. A leg from stop *i* to stop *i+1* starts where the train docked at stop *i*, facing that station's direction, so every leg after the first follows from the layout and timetable. The consist matters only for **which ends can drive** (a forward-facing locomotive at the front, the rear, or both). Gaps:
- the first leg needs the train's position, which the map won't read (#260); assume it starts docked at its current stop;
- a double-headed train's choice of end (above);
- equal-length ties resolve by segment count and switch order, which is reproducible only if we compute lengths the same way the game does.

## 2. Blocks and block signals

- **A block** is "the area between two signals. A block which contains any part of a train is considered to be occupied" (wiki). In code, a block is a set of track connections (`GetSignalBlock()`) in one track graph, rebuilt by the subsystem (`RebuildSignalBlocks`) whenever signals or tracks change. Switches don't split a block; only signals do. A signal on a switch can guard several connections (3 tracks merging into 1) or observe several (1 splitting into 3): see the diagram in `FGBuildableRailroadSignal.h`, `mGuardedConnections` / `mObservedConnections`.
- **The rule** (`FGRailroadSignalBlock.h`, "Regular Blocks"): signals into the block "are green by default and they turn red when ... A train enters the block [or] An exclusive reservation is put on the block (a train is soon about to enter) in which case only the entry signal is kept green. Regular blocks are exclusive meaning only one train can be inside the block at any given moment." The exclusive reservation is made when a train "Is within the braking distance of a block signal" (`FGTrainScheduler.h`).
- **One-way and two-way track:** a signal is directional; a train can't pass one from behind. Two signals facing opposite ways on the same joint make it two-way (`mIsBiDirectional`: "paired with another one facing the opposite direction"). A two-way block is still one block: "Only one train is allowed on the entire bidirectional segment at a time, the entire segment is one block" (wiki).
- **Stations** may sit in a regular block, not in a path block (below).
- **Known bug** (wiki, Current issues): "More than one entry Block Signal may turn green once a block is freed", so trains from several entries can collide; hence the advice to use path signals where tracks merge.
- **Spacing:** "should be spaced apart at least as far as the longest train on the network" but "that is not a hard requirement" (wiki). Nothing in the code checks block length against train length.

## 3. Path signals

- **The rule** (`FGRailroadSignalBlock.h`, "Path Blocks"): "Signals into these blocks are red by default and only turn green when a train has been granted a path through the block ... Multiple trains can be moving inside a path block at the same time as long as their paths don't intersect. If a train is parked inside a path block other trains cannot reserve a path that intersects with the parked train." A block is a path block when its entry signals are path signals.
- **What is reserved:** the tracks of the train's own path through the block, plus every track that overlaps them (`FFGRailroadBlockReservation::Tracks()` and `OverlappingTracks()`), so crossings and the shared parts of a switch count. Reservations chain: "Trains reserve paths through multiple Path Signals at once up to the next Block Signal" (wiki); in code, `ExitSignal` "Used to traverse a chain of path signals". As the train moves, it clears the segments behind it (`CurrentPathSegment`, `RemainingTracks`).
- **When it turns green:** "The Path Signal will stop a train if it would have to stop for the next Block Signal while still traversing its reserved path" and the signal turns green "once the block at the end of the reserved path is vacant" (wiki). So the chain must reach a block signal whose block beyond is free; the scheduler then takes an exclusive reservation of that block (the in-game text: trains "will only enter the Block if their path allows them to fully pass through").
- **Train longer than the block after the path signal chain: the game doesn't check length.** The check is that the block beyond the exit block signal is free, not that the train fits in it. A train longer than that block stops at its far signal with its tail still in the path block, on its reserved tracks. No collision follows: other trains can't reserve a path that intersects a train parked in a path block (header, above). But the junction stays partly closed until the train moves on, and if the train that should clear it is waiting on a path through that junction, it's a deadlock. This is derived from the header comments; no first-party text describes this case outright. Patch 0.5.2.1 notes that "Short blocks, about 75% the size of a Freight Car, should now work with Path Signals", so short blocks are supported, but say nothing on long trains.
- **Fairness:** the scheduler sorts trains by a dependency graph ("a topological sort done on all the trains"; "Num Infos: We are part of a circular dependency chain") and gives out reservations by priority "to avoid deadlocks but also to be fair and avoid starvation" (`FGTrainScheduler.h`). Its own deadlock check "only checks for direct deadlocks (2 trains) and not indirect deadlocks (3+ trains)" and is a debug function.

## 4. The game's own errors

**Signal errors**: one block-level enum, `ERailroadBlockValidation` (`FGRailroadSignalBlock.h`), set when the block is built, shown on every signal into that block; a signal in error is treated as stop ("Automated trains will stop at a red or error signal", wiki). Wiki wording in brackets.

| Enum | Condition |
|---|---|
| `RBV_NoExitSignals` ("Block has no exit signal") | The block has entry signals but no signal leading out. |
| `RBV_ContainsLoop` ("Signal loops into itself") | The block's track loops back to its own entry. The wiki also lists it as a bug: "Sometimes, there is no obvious cause for this error", near switches. |
| `RBV_ContainsMixedEntrySignals` ("Block has conflicting entry signal types") | "All entry signals have to be either Block or Path; this does not apply to exit signals." |
| `RBV_ContainsStation` ("Path block cannot contain stations") | A station inside a path block. "Place a Block Signal before the station." |
| (no enum; `HasValidConnections()` false) ("Signal has missing connections") | The signal guards or observes no connection: "placed on the very end of a Railway or is not connected to one". |

Aspects (`ERailroadSignalAspect`): `Clear`, `Stop`, `Dock` ("Special aspect used at stations to tell the train that it should slow down and dock"), `None`.

**Train errors** (`ESelfDrivingLocomotiveError`, `FGTrain.h`): `NoPower`, `NoTimeTable`, `InvalidNextStop`, `InvalidLocomotivePlacement` (presumably no forward-facing locomotive at an end; the header gives only the name), `NoPath`, `StationUnreachable` (no path even ignoring signals), `StationUnreachableWithSignals` (a path exists only by passing a signal from behind; from the path diagnostics, `EPathDiagnosticsError`), `LongWaitAtSignal` (waiting longer than `mLongWaitAtSignalThreshold`, a tuned value not in the header).

**None of these are in the save.** `mBlockValidation`, `mAspect` and `mSelfDrivingError` are `Replicated`, not `SaveGame`; the game rebuilds blocks and their validation on load. A signal's save holds `mIsPathSignal`, `mIsBiDirectional`, `mIsLeftHanded`, `mGuardedConnections`, `mObservedConnections`. So "show the game's verdict next to our checks" (#260) means computing the verdict ourselves; the inputs to do so are in the save. A timetable saves `mStops` (station, docking rules) and `mCurrentStop`.

## 5. Deadlock patterns

Named by the wiki, the scheduler header and the community guides (secondary where marked).

**Visible in the layout alone** (true whatever trains run, or for any trains enough to fill it):
- **A signal in error** (the table above): its block's entry stays red, so any train routed through it waits for ever.
- **A station unreachable** from where the timetable's previous stop leaves the train: one-way signals the wrong way (`StationUnreachableWithSignals`), a station facing the wrong way, or a single-headed train sent to a dead-end station with no loop to turn in (the train docks and then has no path out). Checkable with the timetable, which is read.
- **Mixed entry signals** (block and path into one block): an error, and the community's "signal permanently red with no train nearby" (Switchblade, secondary).
- **Block signals at a merge:** the wiki's bug lets two trains in at once: a collision risk, not a deadlock.
- **A two-way stretch split by block signals into more than one block:** two trains enter from both ends and meet head-on (Switchblade, "trains meet in the middle and sit there", secondary). With path signals inside and block signals only at the ends, a train reserves the whole stretch, so this can't happen as long as the block past the far end is off the two-way track.
- **A cycle of blocks** (a roundabout, or a loop of short blocks) where each block can hold a train waiting for the next: a circular wait once enough trains are in it. The wiki: roundabouts "provide less throughput, take up more space and are more complex"; the community manual calls them "not very Path friendly". Whether it bites depends on the number of trains, but the cycle is visible in the layout.
- **A station on a through line** blocks it while a train is docked: a throughput risk, and a deadlock when the docked train's route needs a block held by a train waiting behind it.

**Depend on the trains** (consist length, timetables):
- **Train longer than the block after a path-signal chain:** its tail holds the junction (section 3).
- **Train longer than a passing siding** on single track: it can't clear the main line, so two trains meet head-on.
- **Train spanning several blocks** when stopped: it holds all of them ("if one train is stopped partially in multiple blocks, it may cause a train to stop that does not need to", community manual, secondary).
- **Opposing timetables on single track:** two trains whose routes take a two-way stretch in opposite directions. Needs each train's route (section 1), so predictable from timetables.
- **Circular waits among 3+ trains** across junctions, which the game's own scheduler only partly prevents (its check is "direct deadlocks (2 trains)").
- Not from the layout or timetable at all: manually driven trains ("Path Signals treat a manually-driven train as occupying the entire block", Switchblade, secondary; wiki: trains "forced to stop within an intersection if their desired exit block becomes occupied with a manually driven train") and the load-time glitch ("Trains may ignore signals the first few moments after a save file is loaded", wiki).

## Not confirmed / disagreements

- **The cost function.** The 100 m station penalty and the tie-breaks are the wiki's, not visible in the headers.
- **Which end a double-headed train drives from**, and **when it re-plans.** The headers show it can try both ends and does re-plan; not the rule.
- **A dead-end block** (a terminus behind a block signal with no signal after it): whether it counts as "No Exit Signal". The enum suggests yes; many terminus designs work, and the wiki doesn't say. Needs a test in game.
- **"Contains Loop" exact condition**: the wiki calls some occurrences a bug; the header gives only the name.
- **The train longer than the block after a path signal** is derived from the header comments; no first-party text describes it.
- The wiki says "Path Signals do not properly subdivide blocks if the Railways are not level" (a current issue), which nothing else confirms.
- Wiki and code agree on everything else read here; no source contradicts the "shortest distance, ignoring other trains" rule.

# 2026-12-09 · Rails: signals and blocks

The second ticket of the spec *Rails and trains on the map* (#271), ticket #275. Branch `feat/275-rail-blocks`, on the integration branch `feat/rail-map`.

## What was built

Block and path signals are read from the save, the rail layout works out the **blocks** from them, and the map draws every track in its block's colour, **path blocks** hatched, and each signal as a triangle on the right of the track, pointing the way it faces: a block signal white, a path signal amber with a dot.

- **Save reader:** `SavedRails.Signals`: each `Build_RailroadBlockSignal_C` and `Build_RailroadPathSignal_C` as a domain `Signal`: its kind, the track ends it guards (`mGuardedConnections`) and observes (`mObservedConnections`), and whether it is half of a two-way pair (`mIsBiDirectional`, missing when false). Class names in `RailClasses.SignalKindOf`.
- **Snapshot document:** `RailsDocument.Signals` (`SignalDocument`), still version 17: no snapshot of 17 is stored outside this branch. Optional, so a version 17 document from #274 reads with no signals.
- **Domain:** `Signal`, `SignalKind`, `Block` (its tracks, `IsPathBlock`), `SignalFacing`. `RailLayout` takes the signals; each `RailNetwork` now has its `Blocks`; `RailLayout.FacingOf(signal)` says where a signal stands and which way it faces.
  - **A block** is found by flooding from track to track over the joins, stopping at a join where either track end is guarded or observed by a signal (the research's rule). A switch is a track end joined to several tracks, so it doesn't split a block.
  - **A path block** is a block holding a track end a path signal observes.
  - **Facing:** a signal stands at the end of the track it observes and faces along that track into it (the glossary: a signal faces the block it lets trains into). One that observes nothing faces out of the track it guards.
- **Endpoint:** `GET …/rails` answers each track's `block` (numbered across the layout, the largest rail network's blocks first), its `blockColour` (blocks that meet differ) and `pathBlock`, and `signals`: `id`, `kind`, `twoWay`, `at` (metres) and `towards` (a unit vector).
- **Web:** `RailLayer` colours each track by its `blockColour` from the prototype's palette, draws a dashed black line over a path block's tracks (the prototype's hatching), and puts each signal in the marker pane as a rotated SVG triangle, 8 px to the right of the way it faces. The legend names tracks by block, path blocks, and both signals.

## How

- **Domain tests** with the rail layout builder, which gains `Signal(id, kind, guarded, observed, twoWay)` (the ends found from the join between the two tracks): `BlockTests` (no signals: one block; a block signal splits; a switch doesn't; a two-way pair splits both ways; a path signal into a junction makes a path block of the junction; a block signal's block is no path block; each rail network its own blocks), `SignalFacingTests` (both ways), `BlockColourTests` (blocks meeting at a signal differ; every block meeting a junction's block differs from it; a colour comes back once blocks no longer meet).
- **Reader tests:** none of the three fixture saves holds a signal (`SavedSignalsTests.The_test_worlds_hold_no_signals`). So `SaveFileReader.RailsOf` became `internal`, and `SavedSignalsTests` hands it parser objects built in the test: two joined tracks and one signal each, for its kind, ends, facing the other way, and two-way or not. The Rail Test World (#270) is where a real save confirms it.
- **Endpoint tests** (`RailsTests`): blocks on the fixture world (one block), and on a document whose rails are made from a hand-built `SavedRails` with a signal, stored and read back as JSON: each track's block, the path block, the signal's kind, place and facing.
- **Page test:** `e2e/rails.spec.ts`'s journey on the pipe test world now **edits the rails answer with `page.route`**: one track of the top station is put in a path block of its own, and a path signal and a block signal, a two-way pair, stand where its two tracks meet. It asserts two colours (the path block's differs from the block it meets; every other block meets none), one hatched track, one triangle of each kind, the path signal's dot, each one's rotation (180° and 0°), and that the one facing west sits above the one facing east (both on their right). Screenshot `rail-layer`, kept under its name, now shows blocks and signals.
- **Recorded answers:** the two `GET …/rails` answers in `web/e2e/fixtures/api.json` were **edited by hand** (a script over the file): each track got `block` (its rail network's number, as each fixture network is one block), `blockColour: 0` (no block meets another) and `pathBlock: false`, and each answer `signals: []`, which is what the endpoint answers for those saves. `recording.spec.ts` checks them against the contract.

## Design

- **The module that owns the concept:** the World module; blocks and signals in its domain (`World.Domain/Rails`), worked out by `RailLayout`, which already worked out the rail networks.
- **Interfaces:** `RailLayout`'s constructor takes the signals (a third list); `RailNetwork` gains `Blocks`; `RailLayout` gains `Signals` and `FacingOf`. `SavedRails` gains `Signals` as an init property, `RailsDocument` an optional `Signals`, `RailsResponse` `Signals` and `TrackResponse` `Block` and `PathBlock`. `RailLayer.draw` is unchanged.
- **Deletion test:** delete `Block` and the endpoint and both risk specs would flood the tracks between signals themselves; it earns its place. `SignalFacing` is the one place that knows which track end a signal stands on; without it the web would need the joins.
- **A signal observing several track ends** (one on a switch) is placed on the first; its block is the same either way.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **Nullability isn't narrowed through a LINQ lambda:** after `.Where(s => s.Kind is not null)`, the next `.Select` writes `s.Kind!.Value` (primer). | A stream's `filter` doesn't narrow an `Optional` either. |
| **Building a library's objects in a test:** the parser's `ComponentObject` has a `required ObjectReference`, so `new ComponentObject { ObjectReference = … }` must set it, and an object initializer sets everything else (`Properties = [ … ]`, a collection expression into an `ICollection<Property>`). | A builder or setters on a Java bean; no compiler check that a field was set. |
| **`internal` for a test seam:** `SaveFileReader.RailsOf` is `internal`, visible to `SaveFile.Tests` through `InternalsVisibleTo`, not to the World module's callers. | Package-private, with the test in the same package. |

## Web points

| Leaflet / TypeScript | Java / Spring, TypeScript |
|---|---|
| **A marker beside its point:** the triangle's `divIcon` sets `iconAnchor` to its centre minus the offset to the right, so it sits 8 px off the track at every zoom (primer, `divIcon`'s `iconAnchor`). The rotation is CSS on the SVG, from `atan2` of the facing in screen axes, which are the world's x and y (the map draws metres as `[-y, x]`). | — |

## Technical choices to overrule

- **A signal stands at its observed track end**, worked out from the tracks, not from the signal's own position and rotation in the save: the tracks are already read, and the facing then follows from the curve without knowing which way the game's actor turns. It assumes track end 0 is the curve's start, as #274 left open.
- **A join is a block boundary when either of its track ends is at a signal**, not only the guarded one: a signal's guarded and observed ends meet at one join.
- **Block colours worked out in the domain** (`RailLayout.BlockColours(8)`), answered as each track's `blockColour`: a greedy colouring over the blocks that meet at a join, in the blocks' stable order (largest rail network first, then by first track id), each block taking the lowest of the eight palette colours no block it meets already has. Blocks that meet never share a colour unless a block meets eight or more others. The colour is in the domain since only the layout knows which blocks meet; the palette's size comes from the endpoint. Blocks keep their own `block` number apart from the colour.
- **Signals in Leaflet's marker pane**, not the rails pane, so their tooltips answer the pointer; the toggle hides them with the tracks.
- **Reader tests on hand-built parser objects**, since no fixture save holds a signal: a new seam inside `World.SaveFile`.
- **The page test edits the rails answer** with `page.route` for the signals and the path block, and the recorded answers are edited by hand, as *How* says.

## Checks

`check.sh dotnet` ok, `check.sh web` ok, `check.sh e2e` ok (screenshot `rail-layer`). A first e2e run failed once on `arrangement.spec.ts` (phone-iphone, the arrangement page never loaded in `beforeEach`), a page this ticket doesn't touch; it passed on the three other devices and on the two runs after.

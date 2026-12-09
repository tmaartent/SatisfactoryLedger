# 2026-12-09 · Rails: train stations, platforms, buffer stops and switches

The third ticket of the spec *Rails and trains on the map* (#271), ticket #276. Branch `feat/276-rail-markers`, on the integration branch `feat/rail-map`.

## What was built

Train stations with their platforms, and buffer stops, are read from the save; the rail layout knows which rail network each train station is in and where its switches are; the endpoint answers them in metres; the map marks them on the rail layer.

- **Save reader:** `SavedRails.Stations` and `SavedRails.BufferStops`.
  - A **train station** (`Build_TrainStation_C`): its name and its identifier from the `FGTrainStationIdentifier` whose `mStation` points at it (timetable stops point at the identifier, #277 maps them back through `TrainStation.Identifier`), its track (`mRailroadTrack`), the way it faces (the actor's x axis, from its rotation), and its **platforms in their row**: from each of the station's `PlatformConnection0/1`, along `mConnectedTo` to the next platform, out of that platform's other connection, and so on. Each platform with its kind (`Build_TrainDockingStation_C` freight, `…Liquid_C` fluid, `Build_TrainPlatformEmpty_C`/`_02_C` empty), its track and its facing.
  - A **buffer stop** (`Build_RailroadEndStop_C`): the track end its own `TrackConnection0` is joined to; saved without that join, the free track end within 3 m of it.
  - Freight and fluid platforms stay flow Stations in the world graph; the rail part only adds them again as platforms. No count changes.
- **Snapshot document:** `RailsDocument.Stations` (`TrainStationDocument`, `PlatformDocument`) and `BufferStops` (`BufferStopDocument`), optional, still version 17.
- **Domain:** `TrainStation` (with `IsTurnedRound(platform)`), `Platform`, `PlatformKind`, `BufferStop`, `Switch` (a track end and the track ends it leads to), `TrackEndPlace`. `RailLayout` takes the stations and buffer stops; each `RailNetwork` has its `Stations` (those whose track is in it); the layout answers `Switches`, `BufferStops` and `PlaceOf(trackEnd)` (where a track end lies and the way it runs out of its track).
- **Endpoint:** `GET …/rails` answers `stations` (name, `from`/`to` along its track, platforms in their row with `kind`, `from`/`to` and `turnedRound`), `bufferStops` (`at`, `towards`: the way the closed track runs out) and `switches` (`at`, `tracks`).
- **Web:** `RailLayer` draws a train station as an orange band along its track, each platform as a band in its kind's colour (an empty one dashed), under the track; a buffer stop as a white bar across the track end; a switch as a white dot. Tooltips name a platform's place in its row (*Fluid platform 1 of 3 of Skövde*) and say when it was built turned round. The legend gains six lines.

## How

- **Reader tests on a real save:** `SavedTrainStationsTests` reads Development.sav: one train station, *Skövde*, with its identifier, and its row from the station out: fluid, freight, freight; the fluid platform faces the other way (yaw 0 against the station's 180, and `mIsOrientationReversed` set, which agrees). PipeTestWorld.sav: three named train stations, each with one fluid platform. Neither save holds a buffer stop or a switch.
- **Buffer stops on hand-built parser objects** (`SavedBufferStopsTests`), as signals were: the helpers moved from `SavedSignalsTests` into `HandBuiltSave`, whose tracks now carry a spline so a track end has a place.
- **Domain tests** with the rail layout builder (`Station(name, track, platforms…)`, `BufferStop(id, track, end)`): `StationTests`: a station belongs to the rail network its track is in; a track end joined to two tracks is a switch, with both; one-to-one joins are no switches; a track end's place and outward way; a buffer stop's track end.
- **Endpoint tests** (`RailsTests`): Skövde's name, track in metres, row and the turned-round fluid platform on the fixture world; a switch and a buffer stop on a hand-built document; a version 17 document without stations reads with none.
- **Page test:** a second journey in `e2e/rails.spec.ts`, on the Development world: one station, three platforms whose places on screen run fluid, freight, freight from the station out, in their kind's colours, the fluid one marked turned round (and its tooltip, where there's a pointer), one buffer stop and one switch, the legend lines, and the toggle hiding them. The rails answer is **edited with `page.route`** to add the buffer stop at the row's free end and a switch at the station's far end, since neither fixture holds one. Screenshot `rail-markers` (the row panned clear of the legend, the focus tooltip closed).
- **Recorded answers:** the two `GET …/rails` answers in `web/e2e/fixtures/api.json` got `stations`, `bufferStops: []` and `switches: []` **by hand**: the endpoint's own answer for the two fixture worlds, written out by a throwaway test calling `SnapshotRails.For` with the API's JSON settings and spliced in by a script (not kept). Same reason as #274 for not re-recording.

## Design

- **The module that owns the concept:** the World module; train stations, platforms, buffer stops and switches in its domain (`World.Domain/Rails`), held by `RailLayout`.
- **Interfaces:** `RailLayout`'s constructor takes two more lists (stations, buffer stops); `RailNetwork` gains `Stations`; `RailLayout` gains `Switches`, `BufferStops` and `PlaceOf`. `SavedRails` gains two init properties, `RailsDocument` two optional lists, `RailsResponse` three lists. `RailLayer.draw` is unchanged.
- **Deletion test:** `Switch` earns its place: routes (#278) choose between its branches; without it they would group joins themselves. `TrackEndPlace` is what a buffer stop, a switch and the dead-end risk (#272) need; `SignalFacing` stays as it is (a signal faces into a track, the opposite way). `TrainStation.Identifier` exists only for #277's timetable stops. `RailNetwork.Stations` is what BR-A26's *station in a path block* will look at.
- **Footprint question from #274:** the save places each platform's and station's track along the actor's own x axis, through its centre, 16 m long, for yaw 0 and 180 alike. On Development.sav the footprints the map draws for the three platforms lie along their tracks, in the same order as the markers (shot `rail-markers`): no fault there. So the fluid platform drawn across its track on the pipe test world (shot `rail-layer`) isn't explained by the facing read here; the catalog's box for `Build_TrainDockingStationLiquid_C` with the yaw of a platform *not* turned round is the place to look. Not changed here.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A type and a `using static` member with one name are ambiguous** (CS0229): the parser's `Level` class and the tests' `Level` constant; renamed `LevelPath` (primer). | Java looks fields and types up in different places, so both would work. |
| **`..x` in an argument list is a range**, not a spread: `Read(.. stops)` fails with "cannot convert to `System.Index`"; a `params` parameter takes the array as it is (primer). | `f(...xs)` in TypeScript; Java's varargs take the array as is too. |
| **A local function capturing its surroundings** (`EndOf`, `ConnectedTo`, `RowOf` inside `RailsOf`/`StationsOf`) passed on as a `Func<string, TrackEnd?>` to `BufferStopsOf`: a method group converts to a delegate. | A lambda assigned to a `Function<String, TrackEnd>`; a Java method can't declare a named method inside it. |

## Web points

| Leaflet / TypeScript | Java / Spring, TypeScript |
|---|---|
| **Markers as polylines in the rails pane, drawn before the tracks:** each band is wider than the track's casing, so it shows on both sides of the track and keeps its tooltip at the edges. | — |
| **A clipped SVG path reports a box at the renderer's corner:** Leaflet's SVG renderer leaves a path outside the view empty, so its `getBoundingClientRect` is wrong; the page test zooms out before measuring where the platforms lie. | — |

## Technical choices to overrule

- **Platform facing from the actor's rotation** (a unit vector), and *turned round* as the station's and the platform's facing pointing opposite ways; `mIsOrientationReversed` isn't read (it agrees on the save).
- **The row** is walked out of the station's `PlatformConnection0` first, then `PlatformConnection1`, nearest first: a station with platforms on both sides lists one side, then the other. Platforms reached from no station are not read.
- **A station without its identifier** reads with an empty name and no identifier, rather than being dropped.
- **Buffer stop fallback:** the nearest free track end within 3 m of the buffer stop's position, when its own track connection isn't joined. Unconfirmed until the Rail Test World (#270); a buffer stop near no free track end is dropped.
- **Stations answered with `from`/`to`** (their track's ends, in metres) rather than their own position: the map draws them along the track, and every station track is straight.
- **Switches answered** with their place and the number of tracks they lead to, not the switch control's current position (`mSwitchData`), which routes don't use.
- **Marker sizes and colours** from the prototype (station `#ff7043`, freight `#a1887f`, fluid `#29b6f6`, empty `#9e9e9e` dashed), the bands widened to 17 px and 15 px so they show beside the 7 px casing.
- **The page test edits the rails answer** with `page.route` for the buffer stop and switch, and the recorded answers were edited by hand, as *How* says.

## Checks

`check.sh dotnet` ok, `check.sh web` ok, `check.sh e2e` ok (screenshot `rail-markers`; `rail-layer` kept). Two earlier full e2e runs failed on `pipe-design.spec.ts` (tablet, *focuses the map on its piece*) plus timeouts on the arrangement and sweep pages (phone-iphone, tablet): the pipe-design test passed 4 of 4 runs on its own; its piece lies 350 m from any rail marker, and the failure shot shows the map not re-centred on the piece after the sidebar collapses, with the piece's tooltip over the sampled square; likely a timing race under load (perhaps `fitAgain` skipped once `lastZoomedTo` is cleared), not something this ticket draws. Flagged, not fixed. The run after passed all 334.

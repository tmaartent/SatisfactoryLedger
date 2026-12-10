# Ring of blocks, counted by the trains that drive through it

On the owner's world (snapshot "Desert Start Cleaned", 30 timetabled trains on one main network) the Rail design tab listed 133 *rings of blocks*. The owner picked "Stretch at -2,471, -1,967": it was five different rings (4, 8, 10, 11 and 18 blocks) that all share the signal with the lowest id, and the 18-block one is the whole main line. The rule counted every train that stops anywhere on the network, so any loop of up to 30 blocks was reported, though most trains never enter it. The owner decided (2026-12-10) on three changes.

## What changed

- **Only trains that drive through the ring count** (domain, the owner's decision). A train counts when its predicted route (BR-A27, `RailLayout.RouteOf`) runs through one of the ring's blocks a train can stop in. A ring is reported when at least that many trains drive through it as it has blocks. `StructuralDeadlocks.RingsOfBlocks` works out each train's blocks once (`Leg.Blocks` of every predicted leg) and the ring's `Trains` lists those trains only. BR-A26, the kind's summary and the glossary's *Ring of blocks* say so. Tests: `Trains_whose_routes_keep_out_of_a_ring_are_not_counted` (three trains circling a loop of their own beside the ring); the ring fixture now gives its trains a second station, since a one-stop timetable has no legs.
- **Each ring once.** Rings were told apart by the set of their signals, so the same blocks reached through two tracks side by side came out twice. They are now told apart by their blocks. Test: `A_ring_through_the_same_blocks_by_two_tracks_side_by_side_is_reported_once`.
- **The tab names a ring by its size**: "Ring of 4 blocks at -2,471, -1,967" instead of "Stretch at …", so rings at one place differ in the list.
- **Counts in words**: "4 blocks · 1 train" instead of "blocks: 4 pieces · trains: 1 piece", for every rail risk's count (a measured number keeps "length: 120 m"). The pipe design tab keeps its own wording.
- **A train with no name** shows as "unnamed train" in a risk's trains.

Files: `src/Modules/World/SatisfactoryLedger.World.Domain/Rails/StructuralDeadlocks.cs`, `RailDesignRiskKinds.cs`; `web/src/app/world/rails/rail-design-tab.ts`, `rail-design-tab.html`; `web/e2e/rail-design.spec.ts`, `web/e2e/fixtures/api.json` (the kind's summary only: neither recorded world has a ring); `docs/domain/business-rules.md`, `GLOSSARY.md`. Tests: `World.Domain.Tests/Rails/StructuralDeadlockTests.cs`, `rail-design-tab.spec.ts`.

## .NET points worth noticing

- **`HashSet<T>.Overlaps(IEnumerable<T>)`**: true when the two share an element, without building an intersection; Java's `!Collections.disjoint(a, b)`.
- **A dictionary built from a collection** (`layout.Trains.ToDictionary(train => train, train => …)`): Java's `Collectors.toMap(identity(), …)`. A record as the key works because records compare by value; `Train` holds lists, which compare by reference, so two trains are equal only when they share those very lists: fine for a key looked up by the same instances.

## Technical choices to overrule

- **A train counts when its route touches one block of the ring**, not when it drives round the whole ring: a train standing in any one block helps fill it.
- **Only predicted legs count.** A train with an unpredictable leg counts by its predicted legs alone; on the owner's world every leg is predicted.
- **Rings with the same blocks are one ring**, whatever signals join them; it is reported at the signal of the first one found.
- **"unnamed train"** is the tab's text, not the API's: the answer keeps the save's empty name.

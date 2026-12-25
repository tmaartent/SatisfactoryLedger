# Deepen what the drones touched (#482)

The last ticket of spec #473: every shortcut in its step logs is done or carded, and the spec's diff is held to the depth rules of `CODING_STANDARDS.md`, *Modules*.

## The shortcuts

| Step log | Shortcut | Now |
|---|---|---|
| `crowded-port` | The drone risks borrow `DesignRiskNumber` from the pipes | **Done.** It lives with the shared risks, in Domain, Contracts and Results |
| `drones-from-the-save` | Two like methods in `WorldMap` | **Done.** One, `OutsideTheFlow`, finds the stations of both kinds |
| `drones-from-the-save` | `SnapshotDocument` works out the drones' burns itself | **Done** already, by #477 |
| `flight-lines` | Vehicle path lines depend on where the browser puts the click | **Done.** Measured first, then shared: `TouchLines` |
| `port-risks` | The look of a risk count is written twice | **Done.** `RiskCount`; the Trains tab had a third copy |
| `risk-family-without-design` | No caller in production | **Done** already, by #479 |
| `stations` | `Station.DronePort` is made only by tests | **Done** already, by #480 |
| `stations`, `no-fuel-nothing-to-carry` | The map and the drones document each build a world graph | **Carded**, with the figures below |
| `drones-worked-out` | `DroneFuelBurns` builds a layout with an empty name and place | **Carded:** the deep version changes BR-A16's outcome, the owner's decision |
| `flight-lines` | A fixed 112 pixels under the layer buttons | **Carded:** the deep version moves the map's opening view |

The cards are in `docs/architecture/reviews/2026-12-24.md`, *Carried to the next review*.

## The depth rules on the spec's diff

- **Done:** the Trains, Vehicles and Drones tabs each wrote how a chosen row scrolls into view. `rowInView` (`web/src/app/world/row-in-view.ts`) now does; a tab names its row.
- **Done:** the rails', vehicles' and drones' results each worked out which risks point at a train, a vehicle or a drone. `RiskReports.IndexesBy` now does; a result names whom a risk concerns.
- **Carded:** the round swatch of a row, written in the same three tabs.
- **Left:** `new Stations(snapshot.ToWorldGraph())` in three places. It is one expression; a module around it would only pass it through.

## Measured

**World graph** (debug build, Truck Test World, medians of repeated calls in one process):

| Part | Time |
|---|---|
| Reading the snapshot's JSON | 7 to 9 ms |
| The world graph | about 2.7 ms |
| The vehicle path layout | 1.6 to 2 ms |
| The whole map | 9 to 13 ms |

The 22 of 49 ms in step log `2026-12-25-stations` was mostly a cold process: there the first map took 59 ms and the next 10.7 ms. Each request reads its own document and none builds two graphs, so one graph per document would save nothing. It wasn't built, so there is no figure for after.

**Taps on vehicle paths** (Playwright, Truck Test World, spots spread over the paths):

| Project | Click beside the path, before | Tap that chooses its path, after |
|---|---|---|
| iPhone (WebKit) | 19 of 40 | 19 of 30 |
| iPad (WebKit) | 10 of 40 | 29 of 30 |
| Android (Chromium) | 0 of 40 | 30 of 30 |

The other 11 taps on the iPhone, and 1 on the iPad, were next to a vehicle: WebKit gives the click to the vehicle's button, so no path is chosen.

## Design

- **`TouchLines`** (`web/src/app/world/touch-lines.ts`) owns the invisible line and the choice of the line that was pressed. A layer gives it a look, draws its lines and hears which one was chosen, and where. Without it, both layers would know WebKit's quirk.
- **`RiskCount`** (`web/src/app/world/risks/risk-count.ts`) owns a risk count's look and wording.
- **`RiskReports`** (`SatisfactoryLedger.World.Results`, internal) gained two members, `NumberOf` and `IndexesBy`, which the results wrote or borrowed from each other. Stored results, their versions and the API are the same.

## .NET points worth noticing

- **`ILookup<bool, T>`** splits a sequence in two in one pass, like Java's `Collectors.partitioningBy`: `OutsideTheFlow(snapshot)[true]` are the stations that unload. A key without elements gives an empty sequence, not `null`.
- **The first call in a process measures the JIT**, as on the JVM: see the primer.

## Shortcuts

- **The swatch**, as carded above. Why now: only a look, and it stays the same.

## Technical choices to overrule

- **A tap on a vehicle path chooses the path that was pressed,** and its popup opens where the finger went down. This also holds for the mouse.
- **A vehicle next to a path still wins the tap in WebKit.**
- **No snapshot is kept between requests:** about 10 ms a request isn't worth the memory yet.
- **No new screenshots:** nothing looks different; what changed is what a tap in WebKit does.

## Tests

- New: `risk-count.spec.ts`, and in `vehicles-on-the-map.spec.ts` *highlights the path pressed, also when the browser puts the click beside it*. A click in that spec now starts with a press, as in a browser.
- `TouchLines` and `rowInView` are tested through the layers and tabs that use them.
- No test moved or was renamed.

# Drones worked out and listed (#477)

The snapshot held every drone and port since #475, but nothing worked with them. Now a module of their own does, a fifth job stores its answer, and the map page lists the drones.

## What was built

- **The Drones module** (`World.Domain/Drones`): `DroneLayout` takes the ports and the drones and answers the drones by name, each one's flight or none (`FlightOf`), the drones using a port (`DronesUsing`), and what each port burns (`FuelBurns`, BR-A16). `Refuelling` still decides at which end a drone refuels. This is the `refactor` commit; the burns come out as before.
- **The fifth stored kind, `drones`** (ADR-0037's amendment): `DronesDocument` goes to the analysis service, `DronesResult` (version 1) comes back. The job waits for no other.
- **`GET /api/v1/world/snapshots/{id}/drones`** reads only the stored row: 202 while pending, a problem with the reason when it failed, `holdsDrones: false` for a snapshot from before version 22.
- **The Drones tab** (`web/src/app/world/drones`), after Trains and Vehicles: a row per drone, "Copper Outpost → Iron Hub", with "Was queueing at Iron Hub for 9 min 55 s" under it.

**Tests:** `DroneLayoutTests` on hand-made layouts, `DronesResultTests` on a hand-built stored result with its version guard (ADR-0017), `WorldDronesApiTests` for the job and the endpoint, `drones-tab.spec.ts` for the rows and messages, and one journey in `e2e/drones.spec.ts`. No recorded world has a flying drone, so the journey's fleet is written by hand.

**The recording:** the owner's AppHost was running, so `record-e2e.sh` wasn't run. A throwaway integration test imported the four test worlds into the real API, and its `/drones` answers went into `web/e2e/fixtures/api.json`. The other answers weren't recorded anew. The script now waits for `/drones` too, for the next recording.

## .NET points worth noticing

- **`Comparer<string?>.Create((a, b) => …)`** is Java's `Comparator` lambda; `OrderBy(…, comparer).ThenBy(…)` is `Comparator.comparing(…).thenComparing(…)`. `DroneLayout` uses one to put ports without a name last.
- **`.OfType<DroneFlight>()`** filters out the nulls and changes the element type from `DroneFlight?` to `DroneFlight` in one go, where Java needs `filter(Objects::nonNull)`, and the type says nothing about it.
- **`is { } flight`** tests for "not null" and names the value: the `ifPresent` of a nullable.

## Design

- **`DroneLayout`** owns what a drone's flight is and who uses a port. Without it, the burns, the stored result and the later risks (#479) would each join drones to ports themselves.
- **`drone-listing.ts`** turns the answer into what the tab shows; **`drones-on-the-map.ts`** is what the map page asks, and where the flight lines come (#478).

## Shortcuts

- **`DroneFuelBurns` builds a `DroneLayout` with an empty name and place per port**, since the burns take the ports from the flow's buildables, and those of older snapshots have no drones part. The deep version is one adapter from the snapshot to the layout, for the burns and the result. It would count a drone from a home port without belts, which changes BR-A16's outcome, so not in this step.

## Technical choices to overrule

- **A drone that never flew still has a flight** when its port is paired; one whose port isn't paired has none and no row in the tab. Both are in the answer.
- **The order comes from the server:** by home port, then paired port, ignoring case, ports without a name last.
- **A drone at a port the snapshot doesn't hold** fails the whole kind, with the port in the reason, instead of leaving the drone out silently.
- **The stored result repeats each port in full** where a drone names one, so the page looks nothing up.
- **The tab always shows,** like Trains; without flights it says "No drone flies between two ports in this snapshot."
- **The page writes the duration,** to the second: "9 min 55 s", and "12 s" under a minute.

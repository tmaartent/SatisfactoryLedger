# Drone risks of a flight: no fuel, and nothing to carry (#480)

Two more drone risks (BR-A31), and the first that need both ends of a flight: *no fuel at either port* and *nothing to carry*. Fuel or cargo at one of the two ports is enough for neither to be found.

## What was built

- **Two facts per port:** whether it can refuel, and whether it has cargo to send. World works them out with `Stations` while it makes the drones document (`SnapshotToDronesDocument`), as it does for the vehicles. Cargo is the port's own inventory plus what the whole line into its cargo input holds. What a drone brought there doesn't count.
- **`DroneRisks`** compares those facts at the two ends of a flight. The risk names the home port and shows on every drone flying from it, never under the port.
- **Two more orders:** *stops it later* and *delays or wastes*. #481's crowded port goes between the two new kinds.
- **The stored result is at version 3 and the drones document at version 2,** so stored drones are worked out again.
- **On the page:** a colour and a text per kind. The rows, the lines and the explanation needed no change.

**The owner's save:** on a copy of `Clean Stop.sav` (16 drones, 28 ports) each of the five kinds is found 0 times. Ten of its ports can't refuel and 14 have no cargo to send, so the zeros come from looking at both ends. The test that counted this was thrown away.

**The recording:** the two kinds were added to the four `/drones` answers in `web/e2e/fixtures/api.json` by a script, with the texts of the stored fixture and a count of 0. They were not recorded again: the owner's AppHost holds the ports. No recorded world has a drone risk (#479), and none of the four answers holds a drone with a flight, so 0 is right.

## .NET points worth noticing

- **`is not { } route` with an early return** (`DroneRisks.KindsOfItsFlight`): after the `if`, `route` exists and isn't null. Java does the same with `if (!(o instanceof Route route)) return;`.
- **`yield break`** ends an iterator early. A Java method that builds a list would `return` the list so far.

## Design

- **`Stations`** still answers what comes over the belts and hides sorting splitters, containers and the fuel input. This is its first caller for a drone port, which ends the shortcut of #474 where only tests made a `Station.DronePort`.
- **`DroneRisks.Find`** keeps its interface: a layout in, a report out.

## Shortcuts

- **The drones document builds a world graph of its own** to ask `Stations`, as the map and the vehicle paths document do. The deep version is the one graph per snapshot that step log `2026-12-25-stations` names.

## Technical choices to overrule

- **A risk of a flight names the home port,** though it is about both; the row shows the other one.
- **Amber `#ffca28` stays for *nothing to carry*,** as in the prototype, but the margin is thin. Its colour distance (ΔE76) to the chosen line's yellow `#ffeb3b` is 18, and to the orange of *no fuel* 28; the blue and cyan kinds are much further apart. Drawn side by side at the map's thickness the three are told apart. Seen alone, amber can be taken for yellow; the row then says which it is.
- **A drone's leftover energy isn't in the rule's input at all,** so it can't cancel the risk.
- **`DronesDocument` went up to version 2,** so an analysis service of the old version refuses the document instead of missing the two facts.

## Tests

- `DroneRisksTests`: each kind with the fact at neither, one or both ports, two drones on one flight, a port without a flight, and the order.
- `DronePortSuppliesTests` (new): from a saved world to the two facts, with the same fuel on both inputs, a container behind a sorting splitter, only a fuel belt, no belts, and cargo a drone brought.
- `DronesResultTests`: both kinds in the stored fixture, and energy left in the drone. `WorldDronesApiTests`: the kinds of the endpoint.
- `drones-tab.spec.ts` and `e2e/drones.spec.ts`: the colours, the texts and the order.

# ADR-0038: A truck station burns its vehicles' fuel at the rate it saved

- **Status:** Accepted
- **Date:** 2026-12-18

## Context
A truck station takes the fuel it burns only from what the line's other consumers leave (BR-A8), because the ledger didn't know what trucks burn. ADR-0022 gave drone ports a rate and left truck stations out.

Two research tickets on the truck map ([#380](https://github.com/tmaartent/SatisfactoryLedger/issues/380), [#381](https://github.com/tmaartent/SatisfactoryLedger/issues/381)) found what 1.2 saves:

- **A vehicle burns per distance**, not per time: `mAutopilotFuelConsumption` 0.05 per cm, read as 5 MJ/m (unit unconfirmed), over each path segment's virtual length, which counts climbs extra.
- **Each truck station keeps a record per vehicle** that docks there: an average fuel per dock and an average time between docks. The station screen's fuel per minute comes from it.

No save read so far holds a truck, so neither is checked against a save yet.

## Decision
- **Fuel per minute = the sum over the station's counted vehicles of fuel per dock ÷ time between docks** (the owner, 2026-12-18, #386): the game's own figure on the station screen, as ADR-0022 takes the port screen's.
- **The records say where a vehicle refuels.** No home-station rule of ours; a record with no fuel only docks there.
- **A record counts** only when its vehicle still exists, drives by itself and has the station among its stops.
- **A station where no vehicle refuels burns nothing**, and the line bringing its fuel backs up, as for drone ports.
- **Unknown stays unknown:** a vehicle with the station among its stops but no record there yet, or a fuel the Catalog has no energy for where the records count energy, keeps BR-A8's spare.
- **The truck test world** ([#383](https://github.com/tmaartent/SatisfactoryLedger/issues/383), F1) checks the records once against virtual length × 5 MJ/m, as the drone trip cost was checked against its formula.

## Alternatives considered
- **Worked out from the paths:** each vehicle's shortest way over the paths' virtual length × 5 MJ/m, ÷ a round trip. It needs the ledger to route every truck, the unit is unconfirmed, and the round-trip time would still come from the station's records.
- **A home-station rule** as for drones (home port first, then the paired one): a truck has no home, and the records already say where it took fuel.

## Consequences
- A new snapshot version carries each station's records and each vehicle's stops. The analysis version stays: older snapshots have no records and keep BR-A8's spare by themselves, as with ADR-0022.
- ~~Averages over many docks are steadier than a drone's single latest trip~~ (see the amendment below). A truck that waited long at a busy station still lowers its rate. The game shows the same.
- Truck stations get findings of their own, mirroring the drone ports' (BR-A28).

## Amendment (2026-12-18): what the Truck Test World showed

The Truck Test World ([#383](https://github.com/tmaartent/SatisfactoryLedger/issues/383)) was read with `scripts/agent/save-trucks.sh`, comparing four saves with the station screen at the same moment:

- **The screen is the record.** Fuel per dock ÷ time between docks gave 121.4, 7.6 and 0.95 per minute where the screen showed 121, 8 and 1.
- **Fuel per dock counts items** of the fuel, not energy, so the decision's "where the records count energy" never applies.
- **The averages halve on every dock.** Each dock's amount counts for half and everything before it for the other half (100 → 6.25 → 0.78 over seven docks without a refuel). A vehicle takes fuel in whole items and only when its tank has room, so the record jumps at a refuel and then fades lap by lap. A refill from an empty tank reads very high for a few laps (121 per minute, against a truck that burns about 1).

**Kept as decided** (the owner, 2026-12-18): it's the figure the game gives the player, so the ledger relies on it too. A station's rate is a reading at the moment of the save, not a steady rate.

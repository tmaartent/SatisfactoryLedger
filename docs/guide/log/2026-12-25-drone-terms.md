# The terms and risk rules for drones on the map

From the wayfinder map #463. Branch `docs/drone-terms`. Docs, and one line in the list of untested rules.

## What changed

- **`GLOSSARY.md`** gains **Flight line** (the arc the map draws for a drone) and **Drone risk** (a design risk of one drone's flight), both decided by the owner on 2026-12-25. **Drone route** now says to avoid "route" on its own, which is a train's or a vehicle's way.
- **`docs/domain/business-rules.md`** gains **BR-A31**, the drone risks and the rule for each (#467, the owner 2026-12-25), and the glossary **Crowded port**.
- **BR-A31** also says what the Drones tab counts per row and in what order the rows stand: risks first, unlike the Trains and Vehicles tabs, which stay by name (#471, the owner 2026-12-25).
- **The untested rules list** names BR-A31 until the drones spec (#473) tests it.

`Clean Stop.sav` (16 drones, 28 ports) was read with a throwaway dump tool, not committed. None of the agreed risks fires there. It does hold a pairing without a drone, which is harmless, and drones waiting at full outputs.

## Why

The tickets of #463 and the spec that follows use these words, so they are written down before the spec.

## Shortcuts

None in the code. BR-A31 marks its two times and *dock held by a parked drone* as provisional, until the Drone Test World (#470).

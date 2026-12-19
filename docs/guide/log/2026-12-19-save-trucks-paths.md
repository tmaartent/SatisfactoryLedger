# The truck save tool prints the vehicle paths

From the wayfinder map #379, ticket #383 "A truck test world". Branch `chore/save-trucks-paths`.

## What was built

- **`--paths`** on `tools/SatisfactoryLedger.SaveTrucks` (and `scripts/agent/save-trucks.sh`) prints every vehicle path piece (`Build_VehiclePath_*`) with everything it saves: its spline, its start and end nodes, its path blocks and the game's verdict per vehicle type (`mValidationData`). `SaveContents.Paths()` finds them.

## What it showed

On the Truck Test World, the path type is saved as the piece's class (`Build_VehiclePath_Universal`, `Build_VehiclePath_Tractor`), and its verdicts name exactly the vehicle types it takes: three on a universal piece (tractor, truck, explorer) and one on a tractor piece. Every verdict was `Valid`, the steep piece over terrain included. Detail on #383.

## Shortcuts

None.

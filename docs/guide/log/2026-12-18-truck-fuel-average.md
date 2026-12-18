# A truck station's fuel rate is a reading at one moment

From the wayfinder map #379, ticket #383 "A truck test world". Docs only, branch `docs/truck-fuel-average`.

## What changed

- **ADR-0038 has an amendment** with what the Truck Test World showed. The station screen equals fuel per dock ÷ time between docks (121, 8 and 1 per minute against the saved 121.4, 7.6 and 0.95). Fuel per dock counts items. Both averages halve on every dock, so the rate jumps at a refuel and fades lap by lap. The old consequence "averages over many docks are steadier" is struck through.
- **BR-A28** says the same in one passage: items, halving, a reading at the moment of the save.

## Why

- **The owner kept the rule** (2026-12-18): it's the figure the game gives the player, so the ledger relies on it. The alternative, a steady rate worked out from the route's length, was offered and not chosen.
- The numbers come from `scripts/agent/save-trucks.sh` (PR #395) on four saves, each read against the station screen at the same moment. The detail is on #383.

## Shortcuts

None.

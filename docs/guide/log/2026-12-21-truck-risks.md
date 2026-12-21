# Which truck risks, and the rule for each

Grilling on #387, branch `docs/387-truck-risks`. Docs only.

## What changed

- **`docs/domain/business-rules.md`**: two new rules, mirroring the rails' BR-A26 and BR-A27.
  - **BR-A29, vehicle path design risks from the layout:** *station off the paths*, *dead end*.
  - **BR-A30, vehicle risks:** *not enough stations*, *station unreachable*, *no fuel on the route*, *incompatible station*, *fuel stop can't keep up*, *wait cycle at intersections*, *station on a through path*. Routes are predicted by the shortest way by saved virtual length, with no tolerance. Risks are worked out, and a vehicle's saved error is its status.
- **`GLOSSARY.md`**: new *intersection group*, *through path*, *vehicle path design risk* and *vehicle risk*. *Wait cycle*, *route* (of a vehicle), *virtual length* and *vehicle error* now say what the Truck Test World showed.
- **`tests/SatisfactoryLedger.ArchitectureTests/untested-rules.txt`**: BR-A29 and BR-A30 under #379, as BR-A28 is, until the trucks' spec tests them.

## Why

The owner decided the kinds and their rules in four rounds, from what the Truck Test World (#383) showed for each checklist item. Each kind's source is that item, or the game's error.

## Settled after the rounds

- **The fuel split** in *fuel stop can't keep up* was first split by the cost of the leg arriving at each fuel stop. The F3 check showed a vehicle refuels only when its tank runs low, at whichever stop it's at, so the owner made it an even split over the stops that can refuel it.

## Still open

- **No fuel on the route** has no item in the test world yet: a truck with an empty tank on two stations without fuel.

## Shortcuts

None.

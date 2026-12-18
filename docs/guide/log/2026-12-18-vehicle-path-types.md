# The five vehicle path types

From the wayfinder map #379, the owner's note on which vehicles drive which paths. Docs only, branch `docs/vehicle-path-types`.

## What changed

- **GLOSSARY.md has the term vehicle path type**: the game's five kinds of vehicle path and which vehicles each takes. A universal vehicle path takes tractors, trucks, fluid trucks and explorers. A tractor path takes only tractors, a truck path trucks and fluid trucks, an explorer vehicle path only explorers, and a factory cart vehicle path only the factory cart.
- **Vehicle path** now says its type decides which vehicle types may drive it.

## Why

- **The owner named the types** (2026-12-18). The truck risks need them: a vehicle routed over a path its type isn't allowed on (B6 in the truck test world, #383) is a risk only once it's known which type takes which vehicle. The factory cart doesn't drive on a universal path.

## Shortcuts

None.

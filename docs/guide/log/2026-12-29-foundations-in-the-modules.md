# Where foundations and floors go in the modules

**Kind:** other

From the wayfinder map #531, ticket #537. Branch `docs/foundations-in-the-modules`. Docs only.

## What changed

- **ADR-0039** (new): foundations are stored beside the snapshot document, slabs and floors are worked out on request, two answers carry them, and each concept has one module that owns it. It amends ADR-0016.
- **BR-W16** (`docs/domain/business-rules.md`): a slab more than 15 m below the factory's lowest machine starts no floor.

## Why

Joining the 93,005 foundations of the owner's world into slabs took 0.25 to 0.4 s in a quick C# version, so a background job isn't worth its pending and failed states. The 15 m is where a factory's 3D view already ends: at 25 m, about 20 factories got an extra floor 1 in the prototype, a deck far below without machines.

## Shortcuts

None: no code.

## Technical choices to overrule

- The pieces get a column of their own, not a place in the snapshot document.
- Slab numbers are worked out again for each answer and never stored.
- The limit of 1 second above which slabs become a stored kind.

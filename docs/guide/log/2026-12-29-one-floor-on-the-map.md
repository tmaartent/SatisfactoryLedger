# One floor at a time on the map

**Kind:** other

From the wayfinder map #531, ticket #536. Branch `docs/one-floor-on-the-map`. Docs only.

## What changed

- **BR-W16** (`docs/domain/business-rules.md`): on the map a factory shows one floor or all of them. Showing any floors together stays, in 3D only.

## Why

The owner tried a prototype on their own world (branch `prototype/foundations-on-the-map`, never merged). From above, floors shown together cover each other, so mixing them only confuses. One floor by itself is useful: two floors of Ficsite Trigons show entirely different machines.

## Shortcuts

None: no code.

## Technical choices to overrule

- The ground slab stays on the map when floor 1 is hidden: it belongs to no factory, and the rest of the world stays as it is.
- A factory with fewer than two floors gets no lift panel on the map, and no height slider there either.

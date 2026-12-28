# The terms and rules for foundations

**Kind:** other

From the wayfinder map #531. Branch `docs/foundation-terms`. Docs, and one line in the list of untested rules.

## What changed

- **`GLOSSARY.md`** gains **Slab** and **Ramp** (#533), and **Floor**, **Subfloor** and **Factory footprint** (#534), decided by the owner on 2026-12-28.
- **`docs/domain/business-rules.md`** gains **BR-W15**: what makes a slab, and which factory it belongs to; and **BR-W16**: what starts a floor of a factory, and what is shown and hidden with it.
- **The untested rules list** names BR-W15 and BR-W16 until the spec from #531 tests them.

## Why

The next tickets of #531 and its spec use these words, so they are written down before the spec.

## Shortcuts

None: no code.

## Technical choices to overrule

- The 5 cm the owner allowed in height is used for the gap between two edges too.
- Machines of no factory are ignored below a slab, as the owner decided for those on it.
- An empty subfloor stays a subfloor; an empty slab above the last floor is part of the roof.
- Slabs are compared inside the factory footprint only, so a deck shared with other factories doesn't make a factory's floors subfloors.
- The 60% and the 4 m of BR-W16 are the owner's, provisional until the 3D prototype (#535).

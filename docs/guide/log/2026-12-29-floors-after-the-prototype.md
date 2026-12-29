# The floor rules after the 3D prototype

**Kind:** other

From the wayfinder map #531, ticket #535. Branch `docs/floors-after-the-prototype`. Docs only.

## What changed

- **BR-W16** (`docs/domain/business-rules.md`): a slab is a subfloor below **75%** of the slab above it, was 60%. Any floors can be shown together, so a middle one can be hidden. The 4 m stays.
- **BR-W15:** quarter pipes still make no slab, but are drawn.

## Why

The owner tried a prototype on their own world (branch `prototype/foundations-in-3d`, never merged). At 60% the raised level inside each storey of four factories (stators, rotors, cable, AI limiters) counted as a floor of its own. From 75 to 80% those are right and no other factory changes; at 85% Aluminium Ingots loses a real floor. The owner first said 80%, then agreed to 75% for the room it leaves.

## Shortcuts

None: no code.

## Technical choices to overrule

- A quarter pipe, or a ramp on no slab, is hidden with the floor at its height.

# Where power goes in the modules

**Kind:** other

From the wayfinder map #561, ticket #568. Docs only.

## What changed

- **ADR-0040:** power is a sixth stored result, and the first that also follows the factories. It names what a snapshot stores, the three answers, and the module that owns each concept.
- **ADR-0016 and ADR-0037:** each points to it.
- **ADR-0021 and `possible-enhancements.md`:** corrected. Only biomass burners follow a grid's demand, and a save does hold what each power user asks for. The decision to count generators at full power stands.
- **BR-A24 and BR-A31:** a pump or drone port on a grid without power counts as without power. One that was turned off by a power switch doesn't, and in a world with the "No Power" rule on neither risk is reported.

## Why

The owner decided these on 2026-12-31, in two rounds. A stored result was the owner's choice over working power out on request, which was recommended because factories change. The second round settled how a stored result follows them.

Not measured: how long the grids, the risks and the plans take to work out. Not checked: whether the game's map gives a geyser's purity.

## Shortcuts

None: no code.

## Technical choices to overrule

- Grids are worked out from the wires, with the save's circuits only as a check in a test.
- An outdated result isn't worked out again at startup, only when it's asked for, so old snapshots cost nothing.
- The five test worlds have the "No Power" rule on, so the tests of the pump and port risks have to turn it off in the loaded data.

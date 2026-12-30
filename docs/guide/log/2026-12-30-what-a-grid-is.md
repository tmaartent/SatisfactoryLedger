# What a grid is, and what it makes and uses

**Kind:** other

From the wayfinder map #561, ticket #564. Branch `docs/564-power-grid-terms`. Docs only.

## What changed

- **`GLOSSARY.md`**, a new section *Power*: grid, grid without power, now / everything running / peak, with the fuel it gets, open switch, power user, power switch, priority switch.
- **BR-W17** (`docs/domain/business-rules.md`): what a grid is, how it's named, and two grids an open switch could join.
- **BR-W18:** what a grid uses and makes, with batteries, unknown use, geothermal and the Alien Power Augmenter.
- **BR-W19:** what counts towards a factory's power use, and a factory on several grids.
- **BR-A15:** a factory's own generators make their power "with the fuel they get"; it was called "now".
- **`untested-rules.txt`:** the three new rules, until the spec that builds them.

## Why

The owner decided these on 2026-12-30, from the research on the save (#562) and on the game (#563). "Power user" and "power switch" are new words because a consumer takes items and a switch is a track's. For power, "now" is the moment of the save, since that is what trips a grid; BR-A15's figure is an average over time, so it got another name.

## Shortcuts

None: no code. The factory page still says "now" for BR-A15's figure; the first power spec changes it.

## Technical choices to overrule

- The new rules are in the *World* section, as they read the save and need no flow analysis.

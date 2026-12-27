# The architecture review of 2026-12-27

**Kind:** other

## What changed and why

- **The review** is `docs/architecture/reviews/2026-12-27.md`: ten cards and three likely bugs, from reading the code. The owner chose nine cards and dropped card 8.
- **BR-A24** has the order of the 16 pipe risk kinds.
- **ADR-0024** is amended: a loose end is red on the map too, and a chosen train's route is drawn in an area's view.

These are decisions; no code has changed yet.

## Shortcuts

None.

## Technical choices to overrule

- **The order of work:** bugs first, then the risk answers (cards 1, 7, 9, 4), then the web modules (10, 5, 3, 2). Card 3 comes before card 2, so that the buildings start on the shared layer.
- **ADR-0029 is amended with card 9**, not now: its line that a pipe risk has no order is true until then.

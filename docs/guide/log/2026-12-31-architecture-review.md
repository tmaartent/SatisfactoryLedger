# The architecture review of 2026-12-31

**Kind:** other

## What changed and why

The review is `docs/architecture/reviews/2026-12-31.md`: eight cards and seven likely bugs, from reading the code. The owner starts with card 2 (the map's view), then card 1 (what the map shows), and dropped none.

Decided for card 2: a linked building keeps the view when its factory arrives later, and once the player has moved the map, nothing that was still loading moves it. No code has changed yet.

## Shortcuts

None.

## Technical choices to overrule

- **The order of work** follows the open tickets: card 1 before #570, cards 3, 4, 5, 6 and 7 each before the power ticket that needs it.
- **No ADR and no glossary term for card 2:** it's how a page behaves, not the domain.

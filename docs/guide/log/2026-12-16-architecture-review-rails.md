# 2026-12-16 · The architecture review of the rail work

A docs-only step: `/improve-codebase-architecture`, 75 step logs after the last review, then `/wayfinder` to bundle its cards.

## What changed

- **The review**, `docs/architecture/reviews/2026-12-16.md`: eight cards on the rail modules, the hot spot of those steps. The report with the before and after diagrams is a private page, [Rail architecture review](https://claude.ai/artifact/51ryDwfQaXNY8zzUEw2sN3); GitHub takes no HTML attachment.
- **The map**, [Wayfinder: deepening the rail modules](https://github.com/tmaartent/SatisfactoryLedger/issues/332): its destination is one spec built from the cards that stay in. Eight grilling tickets, one a card; the card 2 and card 6 tickets wait on card 1's, card 4's on card 3's. Each card's **Status:** line points at its ticket.
- **Two terms in the glossary** (the owner, 2026-12-16): *rail design risk* and *train risk*, used by the code, the API and the two tabs but defined nowhere. They stay two families, as #266 and #267 decided.

## Technical choices to overrule

- **The report as a private claude.ai page** rather than an HTML file in the repo (the owner chose it while charting).
- **Ticket order on the map:** card 3 first (the review's top recommendation), then 1, 2, 4, 5, 6, 7, 8.

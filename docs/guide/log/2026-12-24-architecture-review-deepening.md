# 2026-12-24 · The architecture review after the vehicles at their saved place

A docs-only step: `/improve-codebase-architecture`, 23 step logs after the 2026-12-22 review, which is still open.

## What changed

- **The review**, `docs/architecture/reviews/2026-12-24.md`: seven cards. Four carry over the 2026-12-22 review's open candidates (its cards 2, 3, 4 and 7), widened where the code had grown.
- **Every card is a ticket of #449**, which `/implement-spec` can run: #450 to #458, with #428 (2026-12-22 card 6) as a sub-issue, and #459 last. Tickets that need another's module are blocked by it; two pairs that share a large file (`map-page.ts`, `area-page.html`) are left to one implementer in turn.
- **The owner's decisions:** the flow analysis moves into `snapshot_results` (card 4), the risk tabs are alike on both pages (card 5), a truck station says the analysis's line where it's known (card 6), and the solver's code moves without changing a figure (card 7).
- **ADR-0037 is amended** for card 4; ADR-0017's status and the ADR index point at it.

## Technical choices to overrule

- **One parent for all cards**, not a PR per card: the integration branch of `spec-run` runs them side by side, and #459 closes both reviews.
- **#428 is blocked by #450,** so the pipe risks join layers that already name their own pieces, and **#457 by #428**, so the risk choice is grown by one ticket at a time.
- **#451 and #453, #452 and #428 share a file without a blocker,** to keep the first wave at five implementers.
- **The before and after diagrams aren't kept.** They're in the HTML report in the scratchpad of this session; the review has the text of every card.

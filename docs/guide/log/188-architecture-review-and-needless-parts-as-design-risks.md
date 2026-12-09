# Step 188 · Architecture review, and a needless part is a design risk

Docs only, branch `docs/design-risk-advised-against`.

## What changed

- **`docs/architecture/reviews/2026-12-09.md`**: the review of the 50 steps since 2026-11-28, all on the Pipe design work. It has six cards and the order the owner chose. Card 1 is grilled and decided; its spec comes next.
- **`GLOSSARY.md`**: a **Design Risk** is now a pattern the Pipeline Manual *advises against*: one that will fail, or a **Needless Part**. A needless part is a design risk whose part does nothing where it's built. "risk" comes off the needless part's _Avoid_ list.
- **`docs/domain/business-rules.md`**: BR-A24 opens with "advises against" and names the needless parts. BR-A25 says they are design risks, minor but listed and counted like the others.

## Why

The owner, 2026-12-09: a needless part adds complexity, so it is a design risk too, even if minor. That reverses "not a design risk", decided earlier the same day. Keeping two concepts had cost a second copy of the design risk pipeline (card 1), and one concept lets that copy go. The code still says the opposite until card 1's spec is built: two kinds of record, two sections in each tab, and a factory tile that leaves needless parts out.

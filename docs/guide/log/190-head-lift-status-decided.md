# Step 190 · One head lift status per piece, and short of head lift as a design risk

Docs only, branch `docs/head-lift-status`.

## What changed

- **`GLOSSARY.md`**, *Head Lift*: each piece with an estimate has one **head lift status**: **within head lift**, **near the limit** or **short of head lift**. "Reached" was avoided: the glossary already says _Avoid: reach_, and BR-A23 uses "reaches" for something else.
- **`docs/domain/business-rules.md`**: BR-A22 gets the statuses, one 0.05 m tolerance at both limits, one number per status, and the map's colours. BR-A24 gets a new kind, **short of head lift**.
- **`docs/architecture/reviews/2026-12-09.md`**: card 5 is grilled and decided.

## Why

The back end decided *near the limit* with a 0.05 m tolerance, and the web decided *short* from the sign of a spare rounded to 0.1 m. They agreed only by chance. A pipe near the limit also said "to spare" in its tooltip while being listed as a design risk. One status, decided once, fixes both. The owner then chose to list a pipe short of head lift among the design risks: it is one that will fail, the glossary's own definition.

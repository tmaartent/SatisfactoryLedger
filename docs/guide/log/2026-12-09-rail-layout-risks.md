# Rail design risks from the layout

From the wayfinder map #260, ticket #266 "Which layout risks, and the rule for each". Docs only, branch `docs/rail-terms`.

## What changed

- **BR-A26** in `docs/domain/business-rules.md`: the rail design risks found from the layout alone, the rule for each, their order, where they sit and where they're shown.
- **GLOSSARY.md**: signal error, ring of blocks, unused rail network, and *not joined* under dead end.

## Why

- **The game's signal errors are ours to work out.** The save doesn't keep them (research on #263), so each becomes a design risk kind quoting the game's wording, and the candidates they cover (an unsignalled loop, a station in a path block) get no rule of their own.
- **Order, not severity.** Pipe risks have none either: one list, needless kinds last. Rails order what stops trains, then what can lock or collide, then the minor kind.
- **A ring of blocks only when the trains can fill it.** Every one-way main line built as a loop is a ring; reporting each would flag most worlds.
- **Layout risks only on the Rail design tab.** The trains tab keeps the risks that belong to one train (#267), amending #265's verdict.

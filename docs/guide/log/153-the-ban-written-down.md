# Step 153 · The ban written down

Ticket #135 of spec #134 (no comments in the code). Docs only: the ban and the four decisions that lived only in a comment are recorded before any comment goes. Branch `refactor/no-comments-135`.

## What changed

- **[ADR-0036](../../adr/0036-no-comments-in-the-code.md), accepted:** no comments in hand-written source (C#, TypeScript, HTML, SCSS, tests included); config files and generated code out; directives stay with no text after them; the comment finder in the architecture tests and the local ESLint rule enforce it, with an allowlist that only shrinks; `BR-…` links move into tests as a `Rule` trait or a `describe` title, and a rule-coverage check keeps every live rule tested. The trade-off: hover docs and comment links lost, nothing left behind when code moves. Listed in the ADR index.
- **ADR-0018, amended:** the analysis service takes its messages inline (ack after the handler is done, so a crash leaves the message on the queue) and one at a time. Checked against `AnalysisService.AddAnalysisService`: both queues use `ProcessInline()`.
- **ADR-0007, amended:** a list of value objects inside an entity is one `jsonb` column through a private `List<T>`; EF Core binds only scalars to a constructor. Checked against `GeneratorConfiguration`, `DronePortConfiguration`, `FootprintConfiguration`, `RecipeConfiguration` and the Catalog's domain classes.
- **`CODING_STANDARDS.md`:** one line on the ban at the top, and a new *Persistence* section with the rule that a transaction you open yourself runs inside the execution strategy (`ImportMapArtHandler`, `ImportIconsHandler`).
- **The fourth decision,** each host's `Program` class, stays in the primer's entry *Top-level statements make a public `Program`*, as the spec says; ADR-0036 points there.

## Technical choices to overrule

- **ADR-0007's amendment names three ways, not one.** The code stores a value object inside an entity three ways: a list as a `jsonb` column (fuels, volumes, inputs and outputs), a single value as a complex property (a node's position, an import's counts), and large values as an owned table (icons, map art tiles). The spec named the first; the other two share the same constructor comment, so the amendment says which is which.
- **ADR-0018's amendment covers the arrangements' queue too:** it is also `ProcessInline()`, and ADR-0027 says only "one message at a time".
- **ADR-0018's amendment says what inline doesn't cover:** a message waiting for a scheduled retry is in memory, not on the queue.
- **The transaction rule also names the other case,** a library's own transaction (Wolverine's outbox), where `WorldModule` turns retries off instead. Without it the rule would read as if `WorldModule` broke it.
- **The type-assertion bullet in the coding standards changed:** it asked for "the reason after `--`", which the ban now rejects. It now asks for a stand-in named so it says what it is.
- **ADR-0007 stays *Proposed*:** an amendment doesn't decide its status; that's the owner's.

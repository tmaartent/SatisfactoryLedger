# ADR-0036: No comments in the code, enforced by the build

- **Status:** Accepted
- **Date:** 2026-12-07

## Context
An audit of `main` on 2026-11-28 (issue #70) counted about 3,000 comments over 6,200 lines in hand-written code: production C# and TypeScript, the HTML and SCSS, and the tests. They carry 564 references to a business rule (`BR-…`), 182 to an ADR, 151 `<see cref>`, 97 to a step and 221 dates of when the owner asked for something.

Their text is mostly right: no reference dangles, and a sample of 40 found one stale comment. They go stale another way, which no check sees: when code moves or is deleted, its doc comment stays behind on top of the next member. The audit found 9 such orphans. A name can't be left behind like that: it moves with its code.

What the comments say mostly lives elsewhere already: the reasons in the ADRs, the rules in `docs/domain/business-rules.md`, the terms in `GLOSSARY.md`, the steps in the step logs, the owner's dated requests in `git log`. Four decisions lived only in a comment; they're written down before the comments go (see Consequences).

## Decision
The code is the documentation: names, types and tests say what it does. *(Decided by the owner, 2026-12-07, spec #134.)*

- **No comments in hand-written source:** the backend, the tools, the tests and the web app, as C#, TypeScript, HTML and SCSS, inline templates and styles included.
- **Out of scope:** config files (project files, build props, lint and CI config, app settings), where a reason with nowhere else to go (why a package is pinned) keeps its place; and generated code (EF migrations, the generated API client).
- **Directives stay, with no text after them:** `#pragma warning`, `/// <inheritdoc/>`, `eslint-disable…` and `@ts-expect-error`. An ESLint directive carries no `-- reason`. No prose exception of any kind, a library workaround included: it gets a name that says it's one, an entry in the primer, and a test that reproduces it where one can.
- **The build enforces it:**
  - for C# and the HTML and SCSS, a test in `SatisfactoryLedger.ArchitectureTests` runs a comment finder over the source tree. C# is read through Roslyn's comment trivia, not a regex, so a `//` in a string or a URL isn't a comment;
  - for TypeScript, a local ESLint rule in the lint that CI already runs;
  - while the comments are being removed, both read an allowlist of the files that still hold some. Each module's commit removes its own lines, and the last commit deletes the list.
- **The link from code to its business rule moves into the tests:** a `BR-…` comment becomes a `Rule` trait on the test that covers that code (`[Trait("Rule", "BR-A9")]`, run with `dotnet test --filter Rule=BR-A9`), or part of a `describe` title in a TS spec or e2e file. Where no test covers the code, one is written that carries the rule.
- **Every live rule is carried by a test:** a rule-coverage check in the architecture tests reads the rule IDs from the business rules, superseded rules left out, and fails on a live rule no test carries. The rules untested today are listed in it explicitly, each with a ticket of its own; that list only shrinks.
- **The `ADR-…` references and the "asked YYYY-MM-DD" dates go without replacement:** the ADRs, the step logs and `git log` hold them.
- **A name changes where a comment explained it,** anywhere, the API contract and the database included: nobody outside this repo depends on them. A rename of a stored name comes with a migration that rewrites the stored data.

## Alternatives considered
- **A rule in `CODING_STANDARDS.md` only, checked by the review:** no tooling, but the 9 orphans show what a review misses. The standards keep one line, so a review knows why the check exists.
- **Production code only, tests left alone:** less work, but the rule links would have nowhere to go, and a test's comment goes stale the same way.
- **Exceptions for a library workaround, or for a reference a name can't carry:** each one invites the next "just this one". A workaround gets a name and a test; a rule reference gets a trait.
- **A regex for C# comments:** simpler, but it takes the `//` in `"https://…"` for a comment. Roslyn already knows what is one.
- **XML doc comments kept for the IDE, with `GenerateDocumentationFile`:** hover docs and a compiler that checks `cref`. They are the comments that went stale as orphans.

## Consequences
- **Lost:** the IDE's hover docs on our own members, and the link from a comment to its rule or ADR. A rule's code is found by its trait or `describe` title, an ADR's by searching the ADR's own text for the names it gives.
- **Gained:** nothing can be left behind when code moves. A rule's tests run by its ID, and a new live rule can't land without a test that carries it.
- **A new comment fails the build,** in `dotnet test` or `npm run lint`, the same places that fail on style.
- **The four decisions found only in comments are written down first:** the analysis service's delivery mode and concurrency in [ADR-0018](0018-analysis-as-a-separate-service-over-rabbitmq.md); value objects as one `jsonb` column in [ADR-0007](0007-postgresql-ef-core.md); a transaction inside the execution strategy in `CODING_STANDARDS.md`; and each host's `Program` class in the primer's existing entry, *Top-level statements make a public `Program`*, which the compiler and the integration tests already guard.
- **Big refactors ahead:** the World module and the web app's world pages hold most of the comments (about 2,700 and 1,600 lines). They go module by module, one `refactor:` commit each, the renames that reach the database or the contract in commits of their own before.

# Step 155 · The rule-coverage check

Ticket #137 of spec #134 (no comments). The link from code to its business rule moves out of comments and into the tests, and the build now checks that link: a live business rule that no test carries fails `dotnet test`. Branch `refactor/no-comments-137`.

## What was built

- **`RuleCoverage.Uncovered(businessRules, tests)`** takes the text of `docs/domain/business-rules.md` and the test files as `TestSource(Path, Text)`, and returns the live rules that no test carries, in the doc's order.
  - **A rule** is a table row starting `| **BR-…** |`. A row whose rule text starts with `*Superseded` (BR-W7, BR-W12 today) is left out, as the doc marks a superseded rule.
  - **A C# test carries a rule** with `[Trait("Rule", "BR-A9")]`.
  - **A web test carries a rule** by naming it in a `describe` title (`describe(…)` or Playwright's `test.describe(…)`, in `'`, `"` or `` ` `` quotes). An ID in an `it` title doesn't count. The path's `.ts` decides which of the two it reads.
- **`RuleCoverageOverTheTreeTests`** runs it over `tests/**/*.cs` (not `bin/`, `obj/`) and `web/src` and `web/e2e`'s `*.spec.ts`, with two tests:
  - every live rule is carried by a test or listed in `untested-rules.txt`;
  - every rule in that list is still live and still uncarried, so a ticket that tests a rule has to remove its line.
- **`untested-rules.txt`** starts with 79 rules: every live rule but BR-W5, which `factory-draft.spec.ts` already carries in its `describe` title. One per line, sorted ordinally (BR-A10 before BR-A2), as `sort` with `LC_ALL=C` writes it.
- **`dotnet test --filter Rule=BR-A9`** runs a rule's C# tests (checked with a trait put on one test and taken off again). Over the whole solution it needs `--ignore-exit-code 8`, since every other test project ends with "zero tests ran"; the primer has it.

Files: `tests/SatisfactoryLedger.ArchitectureTests/RuleCoverage.cs`, `TestSource.cs`, `RuleCoverageTests.cs`, `RuleCoverageOverTheTreeTests.cs`, `untested-rules.txt`; `docs/guide/primer.md` (Testing).

## Technical choices to overrule

- **A regex, not Roslyn, for the trait.** The trait is one attribute of a fixed shape; Roslyn (which the comment check of #136 brings) would also see a trait behind `#if` or a constant, which no test here has. Once comments are banned, a trait in a comment can't happen either.
- **The snippet tests use made-up IDs (BR-Z…).** The check reads its own test project too, so a snippet with `BR-A1` would make the real BR-A1 count as tested.
- **The list is checked both ways** (a stale entry fails), so it is a ratchet, not only an allowlist. The spec only asked for the first direction; the second is what makes "removing the entry is the ticket's done-when" hold.
- **Superseded is read from the rule text's start (`*Superseded`),** the one way the doc marks it. Rules "on hold" (the Blueprint Design and Factory rules, after ADR-0012) count as live: they stay in the list until they're tested or the doc supersedes them.
- **`RepositoryRoot` is copied** from `SourceLayoutTests` rather than moved into a shared type, so this step doesn't touch the file #136 works next to. One of the two should move home when the branches meet.

## Design

- **The module that owns the concept:** the architecture tests; no production interface changes. The interface is one function, text in and a list out, as the spec agreed.
- **Deletion test:** `RuleCoverage` passes: without it, the doc and the tests drift apart unseen. `TestSource` is a two-field record that lets the snippets name a path, which decides the language; a `(string, string)` tuple would do but reads worse at the call site.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **`[Trait("Rule", "BR-A9")]` and `--filter Rule=BR-A9`:** xUnit's name-value label on a test, filtered by the test platform. | JUnit 5's `@Tag("BR-A9")` and Maven's `-Dgroups=BR-A9`; a tag is a value only, a trait has a name too. |
| **Exit code 8 over a solution:** a filtered run over many projects fails on every project with no match, unless `--ignore-exit-code 8`. | Maven Surefire doesn't fail a module where no test matches `-Dgroups` by default (`failIfNoTests` is off); MTP is strict the other way round. |
| **`[GeneratedRegex]` with a named group and a backreference** (`(?<quote>['"`])(?<title>.*?)\k<quote>`): the regex is compiled at build time into a partial method. | `Pattern.compile` at class load; Java's named backreference is `\k<quote>` too. |
| **A collection expression with a spread** (`[.. tests.SelectMany(CarriedRules)]`) fills a `HashSet<string>` or a `List<string>`, whichever the target type is. | `stream().collect(Collectors.toSet())` or `toList()`, chosen by the call, not by the variable's type. |

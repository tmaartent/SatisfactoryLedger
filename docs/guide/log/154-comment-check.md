# Step 154 · The comment check, with the allowlist

Ticket #136 of spec #134 (no comments, ADR-0036). The build now fails on a comment in a hand-written source file that isn't on the allowlist, and the nine orphaned doc comments of #70 are gone. Branch `refactor/no-comments-136`.

## What was built

- **The comment finder** (`tests/SatisfactoryLedger.ArchitectureTests/Comments/CommentFinder.cs`): `CommentFinder.CommentsIn(text, language)` gives the comments in a file's text that aren't directives, each with its line. C# goes through Roslyn's comment trivia; HTML and SCSS through a scan that skips quoted attribute values and `{{ }}` (HTML), and strings and `url(…)` (SCSS). A doc comment that is only `<inheritdoc/>` is allowed; a `#pragma` is directive trivia, not a comment, but a comment after one is found.
- **The check over the tree** (`Comments/NoCommentTests.cs`), three tests:
  - no `.cs` file under `src`, `tests` and `tools`, and no `.html` or `.scss` under `web/src`, holds a comment unless it's on the allowlist. Left out: `bin`, `obj`, EF `Migrations` and the generated API client (`web/src/app/api`);
  - every file on the allowlist exists and, when it's a C#, HTML or SCSS file, still holds a comment (the ratchet);
  - the allowlist is sorted.
- **The ESLint rule** (`web/eslint-rules/no-comments.js`): reports every comment in `src/**/*.ts` and `e2e/**/*.ts`, and in their inline templates, except `eslint-disable…`/`eslint-enable` with rule names only and a bare `@ts-expect-error`. A directive with `-- reason`, or `@ts-expect-error` with text, is reported. Its tests (`no-comments.test.js`, `RuleTester` on `node:test`) run before every `npm run lint`, as `prelint`.
- **The allowlist** (`comment-allowlist.txt`, at the root): 771 files, generated from the tree by the two checks themselves: 676 C#, HTML and SCSS files from the architecture test's failure message, 95 TS files from `eslint -f json`. The ESLint config reads the `web/` lines into the rule's `ignores`, each as the file and `file/**`, so the file's inline templates are ignored with it.
- **The nine orphans deleted:** `GameClasses.cs`, `SaveFileReader.cs`, `GeneratorDocument.cs`, `TestWorld.cs`, `area-page.ts`, `arrangement-page.ts` (two), `belt-floor-3d.ts` (two). Every one of those files still holds other comments, so all stay on the allowlist.

## Technical choices to overrule

- **The allowlist lives at the root**, as `comment-allowlist.txt`, since both the architecture tests and the web lint read it; neither side owns it.
- **The rule's tests run with `node --test` as `prelint`**, not in `npm test`: `ng test` bundles specs for jsdom, and ESLint is a Node library. CI's lint step runs them without a change to `ci.yml`.
- **`app.config.ts` is in scope:** it's code (the app's providers), not a config file like `playwright.config.ts`, which the rule leaves out with every other `.ts` at `web/`'s root.
- **External HTML templates are checked only by the architecture test,** inline ones only by ESLint, so each file has one checker.
- **The ratchet can't see a stale TS entry:** the architecture test knows no TS, and ESLint doesn't report an unused ignore. A clean TS file left on the list goes unnoticed until the list is deleted.
- **Not checked:** inline component `styles` (ESLint has no CSS parser here; none holds a comment today), `web/e2e/record.mjs` (outside the lint's patterns) and comments in `#if`-disabled C# code (Roslyn reads that as disabled text).
- **Roslyn is pinned** in `Directory.Packages.props` at 5.0.0, the version Wolverine already brings, so nothing else moves.

## Design

- **The module that owns the concept:** the architecture tests own "a source file holds no comment" for C#, HTML and SCSS; the web lint owns it for TS. No production interface changes.
- **One repository root:** `SourceLayoutTests`, the comment check and #137's rule-coverage check each had a private `RepositoryRoot()`; after merging #137, `Repository.Root()` is the one they share, in a `refactor:` commit of its own.
- **Deletion test:** `CommentFinder` passes: its three scans are the knowledge the check needs, and the tests reach it through one function. `SourceLanguage` and `SourceComment` are the finder's input and output. The allowlist goes in the spec's last commit; the check stays.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **Roslyn as a library:** `CSharpSyntaxTree.ParseText(text)` parses any C# text without a project or a compilation, and keeps every comment as trivia (primer: Comment trivia). | JavaParser does the same for Java; `javac`'s own tree API needs a `JavaCompiler` task. |
| **Raw string literals** (`""" … """`, or `"""" … """"` when the text holds `"""`) hold C# snippets with quotes and backslashes as they are; the closing quotes' indentation is cut from every line. | Java's text blocks (`""" … """`) strip indentation the same way, but still treat `\` as an escape. |
| **A property pattern on syntax nodes:** `node is XmlEmptyElementSyntax { Name.LocalName.Text: "inheritdoc", Attributes.Count: 0 }` checks the type and walks nested properties in one test. | Java 21's record patterns deconstruct records only; for a class it takes `instanceof` and getters. |

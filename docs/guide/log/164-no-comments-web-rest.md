# Step 164 · No comments: the rest of the web app

Ticket #146 of spec #134 (no comments, ADR-0036). The web app outside the arrangement, the map and the area holds no comment any more: the app root, the catalog page, `shared/`, `sidebar/`, the factory page and its draft, the snapshot picker, the explanation panel, the 3D stage, `styles.scss` and the Playwright tests in `e2e/`. Some 710 lines out, 64 files off `comment-allowlist.txt` (and so off the ESLint `no-comments` rule's `ignores`, which reads that list). Branch `refactor/no-comments-146`.

## What changed

- **Comments out,** in two `refactor:` commits: the app (`web/src`) and the end-to-end tests (`web/e2e`). Whole-line comments, JSDoc blocks, `<!-- -->` in the templates and `//` in the SCSS went by script; the diff was then read for comments that explained a name. One trailing comment (`? // Before the icons are imported…` in `catalog-names.spec.ts`) and one comment that was a whole function body (`observe() { /* calls back when a test says so */ }` in `stage.spec.ts`, now `readonly observe = vi.fn()`) were done by hand.
- **Directives kept, their reasons gone:** `// eslint-disable-next-line @typescript-eslint/consistent-type-assertions -- never drawn here; …` is now the directive alone, as the lint rule allows (ADR-0036).
- **Names that took over from a comment:**

  | Where | Was | Now |
  |---|---|---|
  | `last-snapshot.ts` | `Key`, `read()`, `write()`, `// Blocked storage: …` in an empty `catch` | `StorageKey`, `stored()`, `storeUnlessBlocked()`, `catch { return; }` |
  | `sheet.ts` | `swipe`, `afterSwipe(height, down)` | `leastSwipePixels`, `afterSwipe(height, pixelsDown)` |
  | `sidebar.ts` | `from` | `fingerDownAt` |
  | `sidebar-tabs.ts` | `chosen` | `lastAsked` |
  | `scene-background.ts` | `fallback` | `siteSurfaceGrey` |
  | `limit-text.ts` | `share()`, `listed()` | `asGamePercentage()`, `worstFirst()` |
  | `trace-starts.ts` | `add()`, a cause's `rate` | `addUnseenMachines()`, `hasRate` |
  | `explainer.ts` | `asked` | `questionsAsked` |
  | `factory-draft.ts` | `settled` | `chosenOncePaused` |
  | `catalog-page.spec.ts` | `none` | `noEntriesChanged` |
  | `snapshot-picker.spec.ts` | `listFails` | `listFailuresFirst` |
  | `e2e/test.ts` | `covered` | `tabLiesOverPage` |
  | `e2e/api.ts` | `preview` | `anyPreview` |
  | `e2e/stack/journey.spec.ts` | `snapshot`, `factory` | `undeletedSnapshot`, `undeletedFactory` |

- **Nothing reached the API contract or the database:** every rename is inside the web app, so no migration and no client regeneration.
- **Rules carried by tests.** The batch's comments named BR-A11, BR-A17, BR-A18, BR-A19, BR-W2, BR-W5, BR-W10 and BR-W11. Each now sits in a `describe` title of the test of the code that named it:
  - `limit-text.spec.ts`: `limitText (BR-A11, BR-A17)`;
  - `factory-page.spec.ts`: `what comes in (BR-A19) and what leaves (BR-A18)`, round the test of the totals at the top of the Info tab;
  - `factory-draft.spec.ts`: `saving, in the world of its snapshot (BR-W11)` (BR-W5 was there already);
  - `snapshot-picker.spec.ts`: `deleting a snapshot, its world's factories kept (BR-W2)`, round the three deletion tests, with a **new test**: the confirmation tells the player the world's factories stay;
  - `factory-deletion.spec.ts`, **new**: `deleting a factory, its machines belonging to no factory again (BR-W5)`. Nothing tested `FactoryDeletion` before (the factory page's test stubs it): the confirmation says the machines stay and belong to no factory again, then the factory is deleted; cancelled, it isn't;
  - `e2e/stack/journey.spec.ts`: the journey is in a `test.describe` naming BR-W10 (the Catalog the import needs) and BR-W5 (no other factory owning its machines).

  Both new tests were seen failing against a changed confirmation message first. None of these rules was on `untested-rules.txt` (the C# tests carry them all), so the list is unchanged.

Files: `web/src/**` and `web/e2e/**` of the batch, `web/src/app/world/factory-deletion.spec.ts` (new), `comment-allowlist.txt`, `docs/guide/primer.md` (Frontend).

## Technical choices to overrule

- **Names used outside this batch kept theirs.** `GameIcon`'s `of` input (a class name), `StageOptions.far`, `PressReach`, `FindingsSummary`'s `shown` and `e2e/test.ts`'s `area` are used in `world/arrangement`, `world/map` or `world/area`, which another batch owns; a rename there would touch its files. They read well enough without their comment.
- **BR-W2 kept as the comment named it** on the snapshot deletion, though what the confirmation says (the world's factories stay) reads closer to BR-W11 (a factory belongs to a world, not to a snapshot).
- **`styles.scss` lost Angular's scaffold comments too** (the `mat.theme()` notes and their links).
- **The e2e tests' history notes went** ("Step 90: it hid with the tabs…"): the test names say what each checks; the history is in the step logs.

## Design

- **The module that owns the concept:** the web app's pages and shared code; no interface between them changes. The renames are of private members, local constants and test helpers, except `afterSwipe`'s parameter.
- **Deletion test:** nothing new in the app code. `factory-deletion.spec.ts` is a new test of `FactoryDeletion`'s one method, at the seam the factory page uses.

## Angular / TypeScript points

| Angular / TypeScript | Java / Spring |
|---|---|
| **An empty `catch` is a lint error** (`no-empty`); with its explaining comment gone, `catch { return; }` says on purpose that nothing is done. | Checkstyle's `EmptyCatchBlock` allows a block with a comment, or a variable named `ignored`; there's no comment to fall back on here. |
| **`vi.fn()` as a no-op member of a fake:** `readonly observe = vi.fn()` stands in for a method that does nothing, without an empty function body (`@typescript-eslint/no-empty-function`). | Mockito's `mock(ResizeObserver.class)`, whose methods do nothing by default. |
| **`describe` titles carry a rule** in TS (the architecture tests read them, step 155); `test.describe` in Playwright counts, as its call is `describe(`. | JUnit 5's `@DisplayName` or `@Tag("BR-W5")` on a nested class. |

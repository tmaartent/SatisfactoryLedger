# The 3D view on a phone: legend folded, lower sheet, no world picker

Review fix on PR #369 (spec #357). On a phone, with a tab open, the 3D view of an area was barely visible. Three layout changes, each the owner's decision.

## What was built, and how

- **The 3D legend folds behind a button** (`area-page.html`, `.scss`, `.ts`). `.status-legend` now holds a `legend-toggle` icon button and an `.entries` div; a `legendOpen` signal (closed at first) drives `[class.open]` and `aria-expanded`, as `legendOpen` does on the map. On a phone (`max-width: 599px`) the entries hide until the button is pressed; wider, the button is hidden and the legend stays open. The map folds its legend on phones only, so the 3D page does the same.
- **The sheet's half height is 30dvh** (was 45dvh) in `sidebar.scss`, for every page. Swiping up still opens it full.
- **No world picker on the 3D page** (`app.ts`, `picksSnapshot`): the route test now reads `(arrangement|area|factories)`. An area belongs to one snapshot, as an arrangement and a factory do. On every device.

## TypeScript / Angular points worth noticing

- No .NET in this step.
- `picksSnapshot` is a `computed` over the URL; leaving the picker out is one regex alternative, and the `@if` in `app.html` removes the component. Like a Spring view fragment included only for some routes.

## Tests

- `app.spec.ts`: *has no snapshot picker on an area's 3D view*. Red first, with the route added to the test's route table.
- **Page tests** (`e2e/layout.spec.ts`, *the 3D view*): *folds the legend behind a button on a phone, and opens it with that button* (on wider screens: the entries show and the button is hidden), and *has no snapshot picker*, on every project. `whole()` in `e2e/test.ts` no longer waits for a picker on an area page.
- `e2e/rails-3d.spec.ts`: the test that reads the rail lines in the legend opens the legend first (`openLegend`).
- **Screenshots:** the existing ones are retaken, none added. The phone shots of the 3D page now show the scene with a tab open, and the legend folded to its button.

## Design

- The legend's fold is a class and a media query; the entries and their text are unchanged, so nothing that reads the legend changed but the tests that needed it open.

## Shortcuts

- **The two legends repeat the fold** (button, signal, media query) in the map and the 3D page. A shared legend component would own it.

## Technical choices to overrule

- **Phones only for the fold**, because the map folds only on phones.
- **The folded legend is the same `legend_toggle` icon and `Legend` label as the map's.**
- **The "no picker" page test waits 2.5 s** (the picker loads on idle or after 2 s) so its absence means something.

# 2026-12-12 · Rails: a train's details fold open below it

The owner, 2026-12-12, on PR #302: on a phone the chosen train's details sat below the whole list of trains, cramped. Now clicking a train folds its details open right below its row, clicking it again folds them back, and clicking another train folds the first back and opens the second.

## What was built

- **`trains-tab.html`**: the list is a `<ul class="picker">` with one `<li>` per train: its row button and, when it's the chosen train, its details (`<section class="train">`). The details are the same as before; only where they sit changed.
- **Accessibility**: a row is a disclosure button (`aria-expanded`, and `aria-controls` naming its details' id) instead of a radio in a radiogroup, since it now opens a region rather than picking a value. A ▸/▾ shows which way it's folded.
- **The list no longer scrolls on its own** (it was 5 rows high): with details inside it, the tab scrolls as a whole.
- **Scrolled into view**: after a train opens, its row is scrolled into view (`afterNextRender` then `scrollIntoView({ block: 'nearest' })`), since folding back an open train above moves it up.
- **Tests**: `trains-tab.spec.ts` gains a test that the details open right after the chosen row and move when another is chosen, and its rows are found as `.picker > li > button`; `map-page.spec.ts` and the Trains journey in `e2e/rails.spec.ts` use the same selector and `aria-expanded`.

## .NET points worth noticing

None: a web-only change. On the Angular side, `afterNextRender(fn, { injector })` called from a click handler needs the injector passed in, because it isn't called while the component is being constructed. Angular's `inject`-style functions read an injection context that exists only while the component is being built; later, as in a click handler, the injector is handed over by hand, much as code outside Spring's beans is given the `ApplicationContext` explicitly.

## Technical choices to overrule

- **Disclosure buttons, not radios**: screen readers now say "expanded/collapsed" rather than "checked".
- **No animation** on folding open or back.

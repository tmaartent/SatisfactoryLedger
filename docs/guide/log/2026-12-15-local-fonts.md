# 2026-12-15 · The web app serves its own fonts

#295. Roboto and the Material Symbols icons now come with the app instead of from Google Fonts, and every Playwright test fails on any request to a server other than the app's own.

**Design:** no module or interface change; the web app's shell (`app.config.ts`, `styles.scss`, `angular.json`) and the e2e fixtures. Deletion test: without `ownOriginOnly`, a page could ask Google (or anything else) again unseen; without `iconFontNamedNotGuessedByMatIcon`, an icon drawn before the symbols font registers falls back to the unserved Material Icons font.

## What was built

- **Packages:** `@fontsource/roboto` (weights 300, 400, 500, as `index.html` asked Google for) and `@fontsource/material-symbols-outlined` (weight 400, the fixed style Google served for the link without settings). Their CSS is listed in `angular.json`'s `styles`; `index.html` has no Google links or preconnects left.
- **The icon class:** Fontsource only declares the font face, so `.material-symbols-outlined` (font family, size, no wrapping) is in `styles.scss`, as Google's stylesheet gave it.
- **The icon font is named, not guessed:** `iconFontNamedNotGuessedByMatIcon` in `app.config.ts` sets `MatIconRegistry`'s default font class at startup. `mat-icon` otherwise picks it from the fonts registered when its first icon renders, and falls back to the Material Icons font, which the app never loaded (primer: *`mat-icon` guesses its icon font*).
- **The guard:** `ownOriginOnly` in `e2e/test.ts` routes every request whose origin isn't the app's, aborts it and fails the test listing them. The recorded tests' `test` extends it; the stack journey uses it directly. Written first, it failed on the two Google Fonts stylesheets.
- **A test of the fonts:** *draws its text and icons in the fonts the app serves* (`layout.spec.ts`) loads each Roboto weight and the symbols font through `document.fonts.load`, and checks that the logo is drawn as an icon, not as its name in letters.

## Bundle size

| | Before | After |
|---|---|---|
| Initial bundle (raw / transferred) | 488.3 kB / 121.6 kB | 504.2 kB / 123.2 kB |
| `styles.css` | 23.2 kB | 38.9 kB |
| Font files in `media/` | – | 720 kB of woff2 (+736 kB woff fallbacks) |

The initial bundle grows by the `@font-face` rules only: 16 kB raw, 1.6 kB over the wire. The font files are fetched on use, one character set and weight at a time: an English page fetches Roboto's latin faces (about 22 kB each) and the icon font (326 kB).

## Technical choices to overrule

- **No preload:** the fonts keep Fontsource's `font-display: swap` and load on first use, so the moment a page shows a fallback font is shorter (no Google round trip), not gone. A `<link rel="preload">` for the hashed files would need the build to name them; not done.

- **The budget warning went from 500 kB to 520 kB** (`angular.json`), since the font rules took the initial bundle to 504 kB. The other way is to import Roboto's latin and latin-ext faces only (two character sets of eight), but then a name in Greek or Cyrillic falls back to another font, where Google served those too.
- **Every Roboto character set is kept** for that reason.
- **The guard aborts and fails, it doesn't only log:** a request outside the app fails the test that made it.
- **The fonts test only checks the logo** for being drawn as an icon; the guard and the font-set class cover the rest.

## .NET notes

None: a web-only step. The Spring analogue for bundling fonts is a WebJar (primer: *Fonts from npm, bundled by the build*).

## Checks

`check.sh web` ok; `check.sh all` ok (dotnet build and tests with the AppHost stopped for the build; e2e 348 passed); `npm run e2e:stack` passed with the guard in place.

On the way, the axe sweep's wait for the icon font timed out on the iPhone in three full runs (the 3D view once, then the catalog and the world map together), though the font file arrived within 48 ms each time. The sweep polled `document.fonts` for a loaded Material Symbols face, and WebKit under load sometimes never reported one. It now asks for the font with `document.fonts.load` and awaits it: 96/96 in a repeated run of the sweeps, and the full suite green after. One other full run failed once on the tablet's orange-at-the-focus check in the Pipe design tab, which passed 8/8 alone.

## What changed after review

- The fonts test is named without the ticket number, and fails on a missing logo with an expectation, not a TypeError.
- `.material-symbols-outlined` turns ligatures on explicitly, as Google's stylesheet did.
- The log names the deletion test and the swap window that's shorter, not gone.
- Kept: `ownOriginOnly as test` in the stack journey (its body reads as before), and the named initializer, which is how ADR-0036 marks a library workaround.

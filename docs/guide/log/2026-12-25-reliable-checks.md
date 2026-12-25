# Checks that can't pass by accident

The retro on the pipe risk fix (`2026-12-25-pipe-risks-before-the-map.md`) found checks that said `ok` without checking anything, and steps done by hand each time. This step makes them scripts and assertions.

## What was built

| Before | Now |
|---|---|
| `check.sh dotnet <filter>` said `ok` when the filter matched no test | It fails, and an `ok` shows how many tests passed |
| With the AppHost running, the build failed with 40 long lines, and the tests then ran on the build before it | One line names the programs that lock the files, and the tests don't run |
| `check.sh e2e` ran everything, about 10 minutes | `check.sh e2e pipe-design` runs some tests, on the same port and lock as a full run |
| A raw id on a page went unnoticed | Every page test fails on one, at its end and at each `evidence()`; not on the catalog, which has a column of class names |
| Holding an answer back was written out in each test | `holdBack(page, /\/map$/)` in `web/e2e/api.ts` |
| Reproducing a slow phone was a script thrown away afterwards | `scripts/agent/slow-phone.sh` |

`slow-phone.sh` opens a page of the running app as a phone at 10 Mbit/s and lists each API answer with its size and when it was in. It fails on a large answer that isn't compressed, and on a raw id.

The skills `check` and `page-evidence` say when to use these.

## .NET points worth noticing

- **A filter that matches nothing is exit code 8** in Microsoft.Testing.Platform. The solution has many test projects, and a filter leaves most of them empty, so `check.sh` passes `--ignore-exit-code 8`; that also hid the case where all of them are empty. Maven has the same trap: Surefire's `failIfNoSpecifiedTests=false`, needed in a multi-module build.
- **A running .NET program locks its DLLs on Windows**, so a build can't replace them. A JVM locks its jars in the same way, but a Spring app started from `target/classes` doesn't.

## Design

No production code changed. `holdBack` hides that a page can ask for an answer more than once, that a request after the release goes straight through, and that the page itself can have an address that ends like the answer's (`/snapshots/<id>/map`).

## Shortcuts

- **The pattern of a raw id is written twice**, in `web/e2e/test.ts` and in `web/e2e/slow-phone.mjs`: the second is plain JavaScript that Node runs without a build.
- **One test still holds the map back by itself** (`pipe-design.spec.ts`, the head lifts that come in later): it answers with an older map first, which `holdBack` doesn't do.

## Technical choices to overrule

- **100 kB** is the size from which `slow-phone.sh` wants an answer compressed.
- **`slow-phone.sh` isn't part of CI:** it needs the owner's world. The compression itself has a test in `WorldMapApiTests`.

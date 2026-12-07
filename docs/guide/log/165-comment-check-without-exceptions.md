# Step 165 · The comment check without exceptions

Ticket #147 of spec #134 (no comments, ADR-0036), the last step of the spec. Branch `refactor/no-comments-147`.

## What changed

- **The allowlist is gone.** Every batch (steps 156–164) emptied its lines from `comment-allowlist.txt`; this step deletes the file, its reader in `NoCommentTests` (with the two tests that kept it sorted and free of stale lines) and the ESLint `ignores` built from it in `web/eslint.config.js`. The comment check now holds every `.cs` file under `src`, `tests` and `tools`, and every hand-written `.ts`, `.html` and `.scss` file in `web`, with no exception. What it leaves out is generated code only: `bin`, `obj`, EF `Migrations` and the API client.
- **Each untested rule names its issue.** The 38 rules still on `untested-rules.txt` (no test carries them; step 155) each got a `needs-triage` issue, #158 to #195, whose done-when is taking the line off the list. A line is now `BR-B1 #158`: the rule, then its issue, as data the check reads. `RuleCoverageOverTheTreeTests` takes the first word as the rule, and a third test, `Every_untested_rule_names_the_issue_that_will_test_it`, fails on a line without an issue.
- **Primer:** the entries *Ratchet allowlist* and *The list of untested rules* say what this step changed.

## Renames that reached the contract or the database (the whole spec)

User story 39 of #134 asks for this list. Over the ten batches, **one** rename reached outside the process:

| Step | Rename | Where it reached | How the data came along |
|---|---|---|---|
| 156 (#138, Catalog) | `Pump.HeadLiftMetres` → `DesignHeadLiftMetres`, so `CatalogPump.DesignHeadLiftMetres` | Catalog.Contracts, and the column `catalog.pumps.head_lift_metres` → `design_head_lift_metres` | The migration `RenamePumpDesignHeadLift` (a `RenameColumn`), tested by `CatalogMigrationTests` |

Every other step (157–164) records that no rename reached the contract or the database: the renames were private, internal or inside the web app, `api/openapi.json` didn't change, so no client was regenerated and no stored analysis was written anew. Names on the contract that a comment explained (`Capacity`, `MapArt.X0`, …) kept them on purpose (steps 156 and 158).

## Design

- **The module that owns the concept:** the architecture tests own both checks; no module's interface changes.
- **Deletion test:** the allowlist failed it once it was empty (it only let files through), so it went. The issue link on each untested rule earns its place: without it, a rule on the list is a gap nobody is tracking.

# The web tests build on main again

**Kind:** other

A test-only step. CI on `main` failed in *Frontend (Angular)* after #499 and #513 were merged a minute apart, though both were green on their own.

- **The cause:** #513 gave a vehicle risk the field `routeStops`, and #499 brought a test that writes a whole vehicle risk without it. Neither branch had the other's change, so git merged them without a conflict and only the compiler saw it.
- **The fix:** `riskOf` in `web/src/app/world/vehicles/vehicle-choice.spec.ts` has `routeStops: []`. The app itself wasn't affected: its build doesn't include the tests.

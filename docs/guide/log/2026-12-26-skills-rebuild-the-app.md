# The skills say when the running app needs a build

A docs-only step after #494. The AppHost serves a production build, so a change in the code no longer shows by itself. The skills that use the running app didn't say so, and an old build looks like a change that doesn't work.

- **`apphost`** says per kind of change what makes it show: `build` for `web/`, `stop` and `start` for .NET code, a changed contract or another branch.
- **`page-evidence`** builds before `slow-phone.sh` and `record-e2e.sh`, which open the running app.
- **`check`** says what `npm start` is for, and that the journeys build the web app themselves.

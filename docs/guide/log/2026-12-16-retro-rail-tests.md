# 2026-12-16 · What the rail tests' run taught the next one (retro of #324)

A tooling step from the retro of #324 (PR #330): the owner asked for every candidate. No app code changes.

## What changed

- **Recording the e2e answers is one command:** `scripts/agent/record-e2e.sh` imports the catalog, the node table and the three test worlds into the running AppHost, waits until each world's stored results answer, runs `web/e2e/record.mjs`, and names the answers that changed, ids and dates aside (`web/e2e/recording-diff.mjs`). In #324 that took a fifth of the session's commands, read from the AppHost, the import endpoints and a checksum of three copies of `en-US.json`. Test worlds an earlier recording left are deleted through the API once the catalog has imported; any other world stops it, and a result that failed (500) stops the wait at once with its message. Run on this worktree: 54 s, and the same answers as PR #330's recording.
- **A test world's trains beside their signs:** `scripts/agent/save-trains.sh [save | --game "<session>"]` runs a new tool, `tools/SatisfactoryLedger.SaveTrains`: each train with its vehicles, place and nearest sign (first line), a train named other than its sign (alone or followed by a number) marked, and vehicles in no train. It replaces two throwaway probes, and says what #324 found late: SatisfactorySaveNet only reads, so the owner names a train in the game. On the Rail Test World: 33 trains, none named apart from its sign.
- **The architecture review shows when it's due:** the session-start note says "Architecture review due: N step logs" from ten logs on, counted from the commit that added the newest review (75 today).
- **Near-duplicate shots show in `check.sh e2e`:** after a passing run, and a fetch of `origin`, it names each pair, comparing this branch's screenshots as `pr-evidence.sh` does (`evidence-alike`); both take the branch's shot names from `scripts/agent/evidence-names.sh`. In #324 the pair showed only at publishing, one full e2e run later.
- **The map helpers are shared:** `web/e2e/map.ts` holds `mapStoppedMoving` (from `test.ts`), `stoppedMoving`, `zoomIn`, `zoomAllTheWayOut`, `panUntilOutOfView` (was `panAway`, rail-only) and `clearOfTheLegendAndTheFocus`, with what #324 learned in them: Leaflet's clipped paths measure 0 px, and a drag from the map's right edge doesn't pan on the iPhone. `LeafletZoomAnimation` is defined once.
- **The `worktrees` skill** says what a session isolated in `.claude/worktrees/<name>` does first: `worktree-setup.sh` there before reading or copying, the isolation's own branch deleted with `-d`, main's latest by `git switch --detach origin/main`, and one git command per shell call.
- **The `page-evidence` skill** points to both scripts and to `map.ts`.

## Technical choices to overrule

- **A tool reads the save directly** rather than through the app's adapter: the adapter reads no signs, and a tool isn't the app. ADR-0013 gains a line saying so; its architecture test covers the app's assemblies only.
- **The catalog is imported as game version 1.1**, as every recording so far.
- **The review count starts at the commit that added the review**, not its last change, since a card's Status line changes with later steps.
- **Retro candidate 7** (edits made with inline Python, the isolation refusing compound commands) needed no change beyond the `worktrees` line.

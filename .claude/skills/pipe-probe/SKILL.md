---
name: pipe-probe
description: Run the pipe design probe on a Satisfactory save and read its output, cheaply. Use when the owner asks to "check the save", to check a build in the pipe test world ("did I build X right?"), to look at one pipe network, or to rerun the Pipeline Manual rule counts. Never write a throwaway diagnostic for this; the probe's network views answer it.
---

# Pipe probe

`tools/SatisfactoryLedger.PipeProbe` reads a save as an import does and prints Markdown. Run it from the repo root with the Bash tool. The first run builds (about a minute); later runs add `--no-build` when no code changed.

## Where the saves are

```bash
SAVES="$USERPROFILE/AppData/Local/FactoryGame/Saved/SaveGames/76561198023340426"
ls -l --time-style=+%F_%T "$SAVES"/*.sav   # say which save and its time: the owner's "I adjusted it" means a newer save
```

The pipe test world is `"$SAVES/Pipe Test World.sav"` (issue #131). The owner's main world is the newest other `.sav`.

## Pick the smallest view that answers the question

| The question | Command | Output |
|---|---|---|
| "Did I build *X* right?", "check *X* again" | `-- "<save>" --network "<sign text>"` | only the networks whose sign contains that text (any case) |
| Which networks are there, which has no sign, what's unconnected | `-- "<save>" --networks` | one line per network |
| "Check the save again" on the test world, the rule counts | `-- "<save>" 100` | every rule with its hits; pipe through `grep -A30 '## Rule 33'` for one rule |

Run as `dotnet run --project tools/SatisfactoryLedger.PipeProbe -- …`. For the full report on the main world keep the default 5 samples; it is long, so read it with `head`/`grep`, not whole.

## Reading `--network`

- **Network name:** the text of the nearest sign within 25 m. Two networks can share one (a machine between them, or a sign placed between two builds): the position tells them apart.
- **Heights** are relative to the lowest fluid output's pipe end in that network (`+4.0 m`), as the rules read them; "in the world" when nothing feeds it.
- **"puts in it" / "takes from it":** machines and extractors on the network, with their clock and rates **on paper** (recipe × clock). What actually flows can be less: a backed-up output or a generator that follows the power grid.
- **"holds in … out …":** the machine's input and output buffers in the save (max 50 m³ for a fluid). An output buffer near 50 means it can't get rid of its fluid: it is **backed up**. Near 0 means it flows away freely. This is how to tell in the save who backs off.
- **Junction, pump, valve, buffer lines:** each pipe on it, how far its end sits from the piece's centre (a vertical junction's bottom port is −1.00 m, side ports 0.00 m), and what lies beyond it. "nothing (an open end)" is a stub pipe. A pump or valve says which way it points, a pump whether a power line is wired, a valve its limit in m³/min (the save stores it per second; the probe converts).
- A buffer's fill is a share of its capacity (8 m tall, 12 m for an Industrial one). It adds no head lift (#129): once its pipe is full it feeds over a rise, which the save can't show.
- A piece whose pipe end never snapped isn't in the network at all: missing and unconnected look the same.

## Reporting back

Answer the owner's question first, in a small table of what matters (not the whole output). Say whether the build matches the item in #131's build list, and what to change if not. Domain decisions stay the owner's.

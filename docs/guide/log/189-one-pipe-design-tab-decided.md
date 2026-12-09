# Step 189 · One Pipe design tab, and what "shown apart" means

Docs only, branch `docs/one-pipe-design-tab`.

## What changed

- **`docs/architecture/reviews/2026-12-09.md`**: card 2 is grilled and decided; its decisions replace the question for the owner. Card 1's status points to spec #242.
- **`GLOSSARY.md`**: an **unconnected** network's design risks are listed, drawn and counted only when asked for, and then marked. "Shown apart" had let the map and the 3D view disagree.
- **`docs/domain/business-rules.md`**: BR-A24 says the same, with the toggle and the factory's count following it.
- **Spec #242 and its web ticket #244** take card 2 in: the map uses `PipeDesignTab`, with the map's rows as its look.

## Why

The map hid unconnected networks' risks by default and the 3D view always listed them, while the factory tile counted through the 3D view's copy. The owner chose one rule (a toggle, off by default) and one tab. Doing it in #244 means the two tabs are rewritten into one list once, not twice.

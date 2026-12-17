# Rails in the 3D view of an area, decided

Docs only. Grilled on #356 with the owner. The look was picked from a prototype, and the spec is #357.

## What changed and why

- **ADR-0024** has an amendment of 2026-12-17: rails in an area's 3D view, the rail shapes in `/map` and the blocks in `/rails`, rail tabs in an area's view, and *See in 3D*. **ADR-0037** points to it from its line on the map.
- **BR-A26 and BR-A27** say their risks show in an area's 3D view too.
- **GLOSSARY.md:** *Stands / Tail* now says what BR-A27 already did. The train where it stops is drawn car by car; the white-and-red outline was dropped on 2026-12-12.
- **#260's** *Decisions so far* has a line for #356. *Rails in 3D* is off its *Not yet specified* list.

## The prototype

Three variants on the real 3D page: **A** (two tabs, flat ribbons), **B** (one Rails tab, rails and sleepers, focus by fading), and **C** (pins in the scene). They live on the throwaway branch `prototype/356-rails-in-3d`, switched with `?variant=` and a floating bar.

- **A** was chosen.
- B was too faded from a distance.
- C strayed from the design language.

The owner added a card on hover or tap over the chosen risk.

## Technical choices to overrule

- **Curves only in `/map`.** `/rails` answers each track's block by id without its curve. The stored rails result keeps its curves, so its version isn't raised.
- **One shared function for the shapes.** `/map` works out the rail shapes through the same function as the analysis service's rail results, rather than copying the positions and spare-piece rules.
- ***See in 3D* opens with a 30 m margin.**

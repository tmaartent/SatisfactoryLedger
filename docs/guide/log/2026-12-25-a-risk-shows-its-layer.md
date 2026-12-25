# A picked risk switches its layer on

With the rails switched off on the map, a picked train risk or rail design risk drew its highlight and the train's cars over nothing: the tracks stayed hidden. The owner decided that picking a risk switches its layer on, for the rails, the flight lines and the vehicle paths.

## What was built

- **`layerToggle`** (`web/src/app/world/risks/layer-toggle.ts`): whether a map layer is shown. It is on at first, goes on when a risk is lit, and is otherwise what the player set.
- **The three layers** use it in place of a plain `signal(true)`: `rails-on-the-map.ts` (train risks and rail design risks), `drones-on-the-map.ts` (drone risks) and `vehicles-on-the-map.ts` (vehicle risks and path design risks).
- **The toggle still works while a risk is picked:** switched off, the layer stays off until another risk is picked, or the same one after it was let go.

## .NET points worth noticing

No .NET in this step. In Angular, a `linkedSignal` is a writable value that is worked out again when its source changes. It also runs again when something its source reads changes while the source's own value stays the same; the source is therefore a `computed`, which only passes on a different risk. Without it, any new answer from the API could switch the layer on again under the player's hands.

## Design

- **`risks/` owns the rule,** beside `risk-choice.ts`, which says which risk is lit. The rule isn't inside `riskChoice`, because the 3D view uses that too and has no layer toggles.
- **The interface of the three layers doesn't change:** `shown` is still a writable signal.
- **Deletion test:** without `layerToggle` the rule, and the trap with the source, would be in three modules.

## Shortcuts

None.

## Technical choices to overrule

- **The layer stays on after the risk is let go,** also when it was off before.
- **Coming back to a tab where a risk is still picked** switches the layer on again, since the risk is lit again.
- **Only risks do this.** Choosing a train, vehicle or drone itself leaves the toggle as it is.

## Tests

- `layer-toggle.spec.ts`: the rule, with a layer switched off while its risk stays lit.
- `rails-on-the-map.spec.ts`, `drones-on-the-map.spec.ts`, `vehicles-on-the-map.spec.ts`: each kind of risk switches its layer on.
- `web/e2e/rails.spec.ts`, `drones.spec.ts`, `vehicle-paths.spec.ts`: the journeys that switch the layer off now pick a risk after it.

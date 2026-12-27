# The choice says which routes are lit (#524)

**Kind:** feature

Card 5 of the architecture review of 2026-12-27, in spec #516.

## What was built

- **A chosen train's route is drawn in an area's view**, in the train's colour and cut at the area's edge, as a chosen vehicle's is. Until now only a picked train risk drew routes. A picked risk's trains, those held up included, still go before the chosen one. A factory's view draws none.
- **The Trains tab there says so:** "Choose a train to see its route, then a risk's place…".

Before it, a refactor that changes nothing visible:

- **`litRoutes` on both choices** (`rails/rail-risk-choice.ts`, `vehicles/vehicle-risk-choice.ts`) is the one place that says which routes are lit: those of the picked risk while its tab is open, else the chosen one's. The map's vehicle layer and both layers of the 3D view draw what it gives.
- **`rails/train-route.ts`** is new, the twin of `vehicles/vehicle-route.ts`: a train's colour, name, tracks and numbered stops. The map, the 3D view, a risk's card and the order of the risks in the Trains tab use it; each used to collect the tracks or the colour itself. `trainsOf` is gone.

Tests: the rule once per choice, in `rail-risk-choice.spec.ts` and `vehicle-risk-choice.spec.ts`; the drawing in `rails-in-the-scene.spec.ts`; the page in `e2e/rails-3d.spec.ts`, with the screenshot `train-route-in-3d`. No existing test had to change for the refactor.

## Points worth noticing

No .NET and nothing new for the primer. One TypeScript point:

- **The tab tells which risk is lit.** `lit()` is a union of two shapes, told apart by `tab`. After `if (lit?.tab === TrainsTabKey)`, the compiler knows `lit.risk` is a train risk, with its `trains` and `heldUp`. In Java that is a `sealed interface` with a pattern-matching `switch`.

## Design

- **The risk choices own which routes are lit.** Their interfaces gain `litRoutes`; the vehicles' also `litRisk`, the picked risk's facts, which the 3D view's card needs; the trains' also `chosenRoute`, for the map.
- **Deletion test for `train-route.ts`:** without it, the rail layer, the Trains tab, the risk's card and the choice would each go through a train's legs, stops or colours again.

## Shortcuts

- **A train's route on the map follows `chosenRoute`, not `litRoutes`:** a picked train risk lights its tracks there, and the chosen train's outline stays. The deep version is one rule for both views, but it changes how the map looks, so it needs the owner.
- **Each layer of the 3D view still asks `factoryView()` before it draws the lit routes.** The deep version: the choice knows it is in a factory's view. Not now: two one-line checks.

## Technical choices to overrule

- **The map looks the same for trains** when a risk is picked (see *Shortcuts*).
- **Choosing a train in 3D doesn't move the camera.** Choosing a vehicle does. ADR-0024's amendment speaks only of drawing the route.
- **The route stays while another tab is open,** as a chosen vehicle's does in 3D and a chosen train's does on the map.
- **Only a train with a risk in the area can be chosen there,** as before (the owner, 2026-12-17), so only such a train's route can be drawn.

# 2026-12-23 · One layer module in the 3D view

Ticket #426 of spec #403, card 1 of the 2026-12-22 architecture review. What every layer in an area's 3D view does (framing once, being pressed, showing a card) is written once, so the vehicle risks (#423) and the pipe cards (#424) only bring their own drawing. Apart from one fix, nothing visible changes.

## What was built

All in `web/src/app/world/area/`:

- **`layers-in-the-scene.ts`**, `layersInTheScene(view)`: takes the layers, the area drawing and the page's `frame`, and gives back `attach`, `dispose` and the one `card`.
- **`rails-in-the-scene.ts`, `vehicles-in-the-scene.ts`, `pipe-risks-in-the-scene.ts`**: each has a `layer` with its drawing, its pieces, what is lit and, for the rails, the card's details. They no longer frame, filter clipped pieces or listen to a press.
- **`area-in-the-scene.ts`**: `hitBy` reports the nearest building or belt under a press and `letGo` drops the selection. It names no layer.
- **`area-page.ts`**: hands the layers over and places the card. Its pointer listeners are gone.

**A fix, in its own commit** (`fix(web): an area with only vehicle paths is framed`): such an area was never framed, because the area drawing only fell back on the rails.

**Tests.** `layers-in-the-scene.spec.ts` holds the shared rules, on made-up layers in a real three.js scene without a renderer. The layer specs that repeated them are gone, and each layer has one test through the module. `stage/stage-from-above.testing.ts` is the pointer straight above the scene, and `one-layer-in-the-scene.testing.ts` puts a single layer in it.

## Points worth noticing

This step has no .NET. In TypeScript and Angular, seen from Java:

- **A layer is a plain object with optional members.** `pieces?` and `card?` are left out by a layer that has none. In Java this would be an interface with default methods, or three small interfaces and `instanceof`.
- **`SceneLayer<Card = never>`**: a layer without a card is a `SceneLayer<never>`, and it fits in a list of `SceneLayer<TrainRiskDetails>`, because `never` is a subtype of everything. Java has no such type to write down; `Collections.emptyList()` leans on inference for the same effect.
- **The card is a `linkedSignal` over what is lit.** It keeps the pointed-at thing while that stays lit and drops it otherwise, with no effect to clear it.
- **An effect that sets a signal**: the vehicles' `lit` is known only once three.js has drawn the route. See the primer.

## Design

- `layersInTheScene` owns the concept. It hides framing once and only after the area, the clip filter, the nearest hit and letting go of the others, the pointer's listeners, the card's place, and standing aside while a factory is being defined.
- A layer's interface is what differs per layer: `drawing`, `pieces`, `lit`, `card`.
- Deletion test: without it, framing and the clip filter come back in three modules, and the card rules a second and third time with #423 and #424.

## Shortcuts

- **The buildings and belts keep their own framing and clipping**, decided in the ticket: they set the clips and carry the factory selection.
- **The pipe risks still take `defining`**, because they also stop lighting then. The deep version has the module say when a layer may light; one layer needing it is too few to know its shape.
- **The generic card has one kind of details so far**, the rails'. #423 shows whether vehicles fit them or the page needs to tell two kinds apart.

## Technical choices to overrule

- **Each module has a nested `layer`** instead of being one, so the page's own needs (`key`, `picked`, `listing`) stay out of the shared interface.
- **An area without buildings and belts is framed around the first layer box that isn't empty**, rails before vehicle paths, not around both together.
- **Defining a factory also closes an open card.** On a touch screen it could stay open before.
- **A lit thing without a card doesn't block the card of one behind it.**
- **What is lit is not filtered by the clips**, as before: a card can show for a risk the roof cuts away.
- **At equal distance the area's building or belt wins** over a layer's piece.
- **The card's width and place moved into the module**, from the page.
- **The rails and pipe risks no longer redraw when they are attached**; their effects already draw them.
- **Shared test code is named `*.testing.ts`**, excluded from the app's build in `tsconfig.app.json`.

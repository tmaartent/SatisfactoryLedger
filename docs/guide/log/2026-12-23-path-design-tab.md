# 2026-12-23 · The Path design tab on the map

Ticket #418 of spec #403, rule BR-A29. The app now finds what is wrong with the vehicle paths themselves, whatever drives there, and shows it on the map.

## What was built

- **The rule**, `World.Domain/VehiclePaths/VehiclePathDesignRisks.cs`: `Find(layout)` answers the shared risk report with two kinds:
  - *station off the paths*: a truck station in a network without a path, with the distance to the nearest path node.
  - *dead end*: a path node where paths only arrive or only leave, with which of the two.
- **Stored and answered:** the stored `vehicles` result carries the report, at a new version. `GET …/snapshots/{id}/vehicle-path-design-risks` reads only that row.
- **The tab**, `web/src/app/world/vehicles/`:
  - `path-design.ts`: the vehicle paths' family for the shared tab (titles, colours, sentences).
  - `path-design-choice.ts`: the answer, what is shown and chosen, and the texts of the chosen risk.
  - `vehicle-path-layer.ts`: a mark per shown risk, and the lit paths with a ring at the risk's place.
- **The shared risk modules**, `web/src/app/world/risks/`: `designRiskChoice` on its own beside `riskChoice`, optional tick boxes per kind in the tab, a family's own wording for the unused toggle, and `place.ts`, which came from `rails/`.

In the Truck Test World it finds E1's and V4's stations, and three dead ends: B5's, and both ends of E2 Wrong's one-way path.

## Points worth noticing

- **`ToLookup`** makes an `ILookup<K, V>`: a map from a key to many values, like `Collectors.groupingBy`. A missing key gives an empty sequence instead of `null`, so `arriving[node].Concat(leaving[node])` needs no check.
- **`arriving.Contains(node) != leaving.Contains(node)`** is the whole dead end rule: `!=` on two booleans is "exactly one of them", in Java too.
- **A method as a value:** `OfTheVehicles("vehicles", VehiclesResponse.From)` passes the method itself, as `VehiclesResponse::from` does in Java. The two endpoints share one description of the stored row and differ in that argument.
- **A generic response has one name per use:** `RiskKindResponse<TKind, TOrder>` moved and lost its *Rail* prefix, which renamed the generated TypeScript types too, since ASP.NET Core builds the schema's name from the .NET type's (the primer has it).
- **`linkedSignal`** in Angular is a value that can be set and that is worked out anew when its source changes. The chosen risk is one: its source is what is listed, so hiding a risk lets go of it.

## Design

- `VehiclePathDesignRisks` owns the rule, behind one method. Without it, the endpoint and the 3D view would each work out arriving and leaving paths.
- `pathDesignChoice` keeps `vehiclesOnTheMap` from knowing how a report loads or when a choice is let go of. It is thin, since `designRiskChoice` holds the logic, and #419 decides whether it stays a file of its own.
- `designRiskChoice` was private to `riskChoice`. It is now an interface of its own, with two callers: the rails through `riskChoice`, and the vehicle paths.

## Shortcuts

- **The chosen risk's card is written in `map-page.html`.** The pipes and the rails have their own. The deep version is one card in `risks/` for any family.
- **`vehicle-path-layer.ts` draws the paths, the stations, the chosen route and the risks.** The marks and the ring resemble those of `design-risks/pipe-risks-on-the-map.ts` and `rails/rail-layer.ts`. The deep version is one risk layer for the map; #428 brings the pipes to the shared modules and is the moment for it.
- **No *See in 3D* on a path design risk** until #423.

## Technical choices to overrule

- **Unticking a kind also lets go of its chosen risk**, as hiding the unused ones does. Otherwise the map would light a risk of a kind you just hid. Choosing a risk of an unticked kind in the list ticks the kind again.
- **The marks, the lit paths and the ring show only while the Path design tab is open**, as the pipe design risks' do.
- **The rails have no tick boxes.** They're an option of the shared tab, and the Rail design tab doesn't ask for them.
- **A design tab says "none stand here" only when the kinds were checked.** This changes the Rail design tab too: for a snapshot that wasn't checked it now gives only the reason.
- **A dead end counts where a truck station docks too**, if paths only arrive there or only leave.
- **A station's distance to the nearest path node is measured from the station's own place.** The layout knows the docking node's id but not where it is, so the gap to bridge in the game can be a few metres shorter or longer.
- **The tab is offered when the Vehicles tab is**, so also when the vehicles couldn't be read, to say why.
- **Raising the stored version** makes the app work out every snapshot's vehicles again at the next start.
- **The recorded e2e answers are new for all four test worlds.** Playwright marks one of the three dead ends as unused in the answer, since the Truck Test World has none on an unused network.

# Prototype: how rails, signals and trains look on the map (#265)

**Question:** how should the rail network and its trains look on the world map: the rail layer and its toggle, tracks, switches, train stations, platforms and buffer stops, signals as triangles (block apart from path), the trains tab, and how a rail design risk is highlighted?

Throwaway, on the branch `prototype/rail-map` only (never merged). All rail data is **made up** (`web/src/app/world/map/rail-prototype-data.ts`): our save reader doesn't read rails yet, and the game's signal verdict isn't in the save. The design risks are examples to judge how risks look.

## The variants

- **A, Layer view**: tracks as plain lines on a toggleable layer, signals as triangles beside the track, stations, platforms and buffer stops marked. A **Trains** tab (each train's locomotives and wagons in order, its timetable) and a **Rail design** tab like the pipe design tab (kinds ticked on and off; risks as dots on the map, shown while the tab is open).
- **B, Block view**: each block in its own colour with its name and length, path blocks hatched, signals at the block boundaries. Risks drawn on the map at all times as numbered markers with the affected track haloed. One **Rail network** tab: the numbered risks, a table of blocks, a table of trains.
- **C, Train view**: pick a train in the **Trains** tab; its route over one round of its timetable is highlighted, its stops numbered, the rest greyed. At the block after each path block, the train's length is laid back from the far signal (white), red where its tail is still in the path block. The tab shows the train to scale and its route as a strip of blocks.

Signals: a white triangle is a **block signal**, an amber one with a dot a **path signal**; each points the way it faces.

## Run it

With the stack (the map picture shows):

```bash
dotnet run --project src/SatisfactoryLedger.AppHost
```

then open any snapshot's map, adding the variant: `http://localhost:4200/snapshots/<id>/map?variant=A` (or `B`, `C`). The rails sit at about (1150, −1700) m whatever the world; the map fits to them. Switch variants with the pink bar at the bottom, or ← / →.

Without the back end (recorded answers, no map picture), this takes the screenshots below:

```bash
cd web && npx playwright test e2e/rail-map-prototype.spec.ts --project desktop
```

## Screenshots

- A: [trains tab](a-layer-view-trains.png), [rail design tab](a-layer-view-rail-design.png), [a risk's popup](a-layer-view-risk-popup.png)
- B: [block view](b-block-view.png)
- C: [Coal Express](c-train-view-coal-express.png), [Copper Run](c-train-view-copper-run.png)

Taken on the recorded answers, so without the game's map picture behind the rails.

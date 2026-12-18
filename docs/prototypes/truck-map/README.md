# Prototype: how vehicles, their paths and truck stations look on the map (#385)

**Question:** how should vehicle paths, truck stations and the vehicles on them look on the world map, beside the rails? Which tab or tabs list them, what choosing a vehicle shows, how a risk is highlighted, and how this reuses what the rails left.

This prototype is throwaway. It lives only on the branch `prototype/truck-map` and is never merged. All truck data is **made up** (`web/src/app/world/map/truck-prototype-data.ts`), because our save reader doesn't read trucks yet. The data follows the research (#380, #381, #382) and the terms (#384): one-way vehicle paths of five types, intersections that are reserved as a whole, solid and fluid truck stations that load or unload and may hand out fuel, and six vehicles. Three of the vehicles have one of the game's own errors. Every risk kind from the research occurs once, in two families as for the rails: a path's own risks and a vehicle's risks on its route.

The network sits in an empty square east of Desert Start's main factory, at about (3000, −1000) m. Every variant fits the map to it.

## The variants

- **A, Sibling of the rails.** A layer of its own with its own toggle (the truck button under the rail button). Paths are drawn in one neutral colour, with › marks showing which way each path runs. Intersections are hatched. Two tabs mirror the rails' tabs:
  - **Vehicles** works like *Trains*: a swatch, the kind, the game's error as a red icon, and a risk count. Choosing a vehicle outlines its route in its colour, as the train view does, and numbers its stops on the map.
  - **Path design** works like *Rail design*: risks grouped by kind with tick boxes, ticked kinds shown on the map as diamonds, and the risks of unused paths only when asked for.
- **B, One transport set.** Rails and vehicle paths are one *transport* layer. Paths are coloured by **path type** (universal, truck, tractor, explorer, factory cart), and a red dotted edge marks a path that some vehicles can't drive, which is the game's saved verdict. Every risk is a diamond on the map at all times. The Trains and Rail design tabs go away and are folded into two tabs:
  - **Vehicles**, with *Trains* (today's tab, collapsed) and *Road vehicles*. Choosing a vehicle covers its route in its colour.
  - **Transport design**, with *Rails*, *Vehicle paths* and *Road vehicles' routes*.
- **C, Station view.** No list of vehicles. Every routed vehicle is a coloured **strand** beside the path, like lines on a metro map. Every risk is a **numbered pin**. One **Truck stations** tab has a card per station:
  - what the station loads or unloads
  - the **fuel it hands out per minute**, and to which vehicles
  - the vehicles that stop there, and those that drive through without stopping
  - the risks at the station

  The risks with no station follow the cards. Clicking a station lights only the strands that stop there.

The same bits appear in all three: a station is a square marked L (loads) or U (unloads), brown when solid and blue when fluid, with ⛽ when it hands out fuel. A chosen risk pulses on the map and lights its path stretch, and the vehicles it holds up are dashed. The **See in 3D** button is greyed out.

## Not in this prototype: the 3D view

The rails' 3D view was decided separately (#356): flat ribbons, and in an area's view only, a design tab and a Trains tab. This prototype assumes trucks follow that decision, adapted to whichever map variant wins. If the 3D view needs its own variants, that's a second prototype.

## Run it

With the AppHost running, open any snapshot's map and add the variant: `http://localhost:4200/snapshots/<id>/map?variant=A` (or `B`, `C`). Switch variants with the pink bar at the bottom, or with ← and →.

## Screenshots

Taken on Desert Start Cleaned:

- A: [Vehicles, Copper Hauler chosen](a-vehicles-copper-hauler.png), [Path design](a-path-design.png)
- B: [Transport design](b-transport-design.png), [Vehicles, Ore Tractor chosen](b-vehicles-ore-tractor.png)
- C: [Truck stations](c-truck-stations.png), [Smelter Unload chosen](c-smelter-unload.png)

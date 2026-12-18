# The vehicle paths' terms

From the wayfinder map #379, ticket #384 "Trucks in the world graph, and their terms". Docs only, branch `docs/384-truck-terms`.

## What changed

- **GLOSSARY.md has a Vehicle paths section**: vehicle path layout, vehicle, vehicle path, vehicle path network, unused vehicle path network, legacy path, intersection, stops and route of a vehicle, virtual length, vehicle error.
- **A train is made of cars**: the new term **car** (a locomotive or freight wagon) takes the place of "vehicle" for the rails, because the game's own word for trucks, tractors and the rest is *vehicle*. Train and train length now say car; junction avoids *intersection*.

## Why

- **The vehicle path layout sits next to the world graph, as the rail layout does.** A vehicle path moves no items by itself. A truck station stays a Station in the flow.
- **Siblings use words the same way.** A vehicle's **route** is the way it drives, as a train's is; its list of stations is its **stops**, which the game calls its route, as a train's list is its timetable. *Junction* and *path block* stay with the rails; where vehicle paths meet is an **intersection**, the word the wiki uses and the one used for roads.
- **The research on #380 and #381 shaped the terms**: since 1.2 vehicle paths are built and one-way, a vehicle drives the shortest way between its stops, and the save keeps the game's own vehicle errors and its verdict per path and vehicle type. Hence vehicle error is read, not worked out.
- **Which vehicles** (the owner): those that carry cargo and drive by themselves, the factory cart included, since it has a slot and can be autopiloted. The Cyber Wagon carries cargo, but no vehicle path takes it.

## Shortcuts

- **The code still calls a train's car `Vehicle`** (`World.Domain/Rails/Vehicle.cs`, `VehicleKind`, `VehicleDocument`, `VehicleResponse`). Renamed to car when the trucks' spec builds the vehicles, so the word is free; carded for that spec, not done here.

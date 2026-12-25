# Prototype: how flight lines look on the map

**Throwaway.** It answers [How flight lines look on the map (#466)](https://github.com/tmaartent/SatisfactoryLedger/issues/466) and is never merged.

## The verdict

The owner chose **A with C's risk colours** (2026-12-25), and wanted the unselected lines easier to see. Variant A now shows that; the screenshots under *The variants* are from before it.

![](learning-verdict.png)
![](learning-verdict-chosen.png)
![](desert-verdict.png)
![](desert-verdict-chosen.png)

## The question

What does a flight line look like, how does a drone risk light it up from the sidebar, and does the map stay readable with many lines over the rails and vehicle paths?

## What is real and what is made up

- **Real:** the drone ports and where they stand.
- **Made up:** every pairing, so also the cargo, distances, dock loads and risks. The API doesn't send pairings yet.
- The dock load uses the timing from [#465](https://github.com/tmaartent/SatisfactoryLedger/issues/465): 51 s a visit and a round trip of 102 s + 2 × distance ÷ 75 m/s.
- The kinds of risk are examples. Which ones there are is decided in [#467](https://github.com/tmaartent/SatisfactoryLedger/issues/467).

## The variants

`?variant=A|B|C` on the map page, or the pink bar and the arrow keys.

| | On the map | In the sidebar |
| --- | --- | --- |
| **A: Sibling of the vehicles** | every flight line, thin and white; the chosen one yellow, the others faded | a Drones tab, one row per drone |
| **B: Ports first** | a dial per port: its number of drones, and how busy its dock is; lines only for the chosen port | a Drone ports tab, the busiest first |
| **C: Risks first** | every line dashed and moving, in the colour of its drone's risk; the others faint | a Drones tab grouped by kind of risk, each with a tick box |

In all three the arc bows 15% of its length to the right of travel, with an arrow at the paired port, and the layer has its own toggle.

| | Learning (77 ports) | Desert Start Cleaned (28 ports, with rails) |
| --- | --- | --- |
| A | ![](learning-A.png) ![](learning-A-chosen.png) | ![](desert-A.png) ![](desert-A-chosen.png) |
| B | ![](learning-B.png) ![](learning-B-chosen.png) | ![](desert-B.png) ![](desert-B-chosen.png) |
| C | ![](learning-C.png) ![](learning-C-chosen.png) | ![](desert-C.png) ![](desert-C-chosen.png) |

## Run it

With the AppHost running, from `web/` on this branch: `npx ng serve --port 4201`, then open a snapshot's map on http://localhost:4201.

# Design risks in the glossary, for the MCP spec

A docs-only step, from the `/grill-with-docs` on the MCP server's design risks (spec #500, tickets #501 to #511).

- **Design Risk** named only pipe and rail networks, though trains, vehicle paths, vehicles and drones have design risks too. It now names the six families: pipe, rail design risk, train risk, vehicle path design risk, vehicle risk, drone risk.
- **Nearest station** (of a design risk) is new: the train or truck station on the same network closest to a rail or vehicle path design risk in a straight line, and how far. It is how the MCP server will say where such a risk is without a map; #501 and #502 add it to World.

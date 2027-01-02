# Satisfactory Ledger

The ledger reads a Satisfactory save file, models what flows through the world, and finds what holds its factories back. These terms are used identically in conversation, docs, code, API routes and the UI; a word the code needs that isn't here is added here first.

## Game Catalog

**Item**:
Anything that can be on a belt or in a pipe: ore, ingots, parts, fluids. Its form is *solid* or *fluid*.

**Raw Resource**:
An item extracted from the world: ores, limestone, coal, SAM, water, crude oil, nitrogen and the like. Every other item is *non-raw*.

**Recipe**:
The game's input amounts, output amounts and cycle time for one building type. It may be an *alternate* recipe.

**Secondary Output**:
An output of a recipe that isn't its main product, such as Heavy Oil Residue from Plastic. Not a **Byproduct**, which a blueprint's designer declares.

**Comes last / Shares evenly**:
Where a secondary output comes into the junction its pipe first reaches: higher than another source of its liquid, it **comes last** and backs up as soon as the other source can meet the demand; level, the junction **shares evenly** and it backs up when it makes more than its share. Lowest, it goes first (BR-A24).

**Building**:
A production machine type that runs a recipe: Smelter, Constructor, Assembler, Refinery and the like.

**Transport Tier**:
A belt or lift (Mk.1–Mk.6), or a pipe (Mk.1–Mk.2 and their *clean* variants), with its maximum throughput. A lift carries as much as the belt of its mark, a clean pipeline as much as the pipeline of its mark.

**Belt or lift / Pipe** (of a transport tier):
What a tier carries: a belt or lift solids, a pipe fluids. A link between factories is weighed by the top tier of the one its item needs (BR-O1).

**Resource Node**:
A spot on the map where a resource can be extracted, with its **purity** and position, named as the game and the save name it (ADR-0015). A resource well's satellite nodes are resource nodes of their own kind.

**Purity**:
How rich a resource node is, multiplying an extractor's rate: impure ×0.5, normal ×1, pure ×2 (BR-W9).

**Extractor**:
A building that takes a raw resource out of the world: a miner Mk.1–Mk.3, an oil, water or resource well extractor. Its **extraction rate** is what it extracts per minute on a normal node at 100% clock speed.

**Icon**:
The game's own picture of an item, a resource or a building, shown beside its name and on the map (ADR-0032). The **icon set** is all of them at once; an import replaces it whole.

**Map Art**:
The game's own map picture under the world map: one rectangle of the world, cut into **tiles**; an import replaces it whole (ADR-0020).

**Catalog Entry**:
An item, building, transport tier, recipe or extractor taken from the game's Docs file, identified by the game's class name.

**Catalog Import**:
One import of the Docs file: the game version, when it happened, and per kind of entry how many were added, updated or marked no longer in the game (ADR-0009).

**Buildable** (class):
What the catalog knows of a kind of buildable: its class name and the name the game shows (a *Freight Platform*, a *Smart Splitter*). A **Building** is the narrower kind a recipe runs in.

**Fluid Colour**:
The colour the game gives a fluid or gas, as its pipes show it. Solids have none.

**Stack Size**:
How many of an item fit in one inventory slot: 1, 50, 100, 200 or 500. Fluids have none.

**Storage**:
A building that holds items, in slots or, for a fluid buffer, a volume in m³: storage containers, fluid buffers, freight platforms, truck stations, drone ports, the depot uploader.

**No Longer In Game**:
A catalog entry that a later import didn't contain. It stays in the catalog, so references to it stay valid.

**Rate**:
An amount of an item per minute, kept as an exact fraction. Fluids are in m³/min.
_Avoid_: ratio (the spreadsheet's workaround; rates follow from recipes)

## World

**World**:
Every snapshot with the same session name. Factory definitions belong to a world (BR-W11).

**World Snapshot**:
One imported save: when it was saved and imported, its world graph, and what the import couldn't place. Every snapshot is kept (BR-W10).

**World Graph**:
The world as read from one save file: its buildables and how they're connected. Never changed after import.

**Buildable**:
Anything built in the world that items move through: a machine, provider, consumer or piece of logistics, identified by its id in the save, which stays the same from save to save. The game's own term.

**Connection**:
Items moving from one buildable's output to another buildable's input.

**Upstream / Downstream**:
Upstream of a buildable is what feeds it; downstream is what it feeds.

**Port**:
Which output of a splitter a belt leaves from, or which input of a merger it enters by, counted from 0.

**Machine**:
A building in the world that runs a recipe, with its clock speed and somersloops.

**Provider**:
A building that brings items into the network from outside: an extractor, or a train, truck or drone station. Never part of a factory; it can supply several (BR-W1).

**Consumer**:
A building that takes items out of the network: an AWESOME Sink, the dimensional depot uploader, a generator, a station that loads. Never part of a factory (BR-W8), except a generator chosen as one of its machines (BR-W2).

**Sink**:
A consumer where what reaches it leaves the network for good: in a factory's handovers it counts as **sunk** (BR-A18). The AWESOME Sink is the game's.

**End Consumer**:
A consumer that takes items to run and gives nothing back to the network; in a factory's handovers what reaches it is shown by building (BR-A18).
_Avoid_: uses up, consumer by building

**Uploader**:
A consumer that takes only what the line's other consumers leave (BR-A8), and stores it: the dimensional depot uploader.

**Generator**:
A consumer that makes power by burning a fuel, and whose burn rate the Catalog knows (ADR-0021, BR-A8); one that burns nothing, as geothermal, isn't one. Defined once: it's what can be one of a factory's machines (BR-W2) and what has known rates in the flow. With a known fuel it takes its **burn rate**, water if it needs any, and leaves its **byproduct** (BR-A8); as one of a factory's machines, its **power** counts as the factory's (BR-A15).

**Burn rate**:
How much fuel a generator burns a minute at full power: its power ÷ the fuel's energy, × 60. For a drone port, what the drones refuelling there burn a minute, from their latest trips (BR-A16). For a truck station, what the vehicles refuelling there burn a minute, from the station's records of them (BR-A28).

**Station**:
A building vehicles load and unload at. Belts or pipes leaving its outputs make it unload, as a provider of unknown rate; belts or pipes into its inputs make it load, as a consumer (BR-W1, BR-W8). In an arrangement it stays where it is, keeping its plots, and it's a spot its belts or pipes go down to (BR-O1, BR-O2).

**Logistics**:
Everything that moves items between buildings without changing them: belts, lifts, pipes, splitters, mergers, storage containers, fluid buffers. A belt, lift or pipe has a **capacity** from its tier.

**Solids / Fluids**:
What a line can carry: belts, lifts, splitters, mergers and containers carry solids; pipes, junctions and fluid buffers carry fluids (BR-A3).

**Pipe network**:
Every pipe, junction, pump, valve and fluid buffer connected by pipe, treated as one hub that takes from what feeds it and shares over what it feeds (BR-A6, ADR-0023).

**Gas line**:
A **pipe network** that carries a gas: one of its pieces holds a gas, or, empty throughout, what puts fluid into it makes one. Gas needs no **head lift**, so a gas line gets no head lift estimate, and the design risks about lifting or levels leave it out.
_Avoid_: gas network, gas pipe

**Unconnected network**:
A **pipe network** with no machine on it yet: one still being built.
_Avoid_: unfed network

**Curve**:
How a belt or pipe runs as built: the points the save keeps for it, with the direction it leaves and arrives at each.

**Footprint**:
The ground a building covers seen from above: a rectangle from the game's clearance boxes, turned the way the building faces.

**Loose End**:
An end of a belt, lift or pipe connected to nothing in the save, so items can't go on, or come in, there. An end linked to a building the ledger doesn't read counts as connected.

**Sort Rule**:
What one output of a smart or programmable splitter sends: an item, *any*, *any undefined*, *overflow* or *none* (BR-A4).

**Stock**:
What a station or storage container holds right now, per item, as the save stores it (BR-A9).

**Contents**:
What's on a belt or lift, in a splitter's or merger's buffer, or in a machine at save time. Unlike stock, never counted as supply.

**Inventory**:
What something at the end of a line holds, and how much fits: slots, a fluid volume or the dimensional depot. It takes an item until full, then as fast as the save shows that item **arriving** (BR-A7).

**Cargo**:
What an empty station is taken to carry: what the stations its lines meet hold, or else what's on its lines' belts (BR-A9).

**Item Offer**:
What a provider can deliver: an item and a rate per minute. For an extractor, its extraction rate × its node's purity × its clock speed (BR-W9); unknown for a station.

**Demand / Production**:
What a buildable asks and makes per minute at 100%, when that's known (BR-A1, BR-A8, BR-A16). What it **consumes** are the items it takes, rate known or not.

**Drone layout**:
A snapshot's drone ports, with the port each is paired with, and its drones, as read from its save: kept next to the **world graph**, not in it, as the **rail layout** and the **vehicle path layout** are. A drone port stays a **Station** in the flow as well. Never changed after import.

**Drone route**:
A drone's round trip between its home port and the port it's paired with: the flat distance between them, and how long its latest trip took (BR-A16).
_Avoid_: route (a **train**'s or a **vehicle**'s way over rails or roads)

**Flight line**:
The line the map draws for a drone, from its home port to the port it's paired with: an arc bowing to the right of its way, with an arrow at the paired port, so two ports flying to each other get two arcs apart (the owner 2026-12-25). Only a drone whose home port is paired is drawn; nothing is drawn in 3D, nor its **saved place**.
_Avoid_: bearing line (a bearing is an angle)

**Drone risk**:
A **design risk** of one drone's flight between its two ports, listed per drone on the Drones tab. A risk of the port it flies to, like too many drones docking there in turn, shows on every drone using that port; a port without a flight, with a drone but no pairing or the reverse, has its risk listed under the port (BR-A31). A drone port whose output is full isn't one: that is the flow backing up. Neither is a drone too slow for its line: that is the flow's.

**Crowded port**:
A drone port whose one dock is asked for more than all of the time by the drones using it, its own included, so the others queue above it (BR-A31). A queue behind a drone that can't unload is not one: that is the flow backing up.
_Avoid_: busy port, full port (a port whose output is full)

**Trip cost**:
The energy a drone's round trip costs: 24,000 MJ plus 6 MJ per metre there and back.

**Refuels at**:
The port a drone takes its fuel from: its home port when fuel is in that port's slot, otherwise the port it's paired with (BR-A16).

**No drone refuels here**:
A drone port with fuel in its slot where no drone refuels: it burns none of that fuel, and a line that brings it backs up. A state of its own, not a burn rate of 0 (decided 2026-11-26).

**Station record**:
What a truck station saves about one vehicle that docks there: its average fuel per dock, its average time between docks, and whether it ever refuelled there (BR-A28). Kept by the station, so it outlives a vehicle that's gone or no longer stops there.

**Station cargo**:
The items a truck station loads onto its **vehicles** or unloads from them. For one that loads: what it holds, and what the belts into it carry, without the fuel for its slot. For one that unloads: what it holds, and what its vehicles loaded since their previous unload.
_Avoid_: contents (what it held at the save)

**No vehicle refuels here**:
A truck station with fuel in its slot where no vehicle refuels: the same state as *no drone refuels here*, for vehicles (BR-A28).

**Foundation**:
A piece of ground the player builds on. The flat ones (foundations, half foundations, frames, glass, **corner extensions** and inverted ramps) make **slabs**; **ramps** and **quarter pipes** are foundations too, but make none. Roof pieces aren't foundations (BR-W15).

**Corner extension**:
A flat **foundation** for a corner, so part of a **slab** like the others (BR-W15).

**Quarter pipe**:
A **foundation** that makes no **slab** and belongs to no factory, but is drawn like the others, in its real shape (BR-W15).
_Avoid_: pipe on its own, which carries fluids

**Slab**:
Foundations whose tops are level and that touch along an edge: one piece of ground to build on, its holes included. A **ramp** is no part of it, and one lying directly on another is a slab of its own. It may belong to a factory (BR-W15).
_Avoid_: floor for the foundations alone; **Belt Floor** (an arrangement's); platform (a train station's)

**Ramp**:
A foundation with a sloped top, a tilted foundation and foundation stairs included. It goes with the **slab** at its foot, and ramps in a row with the one at the bottom (BR-W15). An inverted ramp has a flat top, so it is part of a slab.

## Rail network

**Rail layout**:
A snapshot's tracks, signals, train stations and trains, as read from its save: kept next to the **world graph**, not in it, since a track moves no items by itself (decided 2026-12-09). Never changed after import.

**Rail network**:
Every **track** joined to the others, the tracks built into train stations and platforms included. A world can hold several; each is checked on its own.

**Unused rail network**:
A **rail network** that no train's **timetable** stops on: abandoned or still being built. Its design risks are found, but listed and drawn on the map only when asked for, as for an **unconnected** pipe network.

**Track**:
One piece of track as built, between its two **track ends**, with its **curve**.
_Avoid_: rail, segment, section

**Track end**:
One of a track's two ends, joined to the track ends it meets.

**Switch**:
A track end joined to more than one track.

**Buffer stop**:
The building that closes a track end.

**Rail piece**:
One of the things the rails are built of, as the map and the 3D view show and describe them: a **track**, a signal, a **buffer stop**, a **switch**, a **train station** or a **platform**.
_Avoid_: rail part (a **needless part** is a design risk's word)

**Dead end** (of track):
A track end joined to nothing and closed by no **buffer stop**. A design risk, not a part. Two such ends within 1 m of each other are one risk, **not joined**, instead of two dead ends.

**Junction**:
Where tracks split, join or cross.
_Avoid_: crossing (the belt floor's), intersection (the **vehicle paths**')

**Turning loop**:
A loop of track a train turns round in.
_Avoid_: loop (the flow's)

**Block signal / Path signal**:
The game's two signals. A signal **faces** the block it lets trains into.

**Block**:
The track between signals: a train enters it only when no other train is in it. Worked out from the signals, since the save doesn't keep it. A switch doesn't split a block.

**Path block**:
A **block** a **path signal** lets trains into.

**Signal error**:
What the game shows on every signal into a **block** it judges wrong: "Block has no exit signal", "Signal loops into itself", "Block has conflicting entry signal types", "Path block cannot contain stations", or, on the signal itself, "Signal has missing connections". Trains stop at a signal in error, except one with missing connections: no train passes it. The save doesn't keep it, so we work it out; each is a design risk (*no exit signal*, *signal loops into itself*, *mixed entry signals*, *station in a path block*, *signal on no track*), and a signal in error is drawn red on the map.
An **entry signal** of a block observes a track end in it and guards one on a track; an **exit signal** guards a track end in it and observes one on a track.

**Ring of blocks**:
**Blocks**, each leading into the next, that come back to the first. Only blocks a train can stop in count, not **path blocks**. A ring can lock only when each step from one of its blocks into the next is made by a train of its own: a train that crosses part of the ring and leaves it waits for a block outside the ring.
_Avoid_: loop (the flow's), roundabout

**Two-way track**:
Track a train may run either way: signals face both ways along it, or there are none. A point is signalled both ways when a signal faces each way there; the save's two-way mark on a signal alone doesn't make it so.

**Spare piece** (of track):
A track with an end joined to nothing that lies on other track along its whole length, within 2 m: a piece a blueprint leaves under the line at a switch. You can't see it in the game and no train drives onto it, so the rail layout leaves it out: it is in no block and no rule sees it.
_Avoid_: stub, leftover

**Run of track**:
**Tracks** joined end to end between **switches**, or between a switch and a track end joined to nothing: a train on it can only go on or come back. *Two-way track signalled one way* and *two-way track split into blocks* look at one run at a time.
_Avoid_: section, segment

**Stretch**:
What a design risk covers when it is more than one track end, signal or **block**: a **run of track** split into blocks, or a **ring of blocks**. Reported once, at its first **entry signal** by id (for a run, the first signal a train passes coming onto it), with the whole of it highlighted.

**Train station**:
The named building a **timetable** stops at. Not every **Station** is one: a freight platform is a Station in the flow, and a **platform** of a train station on the rails.

**Docking direction**:
The way a train travels as it docks at a **train station**: through its **platforms** to the station, its locomotive ahead. The station's x axis in the save points the other way, along its platform row. Confirmed in the game by the owner (2026-12-10): a train drives along its platforms before it stops.

**Platform**:
A freight, fluid or empty platform built onto a **train station**, in a row.

**Train**:
Its **cars** in order, each facing one way, and its **timetable**. Part of the **rail layout**: we don't read where it is.
_Avoid_: consist

**Car**:
One locomotive or freight wagon of a **train**.
_Avoid_: vehicle (a **vehicle** drives on **vehicle paths**), wagon (for a locomotive)

**Train length**:
16 m per **car** (the wiki's; the save doesn't keep it).

**Timetable**:
A train's **stops** in order, each at a **train station**.

**Route** (of a train):
The tracks a train takes from one **stop** of its **timetable** to the next, last to first included: the shortest, with 100 m added per **train station** passed, as the game chooses. A leg is as long as its tracks together, its two train stations' included, without those 100 m. Worked out from the layout; a leg the game's tie-breaks don't settle is **unpredictable** and left out. Not where the train is now.

**Room**:
The length along a train's **route** from a signal to the next place it may stop: a signal, or its own stop. A train longer than the room leaves its tail behind the signal.

**Stands / Tail** (of a stopped train):
Where a train stopped at the signal after a **path block** is: it **stands** in the **room**, its length back from the room's end and at most the room; its **tail** is the rest of it, back past the signal into the path block. The map and the 3D view draw the train where it stops car by car, the part of its tail past the room red (BR-A27).

**Track span**:
Part of one **track**, from one length along it to another, measured from its first **track end**.
_Avoid_: stretch (a design risk's), segment

**Train error**:
What the game shows on a train it can't drive: "No path" or "Station unreachable", "Station unreachable with signals", "Invalid locomotive placement". The save doesn't keep it, so we work it out from the **route**: each is a train risk, listed first. A train with an invalid locomotive placement gets only that one.

**Through line**:
Track that other trains' **routes** run over without stopping. A **train station** on it is a minor train risk: the trains passing through are **held up** behind a train while it loads or unloads there.

**Held up** (train):
A train whose **route** runs through a **train station** on a **through line** without stopping there. The risk shows on it as well as on the train docking there.

**Passing lane**:
Two tracks side by side between two **switches** on otherwise **two-way track**, where a train waits for an oncoming one to pass.
_Avoid_: passing siding, passing loop, crossing (the belt floor's)

**Wait cycle**:
**Blocks**, each one where some train's **route** may stop waiting to enter the next, that come back to the first, with a different train waiting in each block for the next one: they would wait on each other for ever. A train only passing through a block doesn't hold it. Two trains meeting head-on are the smallest. For **vehicles**, the same with stops in place of blocks: each vehicle stands at a stop that lies in an **intersection**, and its way on needs the intersection the next one stands in (BR-A30). A vehicle waiting on its way holds no intersection, so only stops count.
_Avoid_: deadlock (the outcome, not the pattern)

**Two-headed train**:
A train with a locomotive facing each way, so it can drive either way. Only such a train turns round without a **turning loop**.

**Rail design risk**:
A **design risk** of the **rail layout** itself, whatever trains run on it. Listed on the Rail design tab (BR-A26).

**Train risk**:
A **design risk** of one train's **route** through the **rail layout**: it can't drive, doesn't fit where it stands, waits for ever, or holds others up. Listed on the Trains tab and counted per train (BR-A27).

## Vehicle paths

**Vehicle path layout**:
A snapshot's **vehicle paths**, their nodes, truck stations and **vehicles**, as read from its save: kept next to the **world graph**, not in it, as the **rail layout** is (decided 2026-12-18). A truck station stays a **Station** in the flow as well. Never changed after import.
_Avoid_: road layout, path layout (the pipes' layouts)

**Vehicle**:
A wheeled vehicle that carries cargo and drives a **route** by itself: a truck, fluid truck, tractor, explorer or factory cart (the owner 2026-12-18: the factory cart is equipment in the game, but it has a slot and can drive by itself). Read only while it drives by itself, whatever its **stops**; one driven by hand or parked isn't. We read the fuel it burns and its **saved place**, but not its cargo. The Cyber Wagon carries cargo but no vehicle path takes it, so it isn't one.
_Avoid_: truck (for vehicles of every type), car (a **train**'s)

**Vehicle path**:
One piece of road as built, from its start node to its end node: one way only. Its **vehicle path type** says which **vehicle** types may drive it, and it carries the game's verdict per type on whether one can (a turn too sharp, no floor, too steep, an obstacle, under water).
_Avoid_: road, segment, path (alone, beside pipes and belts)

**Vehicle path type**:
Which of the game's five kinds of **vehicle path** a path is, and so which **vehicles** may drive it (the owner 2026-12-18): a **universal vehicle path** takes tractors, trucks, fluid trucks and explorers; a **tractor path** only tractors; a **truck path** trucks and fluid trucks; an **explorer vehicle path** only explorers; a **factory cart vehicle path** only the factory cart. So a factory cart drives only its own type, and no type takes the Cyber Wagon.

**Vehicle path network**:
Every **vehicle path** joined to the others at their nodes. A world can hold several; each is checked on its own.

**Unused vehicle path network**:
A **vehicle path network** that no **vehicle** has a **stop** on: abandoned or still being built. Its risks are found, but listed and drawn only when asked for, as for an **unused rail network**. A single path no route drives, in a network that is used, isn't unused in this sense.

**Legacy path**:
A **vehicle path** the game made from a route recorded before 1.2. Read and drawn like any other, but marked: it can't be edited, and the game neither judges it nor works out its **intersections**.

**Intersection**:
Where **vehicle paths** come close enough for vehicles to touch: a crossing, a merge, a split, or two paths side by side. One vehicle at a time holds it, and enters only when the stretch after it is free too. The game calls it a junction ("Vehicle has spent too long waiting for a junction"); we keep intersection so it isn't confused with the rails' (the owner 2026-12-19).
_Avoid_: junction (the rails'), path block (the rails')

**Intersection group**:
**Intersections** whose stretches overlap, chained together: crossings close together make one group. Several vehicles can be in one group, each on a stretch the others' don't overlap, so vehicles can still lock inside it when they stop there (a **wait cycle**).

**Vehicle path condition**:
What the game's colour of a **vehicle path** says, one per path; the map and the 3D view draw it in that colour (the owner 2026-12-22). When more than one holds, the first of these counts: **invalid** (red), at least one **vehicle** type the path is meant for can't drive it, as when a building was placed too close to it; **loose end** (yellow), no other path and no truck station at one of its nodes, or at both; **intersecting** (green), it's part of an **intersection**; **connected** (blue), none of these. A **legacy path** keeps a mark of its own instead.
_Avoid_: dead end (the risk: paths arrive at a node and none leaves it, or the reverse)

**Through path**:
**Vehicle paths** that other vehicles' **routes** run over without stopping. A truck station on one is a vehicle risk: the vehicles passing through stop behind a vehicle while it docks there.

**Vehicle path design risk**:
A **design risk** of the **vehicle path layout** itself, whatever vehicles drive on it: a station off the paths, a dead end (BR-A29).

**Vehicle risk**:
A **design risk** of one **vehicle**'s **route** through the **vehicle path layout**: it can't drive, runs out of fuel, waits for ever, or holds others up (BR-A30).

**Stops** (of a vehicle):
A **vehicle**'s truck stations in order, last back to first: what the game calls its route.
_Avoid_: route (the way it drives), timetable (a **train**'s)

**Route** (of a vehicle):
The **vehicle paths** a vehicle drives from one **stop** to the next, last to first included: the shortest by **virtual length** over the paths whose **vehicle path type** takes it, as the game chooses. Only an exact tie leaves a leg unpredictable. Not where the vehicle stands: that is its **saved place**.

**Saved place** (of a vehicle):
Where a **vehicle** stood, and which way it faced, when the game was saved (the owner 2026-12-23). Not where it is now, and no **vehicle risk** is worked out from it.
_Avoid_: position (alone), location

**Virtual length**:
A **vehicle path**'s length with each climb counted extra, as the game measures it. A vehicle driving by itself burns 5 MJ per metre of it, and takes the way that is shortest by it.

**Fuel stop**:
A truck station where vehicles refuel: one of a vehicle's **stops** with fuel in its slot or a **fuel belt** bringing some, for a vehicle that burns fuel (BR-A30). A vehicle refuels only once its tank runs low, at whichever fuel stop comes next.
_Avoid_: **refuels at** (a drone's one port)

**Fuel need**:
What the vehicles that refuel at a **fuel stop** burn there a minute: the **fuel shares** of all of them. It is **known**, or **not known** with the reason, and the station is then *not checked* (BR-A30). Worked out from the **routes**, so steadier than the station's **burn rate**, which fades to 0 between refills.
_Avoid_: fuel demand

**Fuel share**:
The part of a vehicle's fuel that one of its **fuel stops** gives it, a minute: what its round trip costs by **virtual length**, over its time between docks, split evenly over its fuel stops (BR-A30).

**Fuel belt**:
The belt into a truck station's fuel input. It brings fuel only, and none of the station's cargo.

**Could bring** (of a fuel stop's belts):
What the **fuel belt** would bring a minute if the station took all it was offered, with the line's other consumers taking theirs and each splitter giving it its turn (BR-A30). Not what flows: that is capped at what the station burns. **Unreliable** when it may be too low: belts of unknown speed, mixed items on a plain splitter, or a flow that didn't settle.
_Avoid_: supply (what arrives, BR-A28), spare

**Vehicle error**:
What the game shows on a vehicle it can't drive: station unreachable, not on path, too few stations, no fuel, deadlocked. Unlike a **train error**, the save keeps it, so we read it, as the vehicle's status. It is one error at a time, and only once the vehicle runs into it, so the **vehicle risks** are worked out all the same.

## Power

**Grid**:
Everything joined by wires, by **power switches** that are on and by lights control panels: what makes and uses power together, and trips together. A power switch that is off splits it in two. It holds at least one **power user** or something that makes power; loose poles aren't a grid (BR-W17).
_Avoid_: circuit (the game's word for the part joined by wires alone), power network

**Grid without power**:
A **grid** on which nothing makes power.

**Now / Everything running / Peak** (of a grid or a factory):
What it uses at the moment of the save; with every machine that could run running, those whose use varies at their average; and with all that varies at its highest at once. What a grid makes has the first two (BR-W18).

**With the fuel it gets** (a factory's own generators):
What they make over time by the flow analysis, their power times their **utilisation** (BR-A15); not the moment of the save, which is **now**.

**Open switch**:
A **power switch** that is off, between two **grids** it could join.

**Power user**:
Anything that draws power from a **grid**, lights included, built or not: a worn hover pack is a power user too. A drop pod isn't: it's left out (BR-W17).
_Avoid_: consumer (that takes items)

**Power switch**:
A switch between two parts of the wiring: on, it joins them into one **grid**; off, they are two.
_Avoid_: switch alone (that's a track's)

**Priority switch**:
A **power switch** the game turns off by itself, by its priority, when its grid falls short of power.

**Priority group**:
The number, 1 to 8, that says when the game turns a **priority switch** off: 8 first, 1 last. Without a group it never does.

**Shed**:
To cut a part off a **grid** by turning a **power switch** off, by hand or by the game.

**Power plant**:
The generators of one kind on a **grid** whose fuel or water comes over the same lines (BR-W20).

**Plant's supply**:
Everything that needs power and that a **power plant**'s fuel or water depends on, back to the miners and extractors. Nuclear fuel rods aren't followed, and the trail stops at a station (BR-W20).
_Avoid_: a factory's supplies (BR-W14)

**Part** (of a grid):
What is joined with no **power switch** between: the smallest piece of a **grid** that can be turned on or off.

**Starter**:
What makes power without needing any, so it can get a dead **grid** going: geothermal, the Alien Power Augmenter, a biomass burner, or another grid behind an **open switch** (BR-A34).

**Spare power**:
What the parts already on make, less their **peak**. A part is safe to join when it covers that part's peak.

**Restart plan**:
The steps that get a **grid** going again when everything on it is off, with only what's built (BR-A34).

**Power risk**:
A **design risk** of a **grid**: it can trip, leaves something without power, can lose a power plant, or is hard to get going again (BR-A33). Not that a grid has tripped: a save doesn't record that.

## Factories

**Factory**:
A group of machines the player selects, generators included (BR-W2); its logistics, outputs and inputs are derived per snapshot (BR-W3, BR-W4). A machine is in one factory at most; of two factories stored before that rule with the same machine, the oldest owns it, though each counts it as its own (BR-W5).
_Avoid_: factory for a blueprint design (see **Blueprint**); output belt (factories are defined by their machines since 2026-11-12)

**Factory Preview**:
What the machines chosen so far would make a factory, traced in a snapshot without saving it: the logistics it would own and its outputs and inputs (BR-W3, BR-W4).

**Factory Draft**:
A factory being defined or edited and not saved yet: the machines chosen so far, none of them another factory's (BR-W5), its name and its **Factory Preview**. Saving it stores the factory; stopping throws it away.
_Avoid_: factory definition for the unsaved one (a definition is what's stored)

**Factories in a snapshot**:
A world's stored factories matched in one of its snapshots all at once: per factory its machines found or missing, whether it's traceable there and its members, and who owns each machine (BR-W5, BR-W11). It also holds what every factory's handovers read from the whole snapshot: its sinks, its end consumers and each buildable's class, read once.

**Missing Machine**:
A factory's machine that isn't in a snapshot, not even rebuilt: no machine of its class stands within a metre that no other factory has by its id or, being older, as its own rebuilt machine (BR-W11).

**Factory Members**:
What belongs to a factory in one snapshot: its machines there, the logistics it owns, its outputs and inputs, its suppliers and producers.

**Factory Output / Input**:
Where a factory hands over to the world, or the world to it: its machine or logistics on the inside, what lies across, and the items (BR-W4).

**Floor** (of a factory):
A part of a factory to show or hide in its view, as of a building: it starts at a **slab** that is no **subfloor** and runs up to the next one, with everything that stands in between (BR-W16). Numbered from the bottom up, with its height; the player doesn't name it. A way of looking at a factory, not a part of its definition.
_Avoid_: level (the **belt floor**'s); storey, which said the same

**Roof** (of a factory):
The empty **slabs** above a factory's last **floor**, with nothing of the factory on them (BR-W16). It is shown and hidden on its own, and isn't a floor. A factory with fewer than two floors has none.
_Avoid_: for the game's roof pieces, which aren't **foundations**

**Lift panel**:
The panel to choose which **floors** of a factory are shown, as in a lift: a **stop** for each floor and one for the **roof**, the highest at the top. Beside the 3D view it shows one floor, several or all; on the map one or all. An area, and a factory without floors, have the height slider instead.
_Avoid_: lift on its own, which is the conveyor lift

**Subfloor**:
A **slab** under a much bigger one, such as a platform that raises a few machines below a wide floor or roof: it starts no **floor** but belongs to the floor it stands over, however high, and is shown and hidden with it (BR-W16).

**Factory footprint**:
The outline around all of a factory's machines, seen from above. Only the part of a **slab** inside it counts when slabs are compared (BR-W16). Not a building's own **footprint**, the ground one building covers.

**Line**:
Logistics connected to each other, with the machines, providers and consumers at its ends. It belongs to a factory when every machine on it is the factory's; one that touches machines of several factories connects them (BR-W3).

**Connected** (to a factory):
Its machines, and everything reached from them through logistics up to the buildings at the lines' ends, the walk stopping at another machine. Wider than what the factory owns (BR-W13).

**Supplies** (of a factory):
What feeds a factory, walking upstream only from its machines: where its lines start, the machines of the factories that feed them, and the logistics in between. Not its own machines, nor its belts between them (BR-W14).

**Supplier**:
A provider, station or container that nothing feeds, upstream of a factory's inputs. Never part of the factory; it can supply several (BR-W1, BR-A14).

**Producer**:
A machine of a factory that reaches one of its outputs through the factory's own logistics: it makes what the factory makes (BR-A14).

**Handovers** (of a factory):
What crosses a factory's inputs and outputs, per item: on the inputs, what arrives, what it needs from outside, how short it is and its sources; on the outputs, what leaves, its destinations and what its receivers need (BR-A17 to A19).

**Source** (of an input):
Where some of what a factory takes in comes from: another factory, machines of no factory, a building on its own, or nowhere (BR-A19). *Comes from* on the factory page.

**Destination** (of an output):
Where some of a factory's output ends up: another factory, machines of no factory, a sink, an end consumer, storage and stations, or nowhere (BR-A18).

**Receivers' Need**:
What the machines and generators a factory's outputs reach would take of an item at 100%, from whatever source (BR-A18).

**Others Bring / Short**:
Of those receivers: what they take now from sources other than this factory, and what more they'd take at 100% than they get now from all sources (BR-A18).

**Sunk / Can't Leave**:
Of a factory's output: what reaches an AWESOME Sink, and what its output-blocked producers would make more at 100% (BR-A18).

## Analysis

**Steady State**:
What flows where once everything has run long enough to settle, to within 0.0001/min (BR-A1 to A10).

**Flow Part**:
A connected part of the world, simulated on its own. One that hasn't settled within 2,000 sweeps is **approximate**: its numbers came close but some still moved (BR-A10).

**Analysis Status**:
Whether a snapshot's analysis is ready: *pending* until it's computed, *ready*, or *failed* with its reason (ADR-0017). A snapshot's rails and its pipes each have a status of their own, the same three, since they're worked out apart from the analysis (ADR-0037). A ready or failed one **holds** as long as it was worked out by the current version of its rules; after that it's **outdated**, and worked out again.

**Finding**:
Something the analysis reports about a snapshot, with where it stands in the game: every machine and why one runs below 100%, a bottleneck, unused supply, or a source of unknown rate and how long its stock lasts (BR-A9, BR-A11 to A13).

**Design Risk**:
A pattern that will fail, or a **needless part**, whether or not it fails in this snapshot. Seven families: of a pipe network, of a **rail network** (a **rail design risk**), of a **train**'s route (a **train risk**), of the **vehicle path layout** (a **vehicle path design risk**), of a **vehicle**'s route (a **vehicle risk**), of a drone's flight (a **drone risk**) and of a **grid** (a **power risk**). Named by a title and a summary of its source's advice: for a pipe network the Pipeline Manual and its page, for a rail network the game's own signal error or the wiki's page. Not a **Finding**: a finding says how the snapshot runs.

**Nearest station** (of a design risk):
For a **rail design risk** or a **vehicle path design risk**, the train or truck station on the same network that lies closest to it in a straight line, and how far: how a player finds the risk without a map ("a dead end 340 m from Coal Mine"). A rail design risk that sits at a train station names that station, at 0 m. A network with no station has none; the risk is then placed by its position alone (BR-A32).

**Needless Part**:
A design risk whose part does nothing where it's built: it costs a build or power and changes nothing about how the network runs, like a pump on a gas line, or a pump the fluid reaches past without, within the design **head lift**. Minor, since nothing fails, but still a design risk: one more part to build, power and get wrong.
_Avoid_: waste (a generator's byproduct), wasted pump

**Unconnected** (network):
A pipe network with no machine or extractor on it, only stations, buffers and pipes, like an unused blueprint's. Its design risks are still found, but listed, drawn and counted only when asked for, and then marked as unconnected.
_Avoid_: unfed (a station can feed a network that has nothing built on it yet)

**Head Lift**:
The height a fluid can rise above what pushes it: a machine's fluid output, an extractor, or a pump. Each has a **design** head lift and a **max** head lift 10% above it (10 m and 11 m for a fluid output or an extractor); up to the design head lift the fluid flows, between the two it is **near the limit**, and above the max it doesn't flow (BR-A22). Each piece fluid is estimated to reach has one **head lift status**: **within head lift** (its top at or under the design head lift), **near the limit**, or **short of head lift** (its top above the max). A fluid buffer has none of its own: it feeds over a rise only once something else has filled the pipe across it. Gas has none. Not what **reaches** a buildable (BR-A23).
_Avoid_: pressure, reach

**Feed Line**:
The pipes that bring a fluid along machines at one height to their inputs: each input's own pipe and the pipes between it and the other inputs whose ends are within 1 m of its height. Not a **riser**, which brings the fluid up to them; **head lift** alone judges that. A feed line more than 1 m below the inputs is a design risk.
_Avoid_: manifold, header

**Riser**:
The pipes that bring a fluid up to a feed line, from an extractor, a machine's output or a pump, or between the floors of a tower.

**Heap**:
A pipe that climbs above the junction it leaves and comes back down to the inputs it feeds. When the supply runs short, the machines past it are served last, after those on a branch that doesn't climb as high. Not a riser, which stays up.
_Avoid_: hump, overflow junction

**Utilisation**:
The share of 100% a machine runs at: the lowest of what its inputs supply and its outputs take (BR-A1).

**Carries / Reaches / Takes**:
How every finding and trace reads the analysis (decided 2026-11-26): what a piece of logistics **carries**, what **reaches** a buildable over the logistics ending at it, and what a machine or generator **takes** at the rate it runs (BR-A23).

**Starved / Output Blocked**:
Why a machine runs below 100% (below 99.9%): too little of an input is offered, or an output can't leave (BR-A11).

**Bottleneck**:
The first belt, lift or pipe of a line at its capacity while more is offered upstream (BR-A12).

**More capacity** (of a bottleneck):
What carries all that's offered to a bottleneck: the lowest tier of its kind that carries it alone, or else that many lines of the highest tier side by side (decided 2026-11-22).

**Unused Supply**:
What a provider could deliver on top of what it does (BR-A13).

**Spare**:
What a connection takes only once the line's other consumers have what they want: the fuel of a truck station or a drone port whose rate isn't known (BR-A8).

**Batch**:
What one cycle of a recipe makes of a product, somersloops included. A machine whose next batch doesn't fit in its output slot waits (BR-A7).

**Leaving / Backing up**:
A machine's product with room for more than one batch in its output slot is **leaving**, and never holds the machine back; with room for one batch at most it's **backing up** (BR-A7).

**Assumed / Confirmed Supplied**:
A source of unknown rate is assumed to supply what's asked; confirmed when its stock lasts 30 minutes at that rate (BR-A9).

**Running on stock**:
A machine or generator running on what it holds, because its belts bring less than it uses; it counts while the stock lasts 30 minutes (BR-A17).

**Loop**:
Machines that feed each other, directly or through others. It starts as if running; one that can't keep itself going winds down (BR-A10).

**Pipe flow**:
What flows through a pipe in the model: its own flow for a pipe between a network and a machine, else what its whole network takes in (BR-A6). Not in the save.

**Trace** (upstream, downstream):
Following a shortage upstream, or an output blockage downstream, from the held-back machines of one class and recipe to where it **starts**: the first place that holds the item back for a reason of its own (BR-A20, BR-A21).

**Cause** (of a start):
Why a start holds the item back (decided 2026-11-22). Upstream: *too few producers*, *bottleneck*, *source at its limit*, *taken by others*, *producer output blocked*, *unknown supply*, *nothing brings it*, *without a recipe*, *unclear*. Downstream: *too few consumers*, *bottleneck*, *supplied by others*, *consumer starved*, *storage full*, *nowhere to go*, *no drone refuels here*, *no vehicle refuels here*, *without a recipe*, *unclear*.

Each term, with **In plain words:** how an explanation may also say it (ADR-0035). The eval reads these wordings, ignoring case; a "…" stands for any words in the same sentence. A fair wording that isn't here is added here, never to the eval.
- *too few producers*: the producers run at full speed and all they make arrives, but it isn't enough. **In plain words:** "not enough producers", "more producers", "not enough machines make", "make too little", "makes too little", "can't make enough", "too few … producing", "not enough … machines producing".
- *bottleneck*: a belt, lift or pipe on the way is at its capacity while more is offered to it. **In plain words:** "at its capacity", "at capacity", "at full capacity", "can't carry more", "carries all it can".
- *source at its limit*: a miner or extractor gives all it can. **In plain words:** "at its limit", "gives all it can", "extracts all it can", "mines all it can", "delivers all it can", "can't give more", "producing all … it can".
- *taken by others*: the producers make enough for the machines asked about, but other machines get part of it first. **In plain words:** "taken by other", "other machines take", "others take", "goes to other machines", "used by other machines".
- *producer output blocked*: the producers can't get their own output away. **In plain words:** "output blocked", "output is blocked", "can't get its output away", "can't get their output away", "output can't leave", "can't be taken away", "blocked from leaving", "unable to get … output away", "not getting away", "can't get away".
- *unknown supply*: a station or container, of which the save doesn't say what it supplies. **In plain words:** "supply isn't known", "supply is unknown", "doesn't say how much", "not known how much".
- *nothing brings it*: no producer is connected; the line starts at nothing. **In plain words:** "nothing brings", "no belt brings", "nothing supplies", "nothing feeds", "isn't connected to a producer", "no source brings", "no supply of", "not being brought", "nothing is bringing".
- *without a recipe*: a machine on the line has no recipe set. **In plain words:** "no recipe", "recipe isn't set", "recipe is not set".
- *unclear*: the trace found no reason. **In plain words:** "not clear", "no clear reason", "no clear cause", "found no reason", "can't tell why".
- *too few consumers*: the consumers run at full speed on all that's sent, and take no more. **In plain words:** "not enough consumers", "more consumers", "not enough machines take", "take too little", "can't take all", "can't use all", "on all that's sent".
- *supplied by others*: the consumers run at full speed, partly on what other producers send them. **In plain words:** "also supplied by", "other producers supply", "also take from other", "also get it from other", "also fed by".
- *consumer starved*: the consumers are short of another input, so they take no more of this one. **In plain words:** "starved of", "short of another input", "lack another input", "missing another input", "short of an input".
- *storage full*: the line ends in a full container or station. **In plain words:** "is full", "full container", "full station".
- *nowhere to go*: the line ends at nothing, or at a machine that doesn't take the item. **In plain words:** "goes nowhere", "leads nowhere", "ends at nothing", "no line out", "isn't connected", "not connected", "leading to nothing", "connected to nowhere".
- *no drone refuels here*: a drone port has the item in its fuel slot, but no drone refuels there, so it burns none. **In plain words:** "no drone refuels", "no drones refuel", "burns none", "isn't burned", "no drone uses", "lacks a drone", "does not refuel", "doesn't refuel".
- *no vehicle refuels here*: a truck station has the item in its fuel slot, but no vehicle refuels there, so it burns none (BR-A28). **In plain words:** "no vehicle refuels", "no vehicles refuel", "burns none", "isn't burned", "no vehicle uses", "lacks a vehicle", "does not refuel", "doesn't refuel".

**Explanation**:
A finding put in words by a chat model, with a next step, where it starts, and any **unsupported numbers** it wrote (ADR-0030). It's the model's wording of the ledger's model, not a fact about the game.

**Eval case**:
A finding with a known answer, for grading explanations (ADR-0035): a world, the machines to explain and what holds them back, and the starts its trace is expected to give. *Predictable* when its world is small and built in code, *advanced* when it comes from a stored test world.

**Check** (of an explanation):
A rule code grades an explanation by, pass or fail (ADR-0035): no unsupported numbers, the names as the facts give them, the cause named, no positions or list of the starts, two or three sentences.

**Eval run**:
Every eval case explained a set number of times by one model with one prompt, each answer graded by the checks, with the **fingerprint** of what the model reads (a hash of its prompts) and each call's latency (ADR-0035). A case that passes a check only in some of its repeats is **flaky**. A **judge** may add a verdict and a reason per answer later. A change to the prompt is **kept or dropped** on the cases it changed, against the committed run before it: by the checks, with a **confirm run** of those cases when a pass rate fell, or, when both runs are judged, on the judge's verdicts (the **judged verdict**, ADR-0035).

**Baseline**:
The pass rate per check that an eval run must reach, written anew only on purpose (ADR-0035).

## Arrangement

**Optimal Arrangement**:
A proposal for where the world's factories would best stand, so the belt work to their inputs from other factories is least (BR-O1).

**Arrangement Run**:
One computation of the optimal arrangement with its area and settings (plot size, roads, solver time), kept until the player deletes it (BR-O1). Its **solver time** is what the whole run may take. A run is **pending** only while it's being computed; it ends **ready**, with an arrangement that is optimal or the best found in time, or **failed**, with the reason. Making the problem and storing the result come on top of the solver time, within a fixed time of their own. Every way a run ends without an arrangement fails it with the reason. A run a restart of World or the analysis service interrupted is computed again, once: every fetch of its problem counts as computing it, and a run that would be computed a third time fails as *interrupted twice*.

**Plot**:
One of the equal rectangles an arrangement's area is divided into, in rows and columns with roads between, sized in foundations of 8 by 8 metres. A factory takes one (BR-O1).

**Footprints** (arrangement):
The other way to place factories: each takes the whole foundations its machines cover, with a road's width kept free beside it, so the roads stagger (BR-O1).

**Fixed Place**:
What doesn't move in an arrangement and keeps its plots: a factory outside the area, a station, a drone port, a machine no factory owns, or an exclusion (BR-O1).

**Exclusion**:
A rectangle drawn inside an arrangement's area where no factory may stand, kept with the run (BR-O1).

**Undefined factory**:
In an arrangement, machines no factory owns where a line starts or ends at them, marked and named so. Defining them as a factory gives them a name and a colour.

**Belt Floor**:
The floor below an arrangement's factories where the belts between them run, in squares of one foundation, under a ceiling of configurable height (BR-O2).

**Spot**:
The squares on the belt floor where a belt ends at a building that isn't arranged: a node's extractor, a station, a drone port, or the nearest machine of a factory outside the area or of machines no factory owns (BR-O2).

**Entry** (on the belt floor):
Where the existing belt from a building outside the arranged area comes into it, in the save; a routed belt to that building joins it there (BR-O2).

**Stack**:
The belts on one square of the belt floor, one above the other and keeping their order, at most one per 2 metres of ceiling; all belts or all pipes, never both (BR-O2).

**Level** (on the belt floor):
How high a belt runs in the stacks: 2 metres a level from the floor up. A belt keeps it from turn to turn (BR-O2).

**Ramp**:
How a belt changes level by 2 metres where it turns (BR-O2).

**Lift** (on the belt floor):
Where a routed belt changes level by 4 metres or more at a turn, goes up into its factory, or comes down from it (BR-O2).
_Avoid_: for the game's conveyor lift in a save, which is logistics

**Load** (of a belt):
What one routed belt or pipe carries: an item, per minute. A link's rate of an item fills its belts one after the other (BR-O2).

**Crossing** (on the belt floor):
Where a belt or pipe passes over another: only where both run straight through the square, at right angles, on different levels (BR-O2).

**Last-resort crossing**:
A crossing where one of the belts turns, or parts from a stack swapped: allowed only for belts that can't get through otherwise, and counted and marked (BR-O2).

**Rip-up and Reroute**:
When belts can't get through, taking them all up and laying them again with the failed links first; the try with the fewest left over is kept (BR-O2).

## Blueprint design

On hold since ADR-0012. Clock Speed, Power Shard, Somersloop and Slot Count still apply to machines in the world.

**Blueprint**:
A design made in the 6×6 (Mk.3) Blueprint Designer that turns its inputs into one main product and optionally a byproduct.
_Avoid_: factory (a factory is placed, a blueprint is designed)

**Production Step**:
One recipe running on a number of identical machines, with the same clock speed and somersloops: "4× Constructor making Iron Plate at 100%".

**Clock Speed**:
A machine's speed, 1%–250%, scaling its inputs and outputs linearly. Under 100% it's underclocked, over 100% overclocked.

**Power Shard**:
What overclocking takes: one per started 50% above 100%.

**Somersloop**:
A production amplifier placed in a machine's slots. It raises output, not input; full slots double the output.

**Slot Count**:
How many somersloops a building can hold.

**Main Product**:
The single item a blueprint is built to produce.

**Byproduct**:
A secondary output of a blueprint, declared by the designer.

**Undeclared Surplus**:
An item with a balance above zero that's neither the main product nor a declared byproduct. A design error.

**Precision Surplus**:
A tiny undeclared surplus that the game's clock precision (4 decimals) can't remove. Allowed (BR-B15).

**Balanced / Unbalanced**:
A blueprint is unbalanced while it has a deficit or an undeclared surplus. Only a balanced blueprint can be placed.

**Blueprint Input / Output**:
An item rate crossing a blueprint's edge, per copy, derived from its production steps.

**Item Balance**:
The net rate of one item inside a blueprint: produced + input − consumed − output.

**Surplus / Exact / Deficit**:
An item balance above, at or below zero.

## Factory network

On hold since ADR-0012; the supply line terms will be redefined on the real graph. The belt floor of an arrangement already routes items as supply lines (BR-O2).

**Placed blueprint**:
A blueprint placed in the world, stacked vertically a number of times. What this context called a factory.

**Stack Height**:
How many copies of a blueprint are chained vertically. Inputs and outputs scale linearly.

**Flagged Factory**:
A placed blueprint that became unbalanced, or whose stack no longer fits, after a blueprint edit. It keeps working with its last balanced inputs and outputs (BR-F6, BR-F7).

**Max Stack Height**:
The highest stack whose total input and output rates still fit the highest belt or pipe capacity (Mk.6 belt, Mk.2 pipe).

**Resource Supply**:
A raw resource source with a rate: miners, a train, a drone.

**Supply Line**:
One belt or pipe carrying one item: a source at the start, then an ordered sequence of taps and injections. An arrangement can route every item as supply lines past the factories, leg by leg (BR-O2).

**Source** (of a supply line):
What feeds a supply line: a resource supply, a factory output, or the overflow of another line.

**Tap**:
A consumer taking its demand of a line's item at a point along the line: a factory or a dimensional depot uploader.

**Dimensional Depot Uploader**:
Uploads items to the dimensional depot, for use as building material. A tap with its upload rate as its demand.

**AWESOME Sink**:
Destroys items for coupons. Required at the end of every belt line carrying a non-raw item (BR-S16).

**Injection**:
A second source merged into a belt line with a priority merger. Fluid lines have none (BR-O2).

**Priority Merger**:
Takes the line's leftover as *primary* first, then tops up from the injected *secondary* source until the belt is full.

**Smart Splitter** (before a priority merger):
Sends the merger what it takes and the rest on as **overflow**, to top up another line, start one, or feed the factory where it stands (BR-O2, BR-S5).

**Section**:
A run of consecutive taps between two injections, or the line's start or end. Its taps have no priority: a shortage is shared proportionally.

**Segment**:
The stretch of belt between two consecutive points, with one flow.

**Remaining**:
What's still on the belt after a point. What remains after the last point is there for future factories.

**Unallocated Leftover**:
Raw resource flow left at the end of a belt line, waiting to be routed as the primary input of the next factory (BR-S15).

**Overflow**:
The part of an injected source that doesn't fit through the merger. It can be split off as the source of a new supply line.

**Unused Supply** (of a fluid line):
Flow left on a fluid line after its last tap: wasted, not kept for later.

**Underclock Advice**:
The clock speed the source of a fluid line should run at so supply matches demand, rounded up.

**Stranded Capacity**:
Overflow that isn't routed anywhere: supply that's there but can't be used.

**Line Analysis**:
The segment-by-segment result for a supply line: flow, remaining, deficits, overflow and stranded capacity.

**Consumer Link**:
A record that one placed blueprint consumes part of another's main product or byproduct.

## The 3D views

**3D Stage**:
Where a 3D view draws, the area's or an arrangement's belt floor: its scene, the camera turned by dragging, presses and framing. Each view puts in it what it draws (step 124).
_Avoid_: scene for the stage (the scene is three.js's, inside it); canvas

**Press**:
A pointer pressed and let go on a 3D view within 4 pixels of where it was pressed: a click with a mouse, a tap with a finger. Moved further, it turns the view instead. The UI says *click* or *tap*, as the player does it.
_Avoid_: tap in code and docs (a **Tap** is a consumer on a line)

**Layer** (3D view):
What an area's 3D view draws beside its buildings and belts, one per subject: the rails, the vehicle paths with the vehicles, the pipe risks. Each says what can be pressed, what a piece's text is, what is lit and what its card tells; the buildings and belts are not a layer (step 2026-12-23 one layer module).

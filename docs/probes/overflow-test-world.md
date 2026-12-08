# Pipe Test World.sav, saved 2026-12-08 13:50 UTC

## OF 0

Network of 4 pieces, 1 feeding ends, 2 taking ends.
- junction at -14.4 m:
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.02 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; from WaterPump  at 100 %, end NaN m, out: empty
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.02 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³

## OF 13

Network of 5 pieces, 1 feeding ends, 2 taking ends.
- junction at -14.4 m:
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.02 m³; from WaterPump  at 100 %, end NaN m, out: empty
  - branch: top -1.4 m (13.0 above the junction), 2 pieces, holding 0.04 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -1.4 m, in: OreCopper 0.1 m³, Water 0 m³
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
- design risk: FeedPipeBelowTheInput on PipelineMK2 (dips below the input 13 m)

## OF 2

Network of 5 pieces, 1 feeding ends, 2 taking ends.
- junction at -14.4 m:
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.02 m³; from WaterPump  at 100 %, end NaN m, out: empty
  - branch: top -12.4 m (2.0 above the junction), 2 pieces, holding 0.04 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -12.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
- design risk: FeedPipeBelowTheInput on PipelineMK2 (dips below the input 2 m)

## OF 4

Network of 5 pieces, 1 feeding ends, 2 taking ends.
- junction at -14.4 m:
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.02 m³; from WaterPump  at 100 %, end NaN m, out: empty
  - branch: top -10.4 m (4.0 above the junction), 2 pieces, holding 0.04 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -10.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
- design risk: FeedPipeBelowTheInput on PipelineMK2 (dips below the input 4 m)

## OF 8

Network of 5 pieces, 1 feeding ends, 2 taking ends.
- junction at -14.4 m:
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; from WaterPump  at 100 %, end NaN m, out: empty
  - branch: top -6.4 m (8.0 above the junction), 2 pieces, holding 0.04 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -6.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
- design risk: FeedPipeBelowTheInput on PipelineMK2 (dips below the input 8 m)

---

# Second reading: the rebuilt builds (save of 16:14 local)

Supply now short: the extractor at 12.5 % (15 m³/min against 20) for the OF builds, at 20.83 % (25 against 30) for VOP.

- **OF 0** (flat): both refineries full. No heap, so no priority expected; whether even sharing has had time to drain the buffers is not checked.
- **OF 2**: unchanged, the branch still ends 2 m up (a riser, no way back down). Both full; rule 30 still flags it.
- **OF 4, OF 8, OF 13**: the branch climbs over the heap and comes back down to the junction height. The refinery past the heap has an empty water buffer, the one at the junction is full. No design risk any more.
- **VOP**: three tiers off one supply: the refinery at the junction full, the one past the 8 m heap empty, the one past the 16 m heap (with a pump on it) empty.

An empty buffer means the refinery takes less than it needs, not that it gets nothing: on OF 4/8/13 about 5 m³/min is left after the first refinery. Productivity in the game tells the two apart.

# Pipe Test World.sav, saved 2026-12-08 15:14 UTC

## OF 0

Network of 4 pieces, 1 feeding ends, 2 taking ends.
- junction at -14.4 m:
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.02 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; from WaterPump  at 12.5 %, end NaN m, out: empty
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.02 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³

## OF 13

Network of 7 pieces, 1 feeding ends, 2 taking ends.
- junction at -14.4 m:
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.02 m³; from WaterPump  at 12.5 %, end NaN m, out: empty
  - branch: top -1.4 m (13.0 above the junction), 4 pieces, holding 0.04 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0 m³
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³

## OF 2

Network of 5 pieces, 1 feeding ends, 2 taking ends.
- junction at -14.4 m:
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.02 m³; from WaterPump  at 12.5 %, end NaN m, out: empty
  - branch: top -12.4 m (2.0 above the junction), 2 pieces, holding 0.03 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -12.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
- design risk: FeedPipeBelowTheInput on PipelineMK2 (dips below the input 2 m)

## OF 4

Network of 7 pieces, 1 feeding ends, 2 taking ends.
- junction at -14.4 m:
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; from WaterPump  at 12.5 %, end NaN m, out: empty
  - branch: top -10.4 m (4.0 above the junction), 4 pieces, holding 0.01 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0 m³
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³

## OF 8

Network of 9 pieces, 1 feeding ends, 2 taking ends.
- junction at -14.4 m:
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; from WaterPump  at 12.5 %, end NaN m, out: empty
  - branch: top -6.4 m (8.0 above the junction), 6 pieces, holding 0.03 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0 m³
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³

## VOP

Network of 14 pieces, 1 feeding ends, 3 taking ends.
- junction at -14.4 m:
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; from WaterPump  at 20.83 %, end NaN m, out: empty
  - branch: top 1.6 m (16.0 above the junction), 11 pieces (1 junction, 1 pump), holding 0.07 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0 m³
  - branch: top -14.4 m (0.0 above the junction), 1 pieces, holding 0.01 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³
- junction at -14.4 m:
  - branch: top 1.6 m (16.0 above the junction), 6 pieces (1 pump), holding 0.04 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0 m³
  - branch: top -6.4 m (8.0 above the junction), 3 pieces, holding 0 m³; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0 m³
  - branch: top -14.4 m (0.0 above the junction), 4 pieces (1 junction), holding 0.04 m³; from WaterPump  at 20.83 %, end NaN m, out: empty; to OilRefinery Alternate_PureCopperIngot at 100 %, end -14.4 m, in: OreCopper 0.1 m³, Water 0.05 m³

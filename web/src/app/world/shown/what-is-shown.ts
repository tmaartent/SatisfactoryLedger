import { computed, linkedSignal, signal, Signal } from '@angular/core';

import { FactoryTrace } from '../../api/models/factory-trace';
import { Position } from '../../shared/display';

export interface StandingBuilding {
  readonly id: string;
  readonly position: Position;
  readonly top: number;
}

export interface HeightRange {
  readonly from: number;
  readonly to: number;
}

export interface Heights {
  readonly lowest: number;
  readonly highest: number;
}

export interface Shown {
  readonly ranges: readonly HeightRange[];
  building(building: Pick<StandingBuilding, 'id' | 'position'>): boolean;
  slab(slab: { slab: number | null; top: number | null }): 'whole' | 'cut' | 'hidden';
  line(heights: Heights): boolean;
  at(height: number): boolean;
}

export interface HeightSlider {
  readonly low: number;
  readonly high: number;
  readonly at: number;
}

export interface Stop {
  readonly name: string;
  readonly label: string;
  readonly metres: number;
  readonly shown: boolean;
  readonly canHide: boolean;
}

type StopName = Pick<Stop, 'name'>;

export interface LiftPanelChoice {
  readonly stops: Signal<readonly Stop[]>;
  showOnly(stop: StopName): void;
  showBetween(one: StopName, other: StopName): void;
  add(stop: StopName): void;
  hide(stop: StopName): void;
  showAll(): void;
}

export interface WhatIsShown extends LiftPanelChoice {
  readonly drawn: Signal<Shown>;
  readonly lit: Signal<Shown>;
  readonly slider: Signal<HeightSlider | null>;
  cutAt(metres: number): void;
}

export type FactoryWithFloors = Pick<FactoryTrace, 'floors' | 'roof'>;

export interface WhatIsShownView {
  buildings: () => readonly StandingBuilding[];
  factory: () => FactoryWithFloors | undefined;
  undersideOf: (slab: number) => number | undefined;
}

export interface ShownFromAbove {
  building(building: Pick<StandingBuilding, 'id' | 'position'>): boolean;
  slab(slab: { slab: number | null; top: number }): boolean;
  partsOf(
    line: string,
    points: () => readonly Position[],
  ): 'whole' | readonly (readonly Position[])[];
}

export type FactoryFromAbove = FactoryWithFloors &
  Pick<FactoryTrace, 'ownLogistics' | 'slabs'> & { machines: readonly { id: string }[] };

export interface WhatIsShownFromAbove extends LiftPanelChoice {
  readonly fromAbove: Signal<ShownFromAbove>;
}

interface PlacedStop {
  readonly name: string;
  readonly label: string;
  readonly isRoof: boolean;
  readonly height: number;
  readonly slabs: readonly number[];
  readonly buildings: readonly string[];
}

const SameHeightCentimetres = 5;

const everyHeight: HeightRange = { from: -Infinity, to: Infinity };

export const everything: Shown = {
  ranges: [everyHeight],
  building: () => true,
  slab: () => 'whole',
  line: () => true,
  at: () => true,
};

export const everythingFromAbove: ShownFromAbove = {
  building: () => true,
  slab: () => true,
  partsOf: () => 'whole',
};

export function whatIsShown(view: WhatIsShownView): WhatIsShown {
  const limit = signal<number | null>(null);
  const heights = computed(() => {
    const feet = view.buildings().map(({ position }) => position.z / 100);
    return feet.length
      ? { low: Math.floor(Math.min(...feet)), high: Math.ceil(Math.max(...feet)) }
      : { low: 0, high: 0 };
  });
  const allStops = computed(() => stopsOf(view.factory()));
  const chosen = linkedSignal<readonly PlacedStop[], ReadonlySet<string> | null>({
    source: allStops,
    computation: () => null,
  });
  const shownNames = computed(() => chosen() ?? new Set(allStops().map(({ name }) => name)));
  const show = (stops: readonly PlacedStop[]) => chosen.set(new Set(stops.map(({ name }) => name)));
  const canHide = ({ name, isRoof }: PlacedStop) => {
    const others = allStops().filter((one) => one.name !== name && shownNames().has(one.name));
    return shownNames().has(name) && others.some((one) => isRoof || !one.isRoof);
  };
  const between = (one: StopName, other: StopName) => {
    const [from, to] = [one, other]
      .map(({ name }) => allStops().findIndex((stop) => stop.name === name))
      .sort((a, b) => a - b);
    return allStops().slice(from, to + 1);
  };
  const lit = computed(() => {
    const names = shownNames();
    return names.size < allStops().length
      ? onStops(allStops(), names, view.undersideOf)
      : everything;
  });
  return {
    drawn: computed(() => {
      const metres = limit();
      return allStops().length > 0 || metres === null
        ? lit()
        : upTo(metres * 100, view.buildings());
    }),
    lit,
    slider: computed(() => {
      const { low, high } = heights();
      return allStops().length === 0 && high > low ? { low, high, at: limit() ?? high } : null;
    }),
    cutAt: (metres) => limit.set(metres === heights().high ? null : metres),
    stops: computed(() =>
      allStops().map((stop) => ({
        name: stop.name,
        label: stop.label,
        metres: Math.round(stop.height / 100),
        shown: shownNames().has(stop.name),
        canHide: canHide(stop),
      })),
    ),
    showOnly: (stop) => show(between(stop, stop)),
    showBetween: (one, other) => show(between(one, other)),
    add: (stop) => {
      const added = withUpTo(allStops(), shownNames(), stop.name);
      chosen.set(new Set([...shownNames(), ...added]));
    },
    hide: (stop) =>
      show(
        allStops().filter(
          (one) => shownNames().has(one.name) && !(one.name === stop.name && canHide(one)),
        ),
      ),
    showAll: () => chosen.set(null),
  };
}

export function whatIsShownFromAbove({
  factory,
  undersideOf,
}: {
  factory: () => FactoryFromAbove | undefined;
  undersideOf: WhatIsShownView['undersideOf'];
}): WhatIsShownFromAbove {
  const choice = whatIsShown({ factory, undersideOf, buildings: () => [] });
  return {
    ...choice,
    fromAbove: computed(() => {
      const [its, shown] = [factory(), choice.lit()];
      return its && shown !== everything ? hidingOnly(its, shown) : everythingFromAbove;
    }),
  };
}

function hidingOnly(factory: FactoryFromAbove, shown: Shown): ShownFromAbove {
  const slabs = new Set(factory.slabs);
  const pieces = new Set([...factory.machines.map(({ id }) => id), ...factory.ownLogistics]);
  return {
    building: (building) => !pieces.has(building.id) || shown.building(building),
    slab: ({ slab, top }) =>
      slab === null || !slabs.has(slab) || shown.slab({ slab, top }) !== 'hidden',
    partsOf: (line, points) => {
      if (!pieces.has(line)) return 'whole';
      const along = points();
      return shown.ranges.flatMap((range) => partsWithin(range, along));
    },
  };
}

function partsWithin({ from, to }: HeightRange, points: readonly Position[]): Position[][] {
  const parts: Position[][] = [];
  for (const [index, end] of points.entries()) {
    const start = points[index - 1];
    if (!start) continue;
    const rise = end.z - start.z;
    const isFlat = rise === 0;
    if (isFlat && (start.z < from || start.z > to)) continue;
    const crossings = isFlat ? [0, 1] : [(from - start.z) / rise, (to - start.z) / rise];
    const [enters, leaves] = [
      Math.max(0, Math.min(...crossings)),
      Math.min(1, Math.max(...crossings)),
    ];
    if (enters >= leaves) continue;
    const open = parts.at(-1);
    if (enters === 0 && open?.at(-1) === start) open.push(between(start, end, leaves));
    else parts.push([between(start, end, enters), between(start, end, leaves)]);
  }
  return parts;
}

function between(start: Position, end: Position, part: number): Position {
  if (part === 0) return start;
  if (part === 1) return end;
  const at = (axis: 'x' | 'y' | 'z') => start[axis] + part * (end[axis] - start[axis]);
  return { x: at('x'), y: at('y'), z: at('z') };
}

function stopsOf(factory: FactoryWithFloors | undefined): PlacedStop[] {
  if (!factory || factory.floors.length === 0) return [];
  return [
    ...factory.floors.map((floor) => ({
      ...floor,
      name: `${floor.number}`,
      label: `Floor ${floor.number}`,
      isRoof: false,
    })),
    ...(factory.roof
      ? [{ ...factory.roof, name: 'Roof', label: 'Roof', isRoof: true, buildings: [] }]
      : []),
  ];
}

function withUpTo(
  stops: readonly PlacedStop[],
  shown: ReadonlySet<string>,
  name: string,
): string[] {
  const index = stops.findIndex((stop) => stop.name === name);
  if (stops[index].isRoof) return [name];
  const floors = stops.flatMap((one, at) => (shown.has(one.name) && !one.isRoof ? at : []));
  const below = floors.filter((at) => at < index);
  const above = floors.filter((at) => at > index);
  if (floors.length === 0 || (below.length > 0 && above.length > 0)) return [name];
  const joining = below.length > 0 ? [Math.max(...below), index] : [index, Math.min(...above)];
  return stops.slice(joining[0], joining[1] + 1).map((one) => one.name);
}

function upTo(limit: number, buildings: readonly StandingBuilding[]): Shown {
  const at = (height: number) => height <= limit;
  const building: Shown['building'] = ({ position }) => at(position.z);
  const highestTop = Math.max(...buildings.filter(building).map(({ top }) => top));
  return {
    ranges: [{ from: -Infinity, to: highestTop === -Infinity ? limit : highestTop }],
    building,
    slab: () => 'cut',
    line: ({ lowest }) => at(lowest),
    at,
  };
}

function onStops(
  stops: readonly PlacedStop[],
  names: ReadonlySet<string>,
  undersideOf: WhatIsShownView['undersideOf'],
): Shown {
  const ofBuilding = new Map(stops.flatMap((one) => one.buildings.map((id) => [id, one])));
  const ofSlab = new Map(stops.flatMap((one) => one.slabs.map((slab) => [slab, one])));
  const byHeight = (height: number) =>
    stops.filter((one) => one.height <= height + SameHeightCentimetres).at(-1) ?? stops[0];
  const isShown = ({ name }: PlacedStop) => names.has(name);
  const ranges = rangesOf(stops, isShown, undersideOf);
  return {
    ranges,
    building: ({ id, position }) => isShown(ofBuilding.get(id) ?? byHeight(position.z)),
    slab: ({ slab, top }) => {
      if (slab === null || top === null) return 'cut';
      return isShown(ofSlab.get(slab) ?? byHeight(top)) ? 'whole' : 'hidden';
    },
    line: ({ lowest, highest }) => ranges.some(({ from, to }) => from <= highest && lowest <= to),
    at: (height) => isShown(byHeight(height)),
  };
}

function rangesOf(
  stops: readonly PlacedStop[],
  isShown: (stop: PlacedStop) => boolean,
  undersideOf: WhatIsShownView['undersideOf'],
): HeightRange[] {
  const edges = stops.map(({ height, slabs }, index) =>
    index === 0 ? -Infinity : undersideOfTheFloor(height, slabs, undersideOf),
  );
  const ranges: HeightRange[] = [];
  for (const [index, stop] of stops.entries()) {
    if (!isShown(stop)) continue;
    const [from, to] = [edges[index], edges[index + 1] ?? Infinity];
    const below = ranges.at(-1);
    if (below?.to === from) ranges[ranges.length - 1] = { from: below.from, to };
    else ranges.push({ from, to });
  }
  return ranges;
}

function undersideOfTheFloor(
  height: number,
  slabs: readonly number[],
  undersideOf: WhatIsShownView['undersideOf'],
): number {
  const undersides = slabs.flatMap((slab) => undersideOf(slab) ?? []).filter((one) => one < height);
  return undersides.length > 0 ? Math.max(...undersides) : height;
}

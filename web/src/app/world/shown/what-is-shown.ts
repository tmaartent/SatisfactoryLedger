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

export interface Shown {
  readonly ranges: readonly HeightRange[];
  building(building: Pick<StandingBuilding, 'id' | 'position'>): boolean;
  slab(slab: { slab: number | null; top: number | null }): 'whole' | 'cut' | 'hidden';
  line(lowest: number): boolean;
  at(height: number): boolean;
}

export interface HeightSlider {
  readonly low: number;
  readonly high: number;
  readonly at: number;
}

export interface LiftStop {
  readonly name: string;
  readonly label: string;
  readonly metres: number;
  readonly shown: boolean;
}

export interface Lift {
  readonly stops: Signal<readonly LiftStop[]>;
  showOnly(stop: Pick<LiftStop, 'name'>): void;
  showAll(): void;
}

export interface WhatIsShown extends Lift {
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

interface Storey {
  readonly name: string;
  readonly label: string;
  readonly height: number;
  readonly slabs: readonly number[];
  readonly buildings: readonly string[];
}

const SameHeight = 5;

const everyHeight: HeightRange = { from: -Infinity, to: Infinity };

export const everything: Shown = {
  ranges: [everyHeight],
  building: () => true,
  slab: () => 'whole',
  line: () => true,
  at: () => true,
};

export function whatIsShown(view: WhatIsShownView): WhatIsShown {
  const limit = signal<number | null>(null);
  const heights = computed(() => {
    const feet = view.buildings().map(({ position }) => position.z / 100);
    return feet.length
      ? { low: Math.floor(Math.min(...feet)), high: Math.ceil(Math.max(...feet)) }
      : { low: 0, high: 0 };
  });
  const storeys = computed(() => storeysOf(view.factory()));
  const chosen = linkedSignal<readonly Storey[], ReadonlySet<string> | null>({
    source: storeys,
    computation: () => null,
  });
  const lit = computed(() => {
    const names = chosen();
    return names ? onStoreys(storeys(), names, view.undersideOf) : everything;
  });
  return {
    drawn: computed(() => {
      const metres = limit();
      return storeys().length > 0 || metres === null ? lit() : upTo(metres * 100, view.buildings());
    }),
    lit,
    slider: computed(() => {
      const { low, high } = heights();
      return storeys().length === 0 && high > low ? { low, high, at: limit() ?? high } : null;
    }),
    cutAt: (metres) => limit.set(metres === heights().high ? null : metres),
    stops: computed(() =>
      storeys().map(({ name, label, height }) => ({
        name,
        label,
        metres: Math.round(height / 100),
        shown: chosen()?.has(name) ?? true,
      })),
    ),
    showOnly: ({ name }) => chosen.set(new Set([name])),
    showAll: () => chosen.set(null),
  };
}

function storeysOf(factory: FactoryWithFloors | undefined): Storey[] {
  if (!factory || factory.floors.length === 0) return [];
  return [
    ...factory.floors.map((floor) => ({
      ...floor,
      name: `${floor.number}`,
      label: `Floor ${floor.number}`,
    })),
    ...(factory.roof ? [{ ...factory.roof, name: 'Roof', label: 'Roof', buildings: [] }] : []),
  ];
}

function upTo(limit: number, buildings: readonly StandingBuilding[]): Shown {
  const at = (height: number) => height <= limit;
  const building: Shown['building'] = ({ position }) => at(position.z);
  const highestTop = Math.max(...buildings.filter(building).map(({ top }) => top));
  return {
    ranges: [{ from: -Infinity, to: highestTop === -Infinity ? limit : highestTop }],
    building,
    slab: () => 'cut',
    line: at,
    at,
  };
}

function onStoreys(
  storeys: readonly Storey[],
  names: ReadonlySet<string>,
  undersideOf: WhatIsShownView['undersideOf'],
): Shown {
  const ofBuilding = new Map(storeys.flatMap((one) => one.buildings.map((id) => [id, one])));
  const ofSlab = new Map(storeys.flatMap((one) => one.slabs.map((slab) => [slab, one])));
  const byHeight = (height: number) =>
    storeys.filter((one) => one.height <= height + SameHeight).at(-1) ?? storeys[0];
  const isShown = ({ name }: Storey) => names.has(name);
  return {
    ranges: rangesOf(storeys, isShown, undersideOf),
    building: ({ id, position }) => isShown(ofBuilding.get(id) ?? byHeight(position.z)),
    slab: ({ slab, top }) => {
      if (slab === null || top === null) return 'cut';
      return isShown(ofSlab.get(slab) ?? byHeight(top)) ? 'whole' : 'hidden';
    },
    line: () => true,
    at: (height) => isShown(byHeight(height)),
  };
}

function rangesOf(
  storeys: readonly Storey[],
  isShown: (storey: Storey) => boolean,
  undersideOf: WhatIsShownView['undersideOf'],
): HeightRange[] {
  const edges = storeys.map(({ height, slabs }, index) =>
    index === 0 ? -Infinity : undersideOfTheFloor(height, slabs, undersideOf),
  );
  const ranges: HeightRange[] = [];
  for (const [index, storey] of storeys.entries()) {
    if (!isShown(storey)) continue;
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

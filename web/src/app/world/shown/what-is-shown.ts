import { computed, signal, Signal } from '@angular/core';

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
  line(lowest: number): boolean;
}

export interface HeightSlider {
  readonly low: number;
  readonly high: number;
  readonly at: number;
}

export interface WhatIsShown {
  readonly drawn: Signal<Shown>;
  readonly slider: Signal<HeightSlider | null>;
  cutAt(metres: number): void;
}

export interface WhatIsShownView {
  buildings: () => readonly StandingBuilding[];
}

export const everything: Shown = {
  ranges: [{ from: -Infinity, to: Infinity }],
  building: () => true,
  line: () => true,
};

export function whatIsShown(view: WhatIsShownView): WhatIsShown {
  const limit = signal<number | null>(null);
  const heights = computed(() => {
    const feet = view.buildings().map(({ position }) => position.z / 100);
    return feet.length
      ? { low: Math.floor(Math.min(...feet)), high: Math.ceil(Math.max(...feet)) }
      : { low: 0, high: 0 };
  });
  return {
    drawn: computed(() => {
      const metres = limit();
      return metres === null ? everything : upTo(metres * 100, view.buildings());
    }),
    slider: computed(() => {
      const { low, high } = heights();
      return high > low ? { low, high, at: limit() ?? high } : null;
    }),
    cutAt: (metres) => limit.set(metres === heights().high ? null : metres),
  };
}

function upTo(limit: number, buildings: readonly StandingBuilding[]): Shown {
  const building: Shown['building'] = ({ position }) => position.z <= limit;
  const highestTop = Math.max(...buildings.filter(building).map(({ top }) => top));
  return {
    ranges: [{ from: -Infinity, to: highestTop === -Infinity ? limit : highestTop }],
    building,
    line: (lowest) => lowest <= limit,
  };
}

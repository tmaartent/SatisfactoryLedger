import { effect, signal } from '@angular/core';
import * as L from 'leaflet';

import { MapView, ViewAsked } from './map-view';

export interface DrawnOnTheMap {
  readonly add?: (map: L.Map) => void;
  readonly draws: readonly ((map: L.Map) => void)[];
  readonly moves?: {
    readonly view: Pick<MapView, 'highlight'>;
    readonly litRisk?: () => ViewAsked | null;
    readonly chosen?: () => ViewAsked | null;
  };
  readonly choosesAnArea?: () => boolean;
}

export interface LayerOnTheMap {
  attach(map: L.Map): void;
  click(choose: () => void): void;
}

export function layerOnTheMap({
  add,
  draws,
  moves,
  choosesAnArea = () => false,
}: DrawnOnTheMap): LayerOnTheMap {
  const map = signal<L.Map | undefined>(undefined);
  const clicks = signal(0);
  for (const draw of draws)
    effect(() => {
      const attached = map();
      if (attached) draw(attached);
    });

  if (moves) {
    const { view, litRisk, chosen } = moves;
    const moveTo = (asked: ViewAsked | null | undefined) => {
      if (asked) view.highlight(asked);
    };
    effect(() => {
      if (map()) moveTo(litRisk?.());
    });
    effect(() => {
      clicks();
      moveTo(chosen?.());
    });
  }

  return {
    attach: (attached) => {
      add?.(attached);
      map.set(attached);
    },
    click: (choose) => {
      if (choosesAnArea()) return;
      choose();
      clicks.update((count) => count + 1);
    },
  };
}

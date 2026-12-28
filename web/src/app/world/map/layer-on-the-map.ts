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
}

export interface LayerOnTheMap {
  attach(map: L.Map): void;
  click(choose: () => void): void;
}

const WorksWhileClicksAreIgnored = '.leaflet-control-container, .leaflet-popup-close-button';

export function ignoreClicksOn(map: L.Map, choosesAnArea: () => boolean): void {
  const beforeAnyLayerHearsIt = { capture: true };
  const ignore = (event: Event) => {
    const { target } = event;
    if (!choosesAnArea()) return;
    if (target instanceof Element && target.closest(WorksWhileClicksAreIgnored)) return;
    event.stopPropagation();
    event.preventDefault();
  };
  const container = map.getContainer();
  container.addEventListener('click', ignore, beforeAnyLayerHearsIt);
  container.addEventListener(
    'keypress',
    (event) => {
      if (event.key === 'Enter') ignore(event);
    },
    beforeAnyLayerHearsIt,
  );
}

export function layerOnTheMap({ add, draws, moves }: DrawnOnTheMap): LayerOnTheMap {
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
      choose();
      clicks.update((count) => count + 1);
    },
  };
}

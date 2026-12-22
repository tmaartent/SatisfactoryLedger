import { computed, effect, Signal, signal, untracked, WritableSignal } from '@angular/core';
import * as L from 'leaflet';

import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { PathLooks, pathLooks } from './path-looks';
import { VehiclePathFacts, vehiclePathFacts } from './vehicle-path-facts';
import { VehiclePathLayer } from './vehicle-path-layer';

export interface VehiclesOnTheMap {
  readonly holdsPaths: Signal<boolean>;
  readonly shown: WritableSignal<boolean>;
  readonly looks: Signal<PathLooks>;
  readonly picked: Signal<VehiclePathFacts | null>;
  letGo(): void;
  attach(map: L.Map): void;
}

export function vehiclesOnTheMap(
  shapes: () => readonly MapVehiclePath[] | undefined,
  showInfo: () => void,
): VehiclesOnTheMap {
  const paths = computed(() => shapes() ?? []);
  const looks = computed(() => pathLooks(paths()));
  const shown = signal(true);
  const pickedId = signal<string | null>(null);
  const layer = new VehiclePathLayer((id) => {
    pickedId.set(id);
    if (id) showInfo();
  });
  const picked = computed(() => {
    const id = pickedId();
    const path = shown() ? paths().find((candidate) => candidate.id === id) : undefined;
    return path ? vehiclePathFacts(path, looks()) : null;
  });
  const draw = () => layer.draw(paths(), looks(), shown(), picked()?.id ?? null);
  effect(draw);

  return {
    holdsPaths: computed(() => paths().length > 0),
    shown,
    looks,
    picked,
    letGo: () => pickedId.set(null),
    attach: (map) => {
      layer.attach(map);
      untracked(draw);
    },
  };
}

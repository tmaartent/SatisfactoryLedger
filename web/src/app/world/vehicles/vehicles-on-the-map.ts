import { computed, effect, Signal, signal, untracked, WritableSignal } from '@angular/core';
import * as L from 'leaflet';

import { WorldMapResponse } from '../../api/models/world-map-response';
import { PathLooks, pathLooks } from './path-looks';
import {
  TruckStationFacts,
  truckStationFacts,
  VehiclePathFacts,
  vehiclePathFacts,
} from './vehicle-path-facts';
import { VehiclePathLayer } from './vehicle-path-layer';

export type VehicleShapes = Pick<WorldMapResponse, 'vehiclePaths' | 'truckStations'>;

export interface VehiclesOnTheMap {
  readonly holdsPaths: Signal<boolean>;
  readonly shown: WritableSignal<boolean>;
  readonly looks: Signal<PathLooks>;
  readonly picked: Signal<VehiclePathFacts | null>;
  readonly pickedStation: Signal<TruckStationFacts | null>;
  letGo(): void;
  attach(map: L.Map): void;
}

export function vehiclesOnTheMap(
  shapes: () => VehicleShapes | undefined,
  showInfo: () => void,
  itemName: (item: string) => string,
): VehiclesOnTheMap {
  const paths = computed(() => shapes()?.vehiclePaths ?? []);
  const stations = computed(() => shapes()?.truckStations ?? []);
  const looks = computed(() => pathLooks(paths(), stations()));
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
  const pickedStation = computed(() => {
    const id = pickedId();
    const station = shown() ? stations().find((candidate) => candidate.id === id) : undefined;
    return station ? truckStationFacts(station, looks(), itemName) : null;
  });
  const draw = () =>
    layer.draw(paths(), stations(), looks(), shown(), picked()?.id ?? pickedStation()?.id ?? null);
  effect(draw);

  return {
    holdsPaths: computed(() => paths().length > 0 || stations().length > 0),
    shown,
    looks,
    picked,
    pickedStation,
    letGo: () => pickedId.set(null),
    attach: (map) => {
      layer.attach(map);
      untracked(draw);
    },
  };
}

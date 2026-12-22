import {
  computed,
  effect,
  inject,
  resource,
  Signal,
  signal,
  untracked,
  WritableSignal,
} from '@angular/core';
import * as L from 'leaflet';

import { Api } from '../../api/api';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { PathLooks, pathLooks } from './path-looks';
import { VehicleListing, vehicleListing } from './vehicle-listing';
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
  readonly listing: Signal<VehicleListing>;
  readonly offersTab: Signal<boolean>;
  letGo(): void;
  attach(map: L.Map): void;
}

export function vehiclesOnTheMap(
  snapshot: () => { id: string } | undefined,
  shapes: () => VehicleShapes | undefined,
  showInfo: () => void,
  itemName: (item: string) => string,
): VehiclesOnTheMap {
  const api = inject(Api);
  const answer = resource({
    params: snapshot,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getVehicles, params), abortSignal),
  });
  const listing = computed(() => {
    const error = answer.error();
    return vehicleListing(loaded(answer), error ? problemMessage(error) : null);
  });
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

  const holdsPaths = computed(() => paths().length > 0 || stations().length > 0);
  return {
    holdsPaths,
    shown,
    looks,
    picked,
    pickedStation,
    listing,
    offersTab: computed(() => holdsPaths() || ['notRead', 'failed'].includes(listing().state)),
    letGo: () => pickedId.set(null),
    attach: (map) => {
      layer.attach(map);
      untracked(draw);
    },
  };
}

import { computed, effect, Signal, signal, untracked, WritableSignal } from '@angular/core';
import * as L from 'leaflet';

import { WorldMapResponse } from '../../api/models/world-map-response';
import { PathLooks, pathLooks } from './path-looks';
import { VehicleListing } from './vehicle-listing';
import { FitVisible } from '../route-on-the-map';
import { VehicleDetails } from './vehicle-details';
import { PathDesignChoice, pathDesignChoice } from './path-design-choice';
import { vehicleChoice } from './vehicle-choice';
import { VehiclePathLayer } from './vehicle-path-layer';

const PathDesignTab = 'path-design';

export type VehicleShapes = Pick<WorldMapResponse, 'vehiclePaths' | 'truckStations'>;

export interface VehiclesOnTheMap {
  readonly holdsPaths: Signal<boolean>;
  readonly shown: WritableSignal<boolean>;
  readonly looks: Signal<PathLooks>;
  readonly listing: Signal<VehicleListing>;
  readonly offersTab: Signal<boolean>;
  readonly chosen: WritableSignal<string | null>;
  readonly details: Signal<VehicleDetails | null>;
  readonly design: PathDesignChoice;
  attach(map: L.Map): void;
}

export function vehiclesOnTheMap(
  snapshot: () => { id: string } | undefined,
  shapes: () => VehicleShapes | undefined,
  openTab: () => string | undefined,
  itemName: (item: string) => string,
  fitVisible: FitVisible,
): VehiclesOnTheMap {
  const paths = computed(() => shapes()?.vehiclePaths ?? []);
  const stations = computed(() => shapes()?.truckStations ?? []);
  const looks = computed(() => pathLooks(paths(), stations()));
  const shown = signal(true);
  const layer = new VehiclePathLayer(itemName);
  const { listing, chosen, route, details } = vehicleChoice({ snapshot, stations, itemName });
  const design = pathDesignChoice(snapshot);
  const showsDesign = computed(() => openTab() === PathDesignTab);
  const draw = () => layer.draw(paths(), stations(), looks(), shown(), route());
  const drawRisks = () =>
    layer.drawRisks(showsDesign() ? design.shown() : [], (risk) => design.picked.set(risk));
  const highlight = () => {
    const bounds = layer.highlight(paths(), showsDesign() ? design.picked() : null);
    if (bounds) fitVisible(bounds, 48, 1);
  };
  effect(draw);
  effect(drawRisks);
  effect(highlight);
  effect(() => {
    const bounds = layer.routeBounds(untracked(paths), route());
    if (bounds) fitVisible(bounds, 48, 1);
  });

  const holdsPaths = computed(() => paths().length > 0 || stations().length > 0);
  return {
    holdsPaths,
    shown,
    looks,
    listing,
    offersTab: computed(() => holdsPaths() || ['notRead', 'failed'].includes(listing().state)),
    chosen,
    details,
    design,
    attach: (map) => {
      layer.attach(map);
      untracked(() => {
        draw();
        drawRisks();
        highlight();
      });
    },
  };
}

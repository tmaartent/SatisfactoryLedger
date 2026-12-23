import { computed, effect, Signal, signal, untracked, WritableSignal } from '@angular/core';
import * as L from 'leaflet';

import { WorldMapResponse } from '../../api/models/world-map-response';
import { PathLooks, pathLooks } from './path-looks';
import { FitVisible } from '../route-on-the-map';
import { PathDesignChoice, pathDesignChoice, PathDesignTabKey } from './path-design-choice';
import { VehicleChoice, vehicleChoice, VehiclesTabKey } from './vehicle-choice';
import { VehiclePathLayer } from './vehicle-path-layer';

export type VehicleShapes = Pick<WorldMapResponse, 'vehiclePaths' | 'truckStations'>;

export interface VehiclesOnTheMap {
  readonly holdsPaths: Signal<boolean>;
  readonly shown: WritableSignal<boolean>;
  readonly looks: Signal<PathLooks>;
  readonly offersTab: Signal<boolean>;
  readonly choice: VehicleChoice;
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
  const choice = vehicleChoice({ snapshot, stations, itemName });
  const design = pathDesignChoice({ snapshot });
  const showsDesign = computed(() => openTab() === PathDesignTabKey);
  const riskOfTheVehicle = computed(() =>
    openTab() === VehiclesTabKey ? choice.riskFacts() : null,
  );
  const draw = () =>
    layer.draw(paths(), stations(), looks(), shown(), {
      chosen: choice.route(),
      atRisk: riskOfTheVehicle()?.vehicles ?? [],
    });
  const drawRisks = () =>
    layer.drawRisks(showsDesign() ? design.shown() : [], (risk) => design.picked.set(risk));
  const vehicleRisk = computed(() => riskOfTheVehicle()?.risk);
  const highlight = () => {
    const risk = vehicleRisk();
    const place = showsDesign() ? design.picked() : risk && { paths: [], position: risk.position };
    const bounds = layer.highlight(paths(), place ?? null);
    if (bounds) fitVisible(bounds, 48, 1);
  };
  effect(draw);
  effect(drawRisks);
  effect(highlight);
  const routedVehicle = computed(() => choice.route() && choice.chosen());
  effect(() => {
    if (!routedVehicle()) return;
    const bounds = layer.routeBounds(untracked(paths), untracked(choice.route));
    if (bounds) fitVisible(bounds, 48, 1);
  });

  const holdsPaths = computed(() => paths().length > 0 || stations().length > 0);
  return {
    holdsPaths,
    shown,
    looks,
    offersTab: computed(
      () => holdsPaths() || ['notRead', 'failed'].includes(choice.listing().state),
    ),
    choice,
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

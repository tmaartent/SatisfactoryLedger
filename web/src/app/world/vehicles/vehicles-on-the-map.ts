import { computed, effect, Signal, signal, untracked, WritableSignal } from '@angular/core';
import * as L from 'leaflet';

import { WorldMapResponse } from '../../api/models/world-map-response';
import { PathLooks, pathLooks } from './path-looks';
import { FitVisible } from '../route-on-the-map';
import { PathDesignChoice, pathDesignChoice, PathDesignTabKey } from './path-design-choice';
import { VehicleChoice, vehicleChoice, VehiclesTabKey } from './vehicle-choice';
import { VehicleMarkers, vehiclesWhereTheyStood } from './vehicle-markers';
import { vehiclePathFacts } from './vehicle-path-facts';
import { ClickedPath, VehiclePathLayer } from './vehicle-path-layer';
import { PathInThePopup, VehiclePathPopup } from './vehicle-path-popup';

const sameContent = (before: unknown, now: unknown): boolean =>
  JSON.stringify(before) === JSON.stringify(now);

export type VehicleShapes = Pick<
  WorldMapResponse,
  'vehiclePaths' | 'truckStations' | 'vehicles' | 'holdsSavedPlaces'
>;

export interface VehiclesOnTheMap {
  readonly holdsPaths: Signal<boolean>;
  readonly shown: WritableSignal<boolean>;
  readonly looks: Signal<PathLooks>;
  readonly lacksSavedPlaces: Signal<boolean>;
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
  vehicleClicked: () => void,
): VehiclesOnTheMap {
  const paths = computed(() => shapes()?.vehiclePaths ?? []);
  const stations = computed(() => shapes()?.truckStations ?? []);
  const looks = computed(() => pathLooks(paths(), stations()));
  const shown = signal(true);
  const clickedPath = signal<ClickedPath | null>(null);
  const layer = new VehiclePathLayer(itemName, (clicked) => clickedPath.set(clicked));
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
  const select = (vehicle: string) => {
    choice.select(vehicle);
    vehicleClicked();
  };
  const popup = new VehiclePathPopup(
    (vehicle) => {
      clickedPath.set(null);
      select(vehicle);
    },
    () => clickedPath.set(null),
  );
  const inThePopup = computed<PathInThePopup | null>(
    () => {
      const clicked = clickedPath();
      const path = shown() && paths().find(({ id }) => id === clicked?.id);
      return clicked && path
        ? { at: clicked.at, facts: vehiclePathFacts(path), vehicles: choice.vehiclesOver(path.id) }
        : null;
    },
    { equal: sameContent },
  );
  const markers = new VehicleMarkers(select);
  const standing = computed(
    () => {
      const listing = choice.listing();
      return shown() && listing.state === 'ready'
        ? vehiclesWhereTheyStood(shapes()?.vehicles ?? [], stations(), listing.vehicles)
        : [];
    },
    { equal: sameContent },
  );
  const drawVehicles = () => markers.draw(standing());
  effect(draw);
  effect(drawVehicles);
  effect(() => popup.draw(inThePopup()));
  effect(() => markers.standOut(choice.details()?.id ?? null));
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
    lacksSavedPlaces: computed(() => shapes()?.holdsSavedPlaces === false),
    offersTab: computed(
      () => holdsPaths() || ['notRead', 'failed'].includes(choice.listing().state),
    ),
    choice,
    design,
    attach: (map) => {
      markers.attach(map, layer.attach(map));
      popup.attach(map);
      untracked(() => {
        draw();
        drawVehicles();
        drawRisks();
        highlight();
      });
    },
  };
}

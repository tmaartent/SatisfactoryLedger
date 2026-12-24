import { computed, effect, Signal, signal, untracked, WritableSignal } from '@angular/core';
import * as L from 'leaflet';

import { TruckStationFinding } from '../../api/models/truck-station-finding';
import { sameContent } from '../../shared/same-content';
import { PathLooks, pathLooks } from './path-looks';
import { MapView } from '../map/map-view';
import { PathDesignChoice, pathDesignChoice, PathDesignTabKey } from './path-design-choice';
import { VehicleChoice, vehicleChoice, VehicleShapes, VehiclesTabKey } from './vehicle-choice';
import { atAStationOrNot, VehicleMarkers } from './vehicle-markers';
import { vehicleRisks } from './vehicle-risks';
import { vehiclePathFacts } from './vehicle-path-facts';
import { ClickedPath, VehiclePathLayer } from './vehicle-path-layer';
import { PathInThePopup, VehiclePathPopup } from './vehicle-path-popup';

export interface VehiclesOnTheMap {
  readonly holdsPaths: Signal<boolean>;
  readonly offersToggle: Signal<boolean>;
  readonly shown: WritableSignal<boolean>;
  readonly looks: Signal<PathLooks>;
  readonly offersTab: Signal<boolean>;
  readonly choice: VehicleChoice;
  readonly offersDesignTab: Signal<boolean>;
  readonly design: PathDesignChoice;
  attach(map: L.Map): void;
}

export function vehiclesOnTheMap(
  snapshot: () => { id: string } | undefined,
  shapes: () => VehicleShapes | undefined,
  openTab: () => string | undefined,
  itemName: (item: string) => string,
  stationsInTheModel: () => readonly TruckStationFinding[] | undefined,
  view: Pick<MapView, 'highlight'>,
  vehicleClicked: () => void,
  choosesAnArea: () => boolean,
): VehiclesOnTheMap {
  const paths = computed(() => shapes()?.vehiclePaths ?? []);
  const stations = computed(() => shapes()?.truckStations ?? []);
  const looks = computed(() => pathLooks(paths(), stations()));
  const shown = signal(true);
  const clickedPath = signal<ClickedPath | null>(null);
  const layer = new VehiclePathLayer(
    itemName,
    (clicked) => clickedPath.set(clicked),
    choosesAnArea,
  );
  const choice = vehicleChoice({ snapshot, shapes, itemName });
  const design = pathDesignChoice({ snapshot });
  const showsDesign = computed(() => openTab() === PathDesignTabKey);
  const risks = vehicleRisks({ openTab, design, choice });
  const riskOfTheVehicle = computed(() =>
    risks.lit()?.tab === VehiclesTabKey ? choice.riskFacts() : null,
  );
  const draw = () =>
    layer.draw(
      paths(),
      stations(),
      looks(),
      shown(),
      { chosen: choice.route(), atRisk: riskOfTheVehicle()?.vehicles ?? [] },
      stationFindings(),
    );
  const stationFindings = computed(
    () => new Map((stationsInTheModel() ?? []).map((finding) => [finding.id, finding])),
  );
  const drawRisks = () =>
    layer.drawRisks(showsDesign() ? design.shown() : [], (risk) => design.picked.set(risk));
  const highlight = () => {
    const bounds = layer.highlight(paths(), risks.lit()?.place ?? null);
    if (bounds) view.highlight(bounds, 48, 1);
  };
  const selections = signal(0);
  const select = (vehicle: string) => {
    if (choosesAnArea()) return;
    clickedPath.set(null);
    choice.select(vehicle);
    selections.update((count) => count + 1);
    vehicleClicked();
  };
  const popup = new VehiclePathPopup(select, () => clickedPath.set(null));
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
  const standing = computed(() => (shown() ? atAStationOrNot(choice.standing(), stations()) : []), {
    equal: sameContent,
  });
  const drawVehicles = () => markers.draw(standing());
  effect(draw);
  effect(drawVehicles);
  effect(() => popup.draw(inThePopup()));
  effect(() => markers.standOut(choice.details()?.id ?? null));
  effect(drawRisks);
  effect(highlight);
  const routedVehicle = computed(() => choice.route() && choice.chosen());
  effect(() => {
    selections();
    if (!routedVehicle()) return;
    const bounds = layer.routeBounds(untracked(paths), untracked(choice.route));
    if (bounds) view.highlight(bounds, 48, 1);
  });

  const holdsPaths = computed(() => paths().length > 0 || stations().length > 0);
  const offersDesignTab = computed(
    () => holdsPaths() || ['notRead', 'failed'].includes(choice.listing().state),
  );
  return {
    holdsPaths,
    offersToggle: computed(() => holdsPaths() || choice.standing().length > 0),
    shown,
    looks,
    offersTab: computed(() => {
      const listing = choice.listing();
      return offersDesignTab() || (listing.state === 'ready' && listing.vehicles.length > 0);
    }),
    choice,
    offersDesignTab,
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

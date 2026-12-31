import { computed, Signal, signal, untracked, WritableSignal } from '@angular/core';
import * as L from 'leaflet';

import { TruckStationFinding } from '../../api/models/truck-station-finding';
import { sameContent } from '../../shared/same-content';
import { PathLooks, pathLooks } from './path-looks';
import { fadePanes } from '../map/fading';
import { layerOnTheMap } from '../map/layer-on-the-map';
import { Strength } from '../map/layers-by-tab';
import { MapView, ViewAsked } from '../map/map-view';
import { layerToggle } from '../risks/layer-toggle';
import { PathDesignChoice } from './path-design-choice';
import { VehicleChoice, VehicleShapes } from './vehicle-choice';
import { atAStationOrNot, VehicleMarkers } from './vehicle-markers';
import { vehicleRiskChoice } from './vehicle-risk-choice';
import { vehiclePathFacts } from './vehicle-path-facts';
import { ClickedPath, VehiclePathLayer, VehiclePathsPane } from './vehicle-path-layer';
import { PathInThePopup, VehiclePathPopup } from './vehicle-path-popup';

export interface VehiclesOnTheMap {
  readonly holdsPaths: Signal<boolean>;
  readonly offersToggle: Signal<boolean>;
  readonly switchedOn: WritableSignal<boolean>;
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
  strength: () => Strength,
  vehicleClicked: () => void,
): VehiclesOnTheMap {
  const paths = computed(() => shapes()?.vehiclePaths ?? []);
  const stations = computed(() => shapes()?.truckStations ?? []);
  const looks = computed(() => pathLooks(paths(), stations()));
  const clickedPath = signal<ClickedPath | null>(null);
  const drawing = new VehiclePathLayer(itemName, (clicked) => clickedPath.set(clicked));
  const risks = vehicleRiskChoice({ snapshot, shapes, itemName, openTab });
  const { choice, design } = risks;
  const switchedOn = layerToggle(risks.lit);
  const isDrawn = computed(() => strength() !== 'hidden');
  const drawPaths = () =>
    drawing.draw(
      paths(),
      stations(),
      looks(),
      isDrawn(),
      { chosen: choice.route(), lit: risks.litRoutes() },
      stationFindings(),
    );
  const stationFindings = computed(
    () => new Map((stationsInTheModel() ?? []).map((finding) => [finding.id, finding])),
  );
  const drawRisks = () => drawing.drawRisks(risks.drawn(), (risk) => design.picked.set(risk));
  const litPlace = () => risks.lit()?.place ?? null;
  const viewOf = (bounds: L.LatLngBounds | null): ViewAsked | null =>
    bounds && { bounds, margin: 48, maxZoom: 1 };
  const select = (vehicle: string) =>
    vehicleLayer.click(() => {
      clickedPath.set(null);
      choice.select(vehicle);
      vehicleClicked();
    });
  const popup = new VehiclePathPopup(select, () => clickedPath.set(null));
  const inThePopup = computed<PathInThePopup | null>(
    () => {
      const clicked = clickedPath();
      const path = isDrawn() && paths().find(({ id }) => id === clicked?.id);
      return clicked && path
        ? { at: clicked.at, facts: vehiclePathFacts(path), vehicles: choice.vehiclesOver(path.id) }
        : null;
    },
    { equal: sameContent },
  );
  const markers = new VehicleMarkers(select);
  const standing = computed(
    () => (isDrawn() ? atAStationOrNot(choice.standing(), stations()) : []),
    {
      equal: sameContent,
    },
  );
  const routedVehicle = computed(() => choice.route() && choice.chosen());
  const pathLayer = layerOnTheMap({
    add: (map) => markers.attach(map, drawing.attach(map)),
    draws: [
      drawPaths,
      (map) => fadePanes(map, [VehiclePathsPane], strength()),
      drawRisks,
      () => drawing.drawLitRisk(paths(), litPlace()),
    ],
    moves: { view, litRisk: () => viewOf(drawing.boundsOfRisk(paths(), litPlace())) },
  });
  const vehicleLayer = layerOnTheMap({
    add: (map) => popup.attach(map),
    draws: [
      () => markers.draw(standing()),
      () => popup.draw(inThePopup()),
      () => markers.standOut(choice.details()?.id ?? null),
    ],
    moves: {
      view,
      chosen: () =>
        routedVehicle()
          ? viewOf(drawing.routeBounds(untracked(paths), untracked(choice.route)))
          : null,
    },
  });

  const holdsPaths = computed(() => paths().length > 0 || stations().length > 0);
  const offersDesignTab = computed(
    () => holdsPaths() || ['notRead', 'failed'].includes(choice.listing().state),
  );
  return {
    holdsPaths,
    offersToggle: computed(() => holdsPaths() || choice.standing().length > 0),
    switchedOn,
    looks,
    offersTab: computed(() => {
      const listing = choice.listing();
      return offersDesignTab() || (listing.state === 'ready' && listing.vehicles.length > 0);
    }),
    choice,
    offersDesignTab,
    design,
    attach: (map) => {
      pathLayer.attach(map);
      vehicleLayer.attach(map);
    },
  };
}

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
import { getDrones } from '../../api/fn/world/get-drones';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { MapView } from '../map/map-view';
import { layerToggle } from '../risks/layer-toggle';
import { riskChoice } from '../risks/risk-choice';
import { DroneListing, droneListing, ListedDroneRisk } from './drone-listing';
import { FlightLineLayer } from './flight-line-layer';

export const DronesTabKey = 'drones';
const UnderTheLayerButtonsOnAPhone = 112;

export interface DroneChoice {
  readonly listing: Signal<DroneListing>;
  readonly chosen: WritableSignal<string | null>;
  readonly pickedRisk: WritableSignal<ListedDroneRisk | null>;
  readonly asksToShowTheRow: WritableSignal<boolean>;
}

export interface DronesOnTheMap {
  readonly choice: DroneChoice;
  readonly offersToggle: Signal<boolean>;
  readonly shown: WritableSignal<boolean>;
  attach(map: L.Map): void;
}

export function dronesOnTheMap(
  snapshot: () => { id: string } | undefined,
  openTab: () => string | undefined,
  view: Pick<MapView, 'highlight'>,
  droneClicked: () => void,
  choosesAnArea: () => boolean,
): DronesOnTheMap {
  const api = inject(Api);
  const answer = resource({
    params: snapshot,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getDrones, params), abortSignal),
  });
  const listing = computed(() => {
    const error = answer.error();
    return droneListing(loaded(answer), error ? problemMessage(error) : null);
  });
  const ready = computed(() => {
    const listed = listing();
    return listed.state === 'ready' ? listed : undefined;
  });
  const flights = computed(() => ready()?.drones ?? []);
  const { chosen, pickedRisk, lit } = riskChoice({
    snapshot,
    openTab,
    underOne: {
      tab: DronesTabKey,
      listed: () => ready()?.rows,
      placeOf: ({ at }) => L.latLngBounds([at]),
    },
  });
  const chosenOne = computed(() => ready()?.rows.find(({ id }) => id === chosen()) ?? null);
  const placeOfTheChosenOne = computed((): L.LatLngBounds | null => {
    const row = chosenOne();
    return row && L.latLngBounds(row.kind === 'flight' ? row.line.points : [row.at]);
  });
  const asksToShowTheRow = signal(false);
  const shown = layerToggle(lit);
  const clicks = signal(0);
  const layer = new FlightLineLayer((drone) => {
    if (choosesAnArea()) return;
    chosen.set(drone);
    asksToShowTheRow.set(true);
    clicks.update((count) => count + 1);
    droneClicked();
  });
  const draw = () => (shown() ? layer.draw(flights(), chosenOne()) : layer.draw([], null));
  const moveTo = (bounds: L.LatLngBounds | null | undefined) => {
    if (!bounds) return;
    const isAPort = bounds.getSouthWest().equals(bounds.getNorthEast());
    const topMargin = isAPort ? undefined : UnderTheLayerButtonsOnAPhone;
    view.highlight({ bounds, margin: 24, topMargin, maxZoom: 1 });
  };
  effect(draw);
  effect(() => {
    clicks();
    moveTo(placeOfTheChosenOne());
  });
  effect(() => moveTo(lit()?.place));

  return {
    choice: { listing, chosen, pickedRisk, asksToShowTheRow },
    offersToggle: computed(() => flights().length > 0),
    shown,
    attach: (map) => {
      layer.attach(map);
      untracked(draw);
    },
  };
}

import { computed, inject, resource, Signal, signal, WritableSignal } from '@angular/core';
import * as L from 'leaflet';

import { Api } from '../../api/api';
import { getDrones } from '../../api/fn/world/get-drones';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { layerOnTheMap } from '../map/layer-on-the-map';
import { MapView, ViewAsked } from '../map/map-view';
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
  const lines = new FlightLineLayer((drone) =>
    layer.click(() => {
      chosen.set(drone);
      asksToShowTheRow.set(true);
      droneClicked();
    }),
  );
  const viewOf = (bounds: L.LatLngBounds | null | undefined): ViewAsked | null => {
    if (!bounds) return null;
    const isAPort = bounds.getSouthWest().equals(bounds.getNorthEast());
    const topMargin = isAPort ? undefined : UnderTheLayerButtonsOnAPhone;
    return { bounds, margin: 24, topMargin, maxZoom: 1 };
  };
  const layer = layerOnTheMap({
    add: (map) => lines.attach(map),
    draws: [() => (shown() ? lines.draw(flights(), chosenOne()) : lines.draw([], null))],
    moves: {
      view,
      litRisk: () => viewOf(lit()?.place),
      chosen: () => viewOf(placeOfTheChosenOne()),
    },
    choosesAnArea,
  });

  return {
    choice: { listing, chosen, pickedRisk, asksToShowTheRow },
    offersToggle: computed(() => flights().length > 0),
    shown,
    attach: layer.attach,
  };
}

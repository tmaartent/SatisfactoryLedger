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
import { DroneListing, droneListing } from './drone-listing';
import { FlightLineLayer } from './flight-line-layer';

export const DronesTabKey = 'drones';
const UnderTheLayerButtonsOnAPhone = 112;

export interface DroneChoice {
  readonly listing: Signal<DroneListing>;
  readonly chosen: WritableSignal<string | null>;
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
  const flights = computed(() => {
    const listed = listing();
    return listed.state === 'ready' ? listed.drones : [];
  });
  const chosen = signal<string | null>(null);
  const chosenOne = computed(() => flights().find(({ id }) => id === chosen()) ?? null);
  const asksToShowTheRow = signal(false);
  const shown = signal(true);
  const clicks = signal(0);
  const layer = new FlightLineLayer((drone) => {
    if (choosesAnArea()) return;
    chosen.set(drone);
    asksToShowTheRow.set(true);
    clicks.update((count) => count + 1);
    droneClicked();
  });
  const draw = () => layer.draw(shown() ? flights() : [], chosenOne());
  effect(draw);
  effect(() => {
    clicks();
    const flight = chosenOne();
    if (flight)
      view.highlight({
        bounds: L.latLngBounds(flight.line.points),
        margin: 24,
        topMargin: UnderTheLayerButtonsOnAPhone,
        maxZoom: 1,
      });
  });

  return {
    choice: { listing, chosen, asksToShowTheRow },
    offersToggle: computed(() => flights().length > 0),
    shown,
    attach: (map) => {
      layer.attach(map);
      untracked(draw);
    },
  };
}

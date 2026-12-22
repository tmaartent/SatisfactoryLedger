import { computed, inject, resource, Signal, signal, WritableSignal } from '@angular/core';

import { Api } from '../../api/api';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { MapTruckStation } from '../../api/models/map-truck-station';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { VehicleDetails, vehicleDetails } from './vehicle-details';
import { VehicleListing, vehicleListing } from './vehicle-listing';
import { routeOf, VehicleRoute } from './vehicle-route';

export interface VehicleChoice {
  readonly listing: Signal<VehicleListing>;
  readonly chosen: WritableSignal<string | null>;
  readonly route: Signal<VehicleRoute | null>;
  readonly details: Signal<VehicleDetails | null>;
}

export interface VehicleChoiceOf {
  snapshot: () => { id: string } | undefined;
  stations: () => readonly MapTruckStation[];
  itemName: (item: string) => string;
  listed?: (vehicle: VehicleResponse) => boolean;
}

export function vehicleChoice(of: VehicleChoiceOf): VehicleChoice {
  const api = inject(Api);
  const answer = resource({
    params: of.snapshot,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getVehicles, params), abortSignal),
  });
  const listing = computed(() => {
    const error = answer.error();
    return vehicleListing(loaded(answer), error ? problemMessage(error) : null, of.listed);
  });
  const chosen = signal<string | null>(null);
  const chosenOne = computed(() => {
    const id = chosen();
    const shown = listing();
    const listed = shown.state === 'ready' ? shown.vehicles.find((one) => one.id === id) : null;
    const vehicle = loaded(answer)?.vehicles.find((one) => one.id === id);
    return listed && vehicle ? { listed, vehicle } : null;
  });
  return {
    listing,
    chosen,
    route: computed(() => {
      const one = chosenOne();
      return one ? routeOf(one.vehicle, one.listed.colour, one.listed.name) : null;
    }),
    details: computed(() => {
      const one = chosenOne();
      return one ? vehicleDetails(one.vehicle, one.listed, of.stations(), of.itemName) : null;
    }),
  };
}

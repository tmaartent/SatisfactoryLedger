import {
  computed,
  inject,
  linkedSignal,
  resource,
  Signal,
  signal,
  WritableSignal,
} from '@angular/core';

import { Api } from '../../api/api';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { MapTruckStation } from '../../api/models/map-truck-station';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { stopNames } from './stop-name';
import { VehicleDetails, vehicleDetails } from './vehicle-details';
import { VehicleListing, vehicleListing } from './vehicle-listing';
import { VehicleRiskFacts, vehicleRiskFacts } from './vehicle-risk-facts';
import { routesOf, VehicleRoute } from './vehicle-route';

export interface VehicleChoice {
  readonly listing: Signal<VehicleListing>;
  readonly chosen: WritableSignal<string | null>;
  readonly route: Signal<VehicleRoute | null>;
  readonly details: Signal<VehicleDetails | null>;
  readonly pickedRisk: WritableSignal<VehicleRiskResponse | null>;
  readonly riskFacts: Signal<VehicleRiskFacts | null>;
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
    const fleet = loaded(answer);
    const vehicle = fleet?.vehicles.find((one) => one.id === id);
    return listed && vehicle && fleet ? { listed, vehicle, fleet } : null;
  });
  const details = computed(() => {
    const one = chosenOne();
    if (!one) return null;
    const stopName = stopNames(of.stations());
    const risks = one.vehicle.risks.map((risk) =>
      vehicleRiskFacts(one.fleet, risk, stopName, of.itemName),
    );
    return vehicleDetails(one.vehicle, one.listed, risks, of.stations(), of.itemName);
  });
  const pickedRisk = linkedSignal<unknown, VehicleRiskResponse | null>({
    source: chosenOne,
    computation: () => null,
  });
  return {
    listing,
    chosen,
    route: computed(() => {
      const one = chosenOne();
      return one ? routesOf(one.fleet.vehicles, [one.vehicle.id])[0] : null;
    }),
    details,
    pickedRisk,
    riskFacts: computed(() => details()?.risks.find(({ risk }) => risk === pickedRisk()) ?? null),
  };
}

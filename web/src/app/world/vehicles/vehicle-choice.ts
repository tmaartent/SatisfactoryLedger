import { computed, signal, Signal, WritableSignal } from '@angular/core';

import { MapTruckStation } from '../../api/models/map-truck-station';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { loaded } from '../../shared/loaded';
import { problemMessage } from '../../shared/problem';
import { linkTo, SeeIn3dLink } from '../area/see-in-3d';
import { UnderOneRiskChoice, underOneRiskChoice } from '../risks/risk-choice';
import { fleetOf } from './fleet';
import { stopNames } from './stop-name';
import { VehicleDetails, vehicleDetails } from './vehicle-details';
import { ListedVehicle, VehicleListing, vehicleListing } from './vehicle-listing';
import { VehicleRiskFacts, vehicleRiskFacts } from './vehicle-risk-facts';
import { routesOf, VehicleRoute } from './vehicle-route';

export const VehiclesTabKey = 'vehicles';

export interface VehicleChoice {
  readonly listing: Signal<VehicleListing>;
  readonly chosen: WritableSignal<string | null>;
  readonly route: Signal<VehicleRoute | null>;
  readonly details: Signal<VehicleDetails | null>;
  readonly pickedRisk: WritableSignal<VehicleRiskResponse | null>;
  readonly riskIn3d: Signal<SeeIn3dLink | null>;
  readonly riskFacts: Signal<VehicleRiskFacts | null>;
  readonly choose: UnderOneRiskChoice<VehicleRiskResponse>['choose'];
  readonly selectedOutside: Signal<SelectedOutside | null>;
  select(vehicle: string): void;
  vehiclesOver(path: string): readonly ListedVehicle[] | null;
}

export interface SelectedOutside {
  readonly vehicle: string;
}

export interface VehicleChoiceOf {
  snapshot: () => { id: string } | undefined;
  stations: () => readonly MapTruckStation[];
  itemName: (item: string) => string;
  listed?: (vehicle: VehicleResponse) => boolean;
  stoodInTheArea?: (vehicle: string) => boolean | null;
}

export function vehicleChoice(of: VehicleChoiceOf): VehicleChoice {
  const { listed = () => true, stoodInTheArea = () => null } = of;
  const answer = fleetOf(of.snapshot);
  const listing = computed(() => {
    const error = answer.error();
    return vehicleListing(loaded(answer), error ? problemMessage(error) : null, listed);
  });
  const { chosen, picked, in3d, choose } = underOneRiskChoice({
    snapshot: of.snapshot,
    listed: () => loaded(answer)?.vehicles.filter(listed),
    linkTo: (vehicleRisk: VehicleRiskResponse, snapshot, vehicle) =>
      linkTo({ snapshot, vehicleRisk, vehicle }),
  });
  const selectedOutside = signal<SelectedOutside | null>(null);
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
    return vehicleDetails(
      one.vehicle,
      one.listed,
      risks,
      of.stations(),
      of.itemName,
      stoodInTheArea(one.vehicle.id),
    );
  });
  return {
    listing,
    chosen,
    route: computed(() => {
      const one = chosenOne();
      return one ? routesOf(one.fleet.vehicles, [one.vehicle.id])[0] : null;
    }),
    details,
    pickedRisk: picked,
    riskIn3d: in3d,
    riskFacts: computed(() => details()?.risks.find(({ risk }) => risk === picked()) ?? null),
    choose,
    selectedOutside: selectedOutside.asReadonly(),
    select: (vehicle) => {
      chosen.set(vehicle);
      selectedOutside.set({ vehicle });
    },
    vehiclesOver: (path) => {
      const shown = listing();
      if (shown.state !== 'ready') return null;
      const over = new Set(
        loaded(answer)
          ?.vehicles.filter(({ legs }) => legs.some(({ paths }) => paths.includes(path)))
          .map(({ id }) => id),
      );
      return shown.vehicles.filter(({ id }) => over.has(id));
    },
  };
}

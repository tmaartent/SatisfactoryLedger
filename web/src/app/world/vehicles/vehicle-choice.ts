import { computed, signal, Signal, WritableSignal } from '@angular/core';

import { TrackPosition } from '../../api/models/track-position';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { loaded } from '../../shared/loaded';
import { problemMessage } from '../../shared/problem';
import { sameContent } from '../../shared/same-content';
import { linkTo, SeeIn3dLink } from '../area/see-in-3d';
import { UnderOneRiskChoice, underOneRiskChoice } from '../risks/risk-choice';
import { fleetOf } from './fleet';
import { VehicleDetails, vehicleDetails } from './vehicle-details';
import {
  atTheirSavedPlaces,
  ListedVehicle,
  VehicleAtItsSavedPlace,
  VehicleListing,
  vehicleListing,
} from './vehicle-listing';
import { VehicleRiskFacts } from './vehicle-risk-facts';
import { routesOf, VehicleRoute } from './vehicle-route';

export const VehiclesTabKey = 'vehicles';

export type VehicleShapes = Pick<
  WorldMapResponse,
  'vehiclePaths' | 'truckStations' | 'vehicles' | 'holdsSavedPlaces'
>;

export interface VehicleChoice {
  readonly listing: Signal<VehicleListing>;
  readonly asksToImportAgain: Signal<boolean>;
  readonly standing: Signal<readonly VehicleAtItsSavedPlace[]>;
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

export interface AreaOfTheChoice {
  lists(vehicle: VehicleResponse): boolean;
  holds(place: TrackPosition): boolean;
}

export interface VehicleChoiceOf {
  snapshot: () => { id: string } | undefined;
  shapes: () => VehicleShapes | undefined;
  itemName: (item: string) => string;
  area?: AreaOfTheChoice;
}

export function vehicleChoice(of: VehicleChoiceOf): VehicleChoice {
  const { area } = of;
  const inTheList = (vehicle: VehicleResponse) => area?.lists(vehicle) ?? true;
  const answer = fleetOf(of.snapshot);
  const listing = computed(() => {
    const error = answer.error();
    return vehicleListing(loaded(answer), error ? problemMessage(error) : null, inTheList);
  });
  const { chosen, picked, in3d, choose } = underOneRiskChoice({
    snapshot: of.snapshot,
    listed: () => loaded(answer)?.vehicles.filter(inTheList),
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
  const standing = computed(
    () => {
      const shown = listing();
      if (shown.state !== 'ready') return [];
      const stood = of.shapes()?.vehicles ?? [];
      return atTheirSavedPlaces(
        shown.vehicles,
        area ? stood.filter(({ place }) => area.holds(place)) : stood,
      );
    },
    { equal: sameContent },
  );
  const stoodInTheArea = (vehicle: string) => {
    const stood = of.shapes()?.vehicles.find(({ id }) => id === vehicle);
    return area && stood ? area.holds(stood.place) : null;
  };
  const details = computed(() => {
    const one = chosenOne();
    return (
      one &&
      vehicleDetails({
        ...one,
        stations: of.shapes()?.truckStations ?? [],
        itemName: of.itemName,
        stoodInTheArea: stoodInTheArea(one.vehicle.id),
      })
    );
  });
  return {
    listing,
    asksToImportAgain: computed(() => !area && of.shapes()?.holdsSavedPlaces === false),
    standing,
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

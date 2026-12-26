import { computed, Resource, signal, Signal, WritableSignal } from '@angular/core';

import { TrackPosition } from '../../api/models/track-position';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { loaded } from '../../shared/loaded';
import { problemMessage } from '../../shared/problem';
import { sameContent } from '../../shared/same-content';
import { SeeIn3dLink } from '../area/see-in-3d';
import { VehicleDetails, vehicleDetails } from './vehicle-details';
import {
  atTheirSavedPlaces,
  ListedVehicle,
  VehicleAtItsSavedPlace,
  VehicleListing,
  vehicleListing,
} from './vehicle-listing';
import { WhereItStood } from './vehicle-path-facts';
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
  readonly asksToShowTheRow: WritableSignal<boolean>;
  select(vehicle: string): void;
  vehiclesOver(path: string): readonly ListedVehicle[] | null;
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

export function listedIn(area: AreaOfTheChoice | undefined): (vehicle: VehicleResponse) => boolean {
  return (vehicle) => area?.lists(vehicle) ?? true;
}

export interface RiskOfTheChoice {
  readonly chosen: WritableSignal<string | null>;
  readonly pickedRisk: WritableSignal<VehicleRiskResponse | null>;
  readonly riskIn3d: Signal<SeeIn3dLink | null>;
}

export function vehicleChoice(
  of: VehicleChoiceOf,
  answer: Resource<VehiclesResponse | undefined>,
  risks: RiskOfTheChoice,
): VehicleChoice {
  const { area } = of;
  const inTheList = listedIn(area);
  const listing = computed(() => {
    const error = answer.error();
    return vehicleListing(loaded(answer), error ? problemMessage(error) : null, inTheList);
  });
  const { chosen, pickedRisk: picked, riskIn3d: in3d } = risks;
  const asksToShowTheRow = signal(false);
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
  const whereItStood = (vehicle: string): WhereItStood => {
    const stood = of.shapes()?.vehicles.find(({ id }) => id === vehicle);
    if (!stood) return 'notTold';
    if (!area) return 'atItsMarker';
    return area.holds(stood.place) ? 'inTheArea' : 'outsideTheArea';
  };
  const details = computed(() => {
    const one = chosenOne();
    return (
      one &&
      vehicleDetails({
        ...one,
        stations: of.shapes()?.truckStations ?? [],
        itemName: of.itemName,
        stood: whereItStood(one.vehicle.id),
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
    asksToShowTheRow,
    select: (vehicle) => {
      chosen.set(vehicle);
      asksToShowTheRow.set(true);
    },
    vehiclesOver: (path) => {
      const shown = listing();
      if (shown.state !== 'ready') return null;
      const byId = new Map(shown.vehicles.map((vehicle) => [vehicle.id, vehicle]));
      const over = loaded(answer)?.vehicles.filter(({ legs }) =>
        legs.some(({ paths }) => paths.includes(path)),
      );
      return (over ?? []).flatMap(({ id }) => byId.get(id) ?? []);
    },
  };
}

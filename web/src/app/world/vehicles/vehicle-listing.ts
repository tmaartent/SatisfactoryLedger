import { MapVehicle } from '../../api/models/map-vehicle';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { TooltipText } from '../marks-on-the-map';
import { routeColours } from '../route-colours';
import { RiskKind } from '../risks/risk-kind';
import { risksFirst } from '../risks/risks-first';
import { vehicleName, vehicleTypeNames } from './vehicle-path-facts';

export interface ListedVehicle {
  readonly id: string;
  readonly colour: string;
  readonly kind: string;
  readonly name: string;
  readonly error: string | null;
  readonly riskCount: number;
}

export type VehicleAtItsSavedPlace = Omit<ListedVehicle, 'riskCount'> &
  Pick<MapVehicle, 'type' | 'place' | 'yaw'>;

export function atTheirSavedPlaces(
  listed: readonly ListedVehicle[],
  stood: readonly MapVehicle[],
): VehicleAtItsSavedPlace[] {
  const byId = new Map(listed.map(({ riskCount, ...vehicle }) => [vehicle.id, vehicle]));
  return stood.flatMap((there) => {
    const vehicle = byId.get(there.id);
    return vehicle ? { ...vehicle, ...there } : [];
  });
}

export const savedVehicleText = (vehicle: VehicleAtItsSavedPlace): TooltipText => ({
  title: vehicle.name,
  status: null,
  lines: [vehicle.kind, vehicle.error ?? [], 'Stood here when the game was saved'].flat(),
});

export type VehicleListing =
  | { readonly state: 'pending' }
  | { readonly state: 'failed'; readonly reason: string }
  | { readonly state: 'notRead'; readonly risksNotChecked: string | null }
  | {
      readonly state: 'ready';
      readonly vehicles: readonly ListedVehicle[];
      readonly riskKinds: readonly RiskKind[];
    };

export function vehicleListing(
  answer: VehiclesResponse | undefined,
  failed: string | null,
  listed: (vehicle: VehicleResponse) => boolean,
): VehicleListing {
  if (failed !== null) return { state: 'failed', reason: failed };
  if (!answer) return { state: 'pending' };
  if (!answer.holdsVehiclePaths)
    return { state: 'notRead', risksNotChecked: answer.vehicleRisksNotCheckedBecause };
  const colours = routeColours(answer.vehicles);
  return {
    state: 'ready',
    vehicles: risksFirst(answer.vehicles.filter(listed), answer.vehicleRiskKinds).map(
      (vehicle) => ({
        id: vehicle.id,
        colour: colours.get(vehicle.id) ?? '',
        kind: vehicleTypeNames[vehicle.type],
        name: vehicleName(vehicle),
        error: vehicle.error,
        riskCount: vehicle.riskCount,
      }),
    ),
    riskKinds: answer.vehicleRiskKinds,
  };
}

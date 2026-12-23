import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { routeColours } from '../route-colours';
import { vehicleName, vehicleTypeNames } from './vehicle-path-facts';

export interface ListedVehicle {
  readonly id: string;
  readonly colour: string;
  readonly kind: string;
  readonly name: string;
  readonly error: string | null;
  readonly riskCount: number;
}

export interface KindNotChecked {
  readonly title: string;
  readonly reason: string;
}

export type VehicleListing =
  | { readonly state: 'pending' }
  | { readonly state: 'failed'; readonly reason: string }
  | { readonly state: 'notRead'; readonly risksNotChecked: string | null }
  | {
      readonly state: 'ready';
      readonly vehicles: readonly ListedVehicle[];
      readonly kindsNotChecked: readonly KindNotChecked[];
    };

export function vehicleListing(
  answer: VehiclesResponse | undefined,
  failed: string | null,
  listed: (vehicle: VehicleResponse) => boolean = () => true,
): VehicleListing {
  if (failed !== null) return { state: 'failed', reason: failed };
  if (!answer) return { state: 'pending' };
  if (!answer.holdsVehiclePaths)
    return { state: 'notRead', risksNotChecked: answer.vehicleRisksNotCheckedBecause };
  const colours = routeColours(answer.vehicles);
  return {
    state: 'ready',
    vehicles: answer.vehicles.filter(listed).map((vehicle) => ({
      id: vehicle.id,
      colour: colours.get(vehicle.id) ?? '',
      kind: vehicleTypeNames[vehicle.type],
      name: vehicleName(vehicle),
      error: vehicle.error,
      riskCount: vehicle.riskCount,
    })),
    kindsNotChecked: answer.vehicleRiskKinds.flatMap(({ title, notCheckedBecause: reason }) =>
      reason === null ? [] : [{ title, reason }],
    ),
  };
}

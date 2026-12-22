import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { VehiclePathType } from '../../api/models/vehicle-path-type';
import { VehicleType } from '../../api/models/vehicle-type';
import { PathLooks } from './path-looks';

export interface PathVerdictFacts {
  vehicle: string;
  verdict: string;
  virtualLength: string;
}

export interface VehiclePathFacts {
  id: string;
  type: string;
  network: string;
  legacy: boolean;
  verdicts: PathVerdictFacts[];
}

const typeNames: Record<VehiclePathType, string> = {
  universal: 'Universal vehicle path',
  truck: 'Truck path',
  tractor: 'Tractor path',
  explorer: 'Explorer vehicle path',
  factoryCart: 'Factory cart vehicle path',
};

export const vehicleTypeNames: Record<VehicleType, string> = {
  truck: 'Truck',
  fluidTruck: 'Fluid truck',
  tractor: 'Tractor',
  explorer: 'Explorer',
  factoryCart: 'Factory cart',
};

const verdictText = (verdict: string): string =>
  verdict === 'Valid' ? 'can drive it' : verdict.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();

export function vehiclePathFacts(path: MapVehiclePath, looks: PathLooks): VehiclePathFacts {
  return {
    id: path.id,
    type: typeNames[path.type],
    network: looks.network(path.id),
    legacy: path.legacy,
    verdicts: path.verdicts.map((verdict) => ({
      vehicle: vehicleTypeNames[verdict.vehicle],
      verdict: verdictText(verdict.verdict),
      virtualLength: `${verdict.virtualLengthMetres.toFixed(2)} m`,
    })),
  };
}

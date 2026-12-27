import { VehiclesResponse } from '../../api/models/vehicles-response';
import { Fleet } from './fleet';

export function answered({ vehicles, ...fleet }: Fleet): VehiclesResponse {
  const vehicleRisks = [...new Set(vehicles.flatMap(({ risks }) => risks))];
  return {
    ...fleet,
    vehicleRisks,
    vehicles: vehicles.map(({ risks, ...vehicle }) => ({
      ...vehicle,
      riskIndexes: risks.map((risk) => vehicleRisks.indexOf(risk)),
    })),
  };
}

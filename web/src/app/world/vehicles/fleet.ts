import { computed, inject } from '@angular/core';

import { Api } from '../../api/api';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { FollowedAnswer, followedAnswer } from '../../shared/followed-answer';

export interface Vehicle extends Omit<VehicleResponse, 'riskIndexes'> {
  risks: VehicleRiskResponse[];
}

export interface Fleet extends Omit<VehiclesResponse, 'vehicles' | 'vehicleRisks'> {
  vehicles: Vehicle[];
}

export type FollowedFleet = Pick<FollowedAnswer<Fleet>, 'latest' | 'failed'>;

export function fleetOf(snapshot: () => { id: string } | undefined): FollowedFleet {
  const api = inject(Api);
  const answer = followedAnswer({
    params: snapshot,
    ask: (params) => api.invoke$Response(getVehicles, params),
    isUnfinished: ({ flowAnalysisPending }) => flowAnalysisPending,
    carryOver: keepingTheRisksOf,
  });
  return {
    latest: computed(() => {
      const latest = answer.latest();
      return latest && fleetFrom(latest);
    }),
    failed: answer.failed,
  };
}

function fleetFrom({ vehicles, vehicleRisks, ...fleet }: VehiclesResponse): Fleet {
  return {
    ...fleet,
    vehicles: vehicles.map(({ riskIndexes, ...vehicle }) => ({
      ...vehicle,
      risks: riskIndexes.map((index) => vehicleRisks[index]),
    })),
  };
}

function keepingTheRisksOf(before: VehiclesResponse, now: VehiclesResponse): VehiclesResponse {
  const left = before.vehicleRisks.map((risk) => ({ risk, content: JSON.stringify(risk) }));
  return {
    ...now,
    vehicleRisks: now.vehicleRisks.map((risk) => {
      const at = left.findIndex(({ content }) => content === JSON.stringify(risk));
      return at < 0 ? risk : left.splice(at, 1)[0].risk;
    }),
  };
}

import { inject, Resource, resource, ResourceStreamItem, signal } from '@angular/core';

import { Api } from '../../api/api';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { delay, whenAnalysed } from '../../shared/problem';

const AskAgainMilliseconds = 2000;

export interface Vehicle extends Omit<VehicleResponse, 'riskIndexes'> {
  risks: VehicleRiskResponse[];
}

export interface Fleet extends Omit<VehiclesResponse, 'vehicles' | 'vehicleRisks'> {
  vehicles: Vehicle[];
}

export function fleetOf(snapshot: () => { id: string } | undefined): Resource<Fleet | undefined> {
  const api = inject(Api);
  return resource({
    params: snapshot,
    stream: async ({ params, abortSignal }) => {
      const ask = () => whenAnalysed(() => api.invoke$Response(getVehicles, params), abortSignal);
      let latest = await ask();
      const answer = signal<ResourceStreamItem<Fleet>>({ value: fleetFrom(latest) });
      const askUntilTheFlowIsAnalysed = async () => {
        while (latest.flowAnalysisPending) {
          await delay(AskAgainMilliseconds, abortSignal);
          latest = keepingTheRisksOf(latest, await ask());
          if (!abortSignal.aborted) answer.set({ value: fleetFrom(latest) });
        }
      };
      askUntilTheFlowIsAnalysed().catch((error: unknown) => {
        if (!abortSignal.aborted)
          answer.set({ error: error instanceof Error ? error : new Error(String(error)) });
      });
      return answer;
    },
  });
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

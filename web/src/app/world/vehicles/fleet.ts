import { inject, Resource, resource, ResourceStreamItem, signal } from '@angular/core';

import { Api } from '../../api/api';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { delay, whenAnalysed } from '../../shared/problem';

const AskAgainMilliseconds = 2000;

export function fleetOf(
  snapshot: () => { id: string } | undefined,
): Resource<VehiclesResponse | undefined> {
  const api = inject(Api);
  return resource({
    params: snapshot,
    stream: async ({ params, abortSignal }) => {
      const ask = () => whenAnalysed(() => api.invoke$Response(getVehicles, params), abortSignal);
      let latest = await ask();
      const answer = signal<ResourceStreamItem<VehiclesResponse>>({ value: latest });
      const askUntilTheFlowIsAnalysed = async () => {
        while (latest.flowAnalysisPending) {
          await delay(AskAgainMilliseconds, abortSignal);
          latest = keepingTheRisksOf(latest, await ask());
          if (!abortSignal.aborted) answer.set({ value: latest });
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

function keepingTheRisksOf(before: VehiclesResponse, now: VehiclesResponse): VehiclesResponse {
  const risksBefore = new Map(before.vehicles.map(({ id, risks }) => [id, risks]));
  return {
    ...now,
    vehicles: now.vehicles.map((vehicle) => ({
      ...vehicle,
      risks: keepingTheSame(risksBefore.get(vehicle.id) ?? [], vehicle.risks),
    })),
  };
}

function keepingTheSame(
  before: readonly VehicleRiskResponse[],
  now: readonly VehicleRiskResponse[],
): VehicleRiskResponse[] {
  const left = before.map((risk) => ({ risk, content: JSON.stringify(risk) }));
  return now.map((risk) => {
    const at = left.findIndex(({ content }) => content === JSON.stringify(risk));
    return at < 0 ? risk : left.splice(at, 1)[0].risk;
  });
}

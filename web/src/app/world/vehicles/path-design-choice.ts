import { computed, inject, resource, ResourceRef, Signal } from '@angular/core';

import { Api } from '../../api/api';
import { getVehiclePathDesignRisks } from '../../api/fn/world/get-vehicle-path-design-risks';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehiclePathDesignRisksResponse } from '../../api/models/vehicle-path-design-risks-response';
import { loaded } from '../../shared/loaded';
import { whenAnalysed } from '../../shared/problem';
import { DesignRiskDetails, designRiskDetails } from '../risks/design-listing';
import { DesignRiskChoice, designRiskChoice } from '../risks/risk-choice';
import { pathDesign } from './path-design';

export interface PathDesignChoice extends DesignRiskChoice<VehiclePathDesignRiskResponse> {
  readonly answer: ResourceRef<VehiclePathDesignRisksResponse | undefined>;
  readonly details: Signal<DesignRiskDetails | null>;
}

export function pathDesignChoice(snapshot: () => { id: string } | undefined): PathDesignChoice {
  const api = inject(Api);
  const answer = resource({
    params: snapshot,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getVehiclePathDesignRisks, params), abortSignal),
  });
  const choice = designRiskChoice(() => loaded(answer));
  return {
    ...choice,
    answer,
    details: computed(() => {
      const [report, risk] = [loaded(answer), choice.picked()];
      return report && risk ? designRiskDetails(pathDesign, report, risk) : null;
    }),
  };
}

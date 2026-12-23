import { computed, inject, resource, Signal } from '@angular/core';

import { Api } from '../../api/api';
import { getVehiclePathDesignRisks } from '../../api/fn/world/get-vehicle-path-design-risks';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehiclePathDesignRisksResponse } from '../../api/models/vehicle-path-design-risks-response';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { linkTo } from '../area/see-in-3d';
import { DesignRiskDetails, designRiskDetails } from '../risks/design-listing';
import { DesignRiskChoice, designRiskChoice } from '../risks/risk-choice';
import { pathDesign } from './path-design';

export const PathDesignTabKey = 'path-design';

export interface PathDesignChoice extends DesignRiskChoice<VehiclePathDesignRiskResponse> {
  readonly report: Signal<VehiclePathDesignRisksResponse | undefined>;
  readonly failed: Signal<string | null>;
  readonly details: Signal<DesignRiskDetails | null>;
}

interface PathDesignView {
  snapshot: () => { id: string } | undefined;
  listed?: (risk: VehiclePathDesignRiskResponse) => boolean;
}

export function pathDesignChoice({
  snapshot,
  listed = () => true,
}: PathDesignView): PathDesignChoice {
  const api = inject(Api);
  const answer = resource({
    params: snapshot,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getVehiclePathDesignRisks, params), abortSignal),
  });
  const report = computed(() => {
    const whole = loaded(answer);
    return whole && { ...whole, risks: whole.risks.filter(listed) };
  });
  const choice = designRiskChoice({
    snapshot,
    report,
    linkTo: (pathDesignRisk, snapshot) => linkTo({ snapshot, pathDesignRisk }),
  });
  return {
    ...choice,
    report,
    failed: computed(() => {
      const error = answer.error();
      return error ? problemMessage(error) : null;
    }),
    details: computed(() => {
      const [within, risk] = [report(), choice.picked()];
      return within && risk ? designRiskDetails(pathDesign, within, risk) : null;
    }),
  };
}

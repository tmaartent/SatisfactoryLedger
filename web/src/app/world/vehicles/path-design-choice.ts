import { computed, inject, resource, Signal } from '@angular/core';

import { Api } from '../../api/api';
import { getVehiclePathDesignRisks } from '../../api/fn/world/get-vehicle-path-design-risks';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehiclePathDesignRisksResponse } from '../../api/models/vehicle-path-design-risks-response';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { DesignRiskDetails, designRiskDetails } from '../risks/design-listing';
import { DesignRiskChoice, RiskChoice } from '../risks/risk-choice';
import { pathDesign } from './path-design';

export const PathDesignTabKey = 'path-design';

export interface PathDesignChoice extends Omit<
  DesignRiskChoice<VehiclePathDesignRiskResponse>,
  'choose'
> {
  readonly report: Signal<VehiclePathDesignRisksResponse | undefined>;
  readonly failed: Signal<string | null>;
  readonly details: Signal<DesignRiskDetails | null>;
}

export interface PathDesignRisks {
  readonly report: Signal<VehiclePathDesignRisksResponse | undefined>;
  readonly failed: Signal<string | null>;
}

export function pathDesignRisks(
  snapshot: () => { id: string } | undefined,
  listed: (risk: VehiclePathDesignRiskResponse) => boolean,
): PathDesignRisks {
  const api = inject(Api);
  const answer = resource({
    params: snapshot,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getVehiclePathDesignRisks, params), abortSignal),
  });
  return {
    report: computed(() => {
      const whole = loaded(answer);
      return whole && { ...whole, risks: whole.risks.filter(listed) };
    }),
    failed: computed(() => {
      const error = answer.error();
      return error ? problemMessage(error) : null;
    }),
  };
}

type DesignOfTheChoice = Pick<
  RiskChoice<typeof PathDesignTabKey, VehiclePathDesignRiskResponse, string, never, unknown>,
  | 'showUnusedDesignRisks'
  | 'untickedDesignRisks'
  | 'shownDesignRisks'
  | 'pickedDesignRisk'
  | 'designRiskIn3d'
>;

export function pathDesignChoice(
  { report, failed }: PathDesignRisks,
  risks: DesignOfTheChoice,
): PathDesignChoice {
  return {
    report,
    failed,
    showUnused: risks.showUnusedDesignRisks,
    unticked: risks.untickedDesignRisks,
    shown: risks.shownDesignRisks,
    picked: risks.pickedDesignRisk,
    in3d: risks.designRiskIn3d,
    details: computed(() => {
      const [within, risk] = [report(), risks.pickedDesignRisk()];
      return within && risk ? designRiskDetails(pathDesign, within, risk) : null;
    }),
  };
}

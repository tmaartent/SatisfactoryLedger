import { computed, ResourceRef, Signal } from '@angular/core';

import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRiskOrder } from '../../api/models/design-risk-order';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { loaded } from '../../shared/loaded';
import { problemMessage } from '../../shared/problem';
import { linkTo } from '../area/see-in-3d';
import { DesignReport, DesignRiskFamily, designRiskDetails } from '../risks/design-listing';
import { ShownRisk } from '../risks/risk-details';
import {
  DesignRiskChoice,
  designRiskChoice,
  RiskOfTheOpenTab,
  riskOfTheOpenTab,
} from '../risks/risk-choice';
import { numberText } from '../risk-number';
import { PipeRisk, pipeDesign } from './pipe-design';
import { storedDesignRisks } from './stored-design-risks';

export const PipeDesignTabKey = 'pipe-design';

export interface PipeRiskChoice extends DesignRiskChoice<PipeRisk> {
  readonly lit: RiskOfTheOpenTab<typeof PipeDesignTabKey, PipeRisk, never, never, PipeRisk>['lit'];
  readonly drawn: RiskOfTheOpenTab<
    typeof PipeDesignTabKey,
    PipeRisk,
    never,
    never,
    PipeRisk
  >['drawn'];
  readonly family: DesignRiskFamily<PipeRisk, DesignRiskOrder>;
  readonly report: Signal<DesignReport<PipeRisk, DesignRiskOrder> | undefined>;
  readonly failed: Signal<string | null>;
  readonly details: Signal<ShownRisk | null>;
}

interface PipeRiskChoiceView {
  readonly snapshot: () => { id: string } | undefined;
  readonly openTab: () => string | undefined;
  readonly world: ResourceRef<WorldMapResponse | undefined>;
  readonly buildingName: (className: string) => string;
  readonly kept?: (risks: DesignRiskResponse[]) => DesignRiskResponse[];
}

export function pipeRiskChoice({
  snapshot,
  openTab,
  world,
  buildingName,
  kept = (risks) => risks,
}: PipeRiskChoiceView): PipeRiskChoice {
  const family = pipeDesign(buildingName);
  const answer = storedDesignRisks(snapshot, world);
  const report = computed(() => {
    const whole = loaded(answer);
    return (
      whole && {
        kinds: whole.kinds,
        risks: kept(whole.risks).map((risk): PipeRisk => ({ ...risk, sitsAt: risk.piece })),
        notCheckedBecause: null,
      }
    );
  });
  const choice = designRiskChoice({
    snapshot,
    report,
    linkTo: (pipeDesignRisk, snapshot) => linkTo({ snapshot, pipeDesignRisk }),
  });
  const { lit, drawn } = riskOfTheOpenTab({
    openTab,
    design: { tab: PipeDesignTabKey, placeOf: (risk: PipeRisk) => risk, ...choice },
  });
  return {
    ...choice,
    lit,
    drawn,
    family,
    report,
    failed: computed(() => {
      const error = answer.error();
      return error ? problemMessage(error) : null;
    }),
    details: computed(() => {
      const [risk, within] = [choice.picked(), report()];
      if (!risk || !within) return null;
      return {
        ...designRiskDetails(family, within, risk),
        about: family.concernsOf(risk),
        numbers: risk.numbers.map(numberText),
      };
    }),
  };
}

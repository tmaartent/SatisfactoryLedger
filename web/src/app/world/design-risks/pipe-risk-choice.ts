import { computed, ResourceRef, Signal } from '@angular/core';

import { DesignRiskKindResponse } from '../../api/models/design-risk-kind-response';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { loaded } from '../../shared/loaded';
import { linkTo } from '../area/see-in-3d';
import { ShownRisk } from '../risks/risk-details';
import {
  DesignRiskChoice,
  designRiskChoice,
  RiskOfTheOpenTab,
  riskOfTheOpenTab,
} from '../risks/risk-choice';
import { numberText } from '../risk-number';
import {
  DesignRiskListing,
  designRiskListing,
  DesignRiskNames,
  designRiskNames,
  machineSummary,
  PipeRisk,
  pipeRisksOf,
} from './design-risk-list';
import { storedDesignRisks } from './stored-design-risks';

export interface PipeRiskReport {
  readonly kinds: DesignRiskKindResponse[];
  readonly risks: PipeRisk[];
}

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
  readonly answer: ResourceRef<DesignRisksResponse | undefined>;
  readonly report: Signal<PipeRiskReport | undefined>;
  readonly listing: Signal<DesignRiskListing>;
  readonly names: Signal<DesignRiskNames>;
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
  const answer = storedDesignRisks(snapshot, world);
  const report = computed(() => {
    const whole = loaded(answer);
    return whole && { kinds: whole.kinds, risks: pipeRisksOf(kept(whole.risks)) };
  });
  const choice = designRiskChoice({
    snapshot,
    report,
    linkTo: (pipeDesignRisk, snapshot) => linkTo({ snapshot, pipeDesignRisk }),
  });
  const names = computed(() => designRiskNames(loaded(world), buildingName));
  const { lit, drawn } = riskOfTheOpenTab({
    openTab,
    design: { tab: PipeDesignTabKey, placeOf: (risk: PipeRisk) => risk, ...choice },
  });
  return {
    ...choice,
    lit,
    drawn,
    answer,
    report,
    listing: computed(() => designRiskListing(report()?.risks ?? [], choice.showUnused())),
    names,
    details: computed(() => {
      const [risk, within] = [choice.picked(), report()];
      if (!risk || !within) return null;
      return {
        order: '',
        title: within.kinds.find((kind) => kind.kind === risk.kind)?.title ?? risk.kind,
        summary: '',
        place: names().piece(risk.piece),
        about: machineSummary(risk.machines, names().building),
        numbers: risk.numbers.map(numberText),
      };
    }),
  };
}

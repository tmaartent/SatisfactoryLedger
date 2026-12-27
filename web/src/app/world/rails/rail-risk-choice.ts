import { computed, Signal } from '@angular/core';

import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { TrackPosition } from '../../api/models/track-position';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { TrainStandingResponse } from '../../api/models/train-standing-response';
import { linkTo } from '../area/see-in-3d';
import { DesignRiskDetails, designRiskDetails } from '../risks/design-listing';
import { RiskChoice, riskChoice } from '../risks/risk-choice';
import { ShownRisk } from '../risks/risk-details';
import { railDesign } from './rail-design';
import { TrainReport, trainRiskDetails } from './train-risk-details';
import { routesOf, TrainRoute } from './train-route';

export const RailDesignTabKey = 'rail-design';
export const TrainsTabKey = 'trains';

export interface LitPlace {
  readonly tracks: string[];
  readonly signals: string[];
  readonly position: TrackPosition | null;
  readonly standing: TrainStandingResponse | null;
}

export interface RailRiskChoice extends RiskChoice<
  typeof RailDesignTabKey,
  RailDesignRiskResponse,
  typeof TrainsTabKey,
  TrainRiskResponse,
  LitPlace
> {
  readonly designDetails: Signal<DesignRiskDetails | null>;
  readonly riskDetails: Signal<ShownRisk | null>;
  readonly chosenRoute: Signal<TrainRoute | null>;
  readonly litRoutes: Signal<readonly TrainRoute[]>;
}

export interface RailRiskChoiceView {
  snapshot: () => { id: string } | undefined;
  designRisks: () => RailDesignRisksResponse | undefined;
  trainReport: () => TrainReport | undefined;
  openTab: () => string | undefined;
}

export function railRiskChoice(view: RailRiskChoiceView): RailRiskChoice {
  const choice = riskChoice({
    snapshot: view.snapshot,
    openTab: view.openTab,
    design: {
      tab: RailDesignTabKey,
      report: view.designRisks,
      placeOf: ({ tracks, signals, position }: RailDesignRiskResponse): LitPlace => ({
        tracks,
        signals,
        position,
        standing: null,
      }),
      linkTo: (railDesignRisk, snapshot) => linkTo({ snapshot, railDesignRisk }),
    },
    underOne: {
      tab: TrainsTabKey,
      listed: () => view.trainReport()?.trains,
      placeOf: ({ tracks, site, sitsAt, position, standing }: TrainRiskResponse): LitPlace => ({
        tracks,
        signals: site === 'signal' ? [sitsAt] : [],
        position,
        standing,
      }),
      linkTo: (trainRisk, snapshot, train) => linkTo({ snapshot, trainRisk, train }),
    },
  });
  const chosenRoute = computed(() => {
    const report = view.trainReport();
    const listed = report?.trains.find(({ id }) => id === choice.chosen());
    return report && listed ? routesOf(report.allTrains, [listed.id])[0] : null;
  });
  return {
    ...choice,
    chosenRoute,
    litRoutes: computed(() => {
      const [lit, chosen] = [choice.lit(), chosenRoute()];
      if (lit?.tab === TrainsTabKey)
        return routesOf(view.trainReport()?.allTrains ?? [], [
          ...lit.risk.trains,
          ...lit.risk.heldUp,
        ]);
      return chosen ? [chosen] : [];
    }),
    designDetails: computed(() => {
      const [report, risk] = [view.designRisks(), choice.pickedDesignRisk()];
      return report && risk ? designRiskDetails(railDesign, report, risk) : null;
    }),
    riskDetails: computed(() => {
      const [report, risk] = [view.trainReport(), choice.pickedRisk()];
      return report && risk ? trainRiskDetails(report, risk) : null;
    }),
  };
}

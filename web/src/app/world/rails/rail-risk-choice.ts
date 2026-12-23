import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { TrackPosition } from '../../api/models/track-position';
import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { TrainStandingResponse } from '../../api/models/train-standing-response';
import { linkTo } from '../area/see-in-3d';
import { RiskChoice, riskChoice } from '../risks/risk-choice';

export const RailDesignTabKey = 'rail-design';
export const TrainsTabKey = 'trains';

export interface LitPlace {
  readonly tracks: string[];
  readonly signals: string[];
  readonly position: TrackPosition | null;
  readonly standing: TrainStandingResponse | null;
}

export type RailRiskChoice = RiskChoice<
  typeof RailDesignTabKey,
  RailDesignRiskResponse,
  typeof TrainsTabKey,
  TrainRiskResponse,
  LitPlace
>;

export interface RailRiskChoiceView {
  snapshot: () => { id: string } | undefined;
  designRisks: () => RailDesignRisksResponse | undefined;
  trains: () => TrainResponse[] | undefined;
  openTab: () => string | undefined;
}

export function railRiskChoice(view: RailRiskChoiceView): RailRiskChoice {
  return riskChoice({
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
      listed: view.trains,
      placeOf: ({ tracks, site, sitsAt, position, standing }: TrainRiskResponse): LitPlace => ({
        tracks,
        signals: site === 'signal' ? [sitsAt] : [],
        position,
        standing,
      }),
      linkTo: (trainRisk, snapshot, train) => linkTo({ snapshot, trainRisk, train }),
    },
  });
}

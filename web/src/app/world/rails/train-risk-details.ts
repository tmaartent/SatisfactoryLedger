import { TrainRiskKind } from '../../api/models/train-risk-kind';
import { TrainRiskOrder } from '../../api/models/train-risk-order';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { TrainRiskSite } from '../../api/models/train-risk-site';
import { place } from '../risks/place';
import { ShownRisk } from '../risks/risk-details';
import { RiskKind, kindOf } from '../risks/risk-kind';
import { onNoTrack } from './rail-design';
import { Train } from './rails';
import { sticksOutText } from './standing-train';
import { routesOf } from './train-route';

const siteTitles: Record<TrainRiskSite, string> = {
  train: 'The train',
  station: 'Train station',
  blocks: 'Blocks',
  signal: 'Signal',
};

const orderTitles: Record<TrainRiskOrder, string> = {
  trainErrors: 'Train errors',
  canLock: 'Can lock',
  worksBadly: 'Works badly',
  minor: 'Minor',
};

export function trainRiskPlace(risk: TrainRiskResponse): string {
  return place(siteTitles[risk.site], risk.position, onNoTrack);
}

export interface TrainReport {
  trains: Train[];
  riskKinds: RiskKind<TrainRiskKind, TrainRiskOrder>[];
  notChecked: string | null;
  allTrains: Train[];
}

export function trainRiskDetails(report: TrainReport, risk: TrainRiskResponse): ShownRisk {
  const kind = kindOf(report.riskKinds, risk);
  const those = (trains: string[], heldUp: boolean) =>
    routesOf(report.allTrains, trains).map(({ name, colour }) => ({ name, colour, heldUp }));
  return {
    order: kind ? orderTitles[kind.order] : '',
    title: kind?.title ?? risk.kind,
    summary: kind?.summary ?? '',
    place: trainRiskPlace(risk),
    sticksOut: risk.standing && risk.standing.tail.length > 0 ? sticksOutText(risk.standing) : null,
    concerned: {
      label: 'Its trains',
      those: [...those(risk.trains, false), ...those(risk.heldUp, true)],
    },
  };
}

import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskKind } from '../../api/models/train-risk-kind';
import { TrainRiskOrder } from '../../api/models/train-risk-order';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { TrainRiskSite } from '../../api/models/train-risk-site';
import { place } from '../risks/place';
import { RiskKind, kindOf } from '../risks/risk-kind';
import { onNoTrack } from './rail-design';
import { sticksOutText } from './standing-train';
import { routeColours } from '../route-colours';
import { trainName } from './train-name';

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

export interface TrainRiskTrain {
  name: string;
  colour: string;
  heldUp: boolean;
}

export interface TrainRiskDetails {
  order: string;
  title: string;
  summary: string;
  place: string;
  sticksOut: string | null;
  trains: TrainRiskTrain[];
}

export interface TrainReport {
  trains: TrainResponse[];
  riskKinds: RiskKind<TrainRiskKind, TrainRiskOrder>[];
  notChecked: string | null;
  allTrains: TrainResponse[];
}

export function trainsOf(
  { allTrains }: Pick<TrainReport, 'allTrains'>,
  risk: TrainRiskResponse,
): (TrainRiskTrain & { id: string })[] {
  const colours = routeColours(allTrains);
  return [
    ...risk.trains.map((id) => ({ id, heldUp: false })),
    ...risk.heldUp.map((id) => ({ id, heldUp: true })),
  ].flatMap(({ id, heldUp }) => {
    const train = allTrains.find((train) => train.id === id);
    return train
      ? [{ id, name: trainName(train.name), colour: colours.get(id) ?? '', heldUp }]
      : [];
  });
}

export function trainRiskDetails(report: TrainReport, risk: TrainRiskResponse): TrainRiskDetails {
  const kind = kindOf(report.riskKinds, risk);
  return {
    order: kind ? orderTitles[kind.order] : '',
    title: kind?.title ?? risk.kind,
    summary: kind?.summary ?? '',
    place: trainRiskPlace(risk),
    sticksOut: risk.standing && risk.standing.tail.length > 0 ? sticksOutText(risk.standing) : null,
    trains: trainsOf(report, risk).map(({ name, colour, heldUp }) => ({
      name,
      colour,
      heldUp,
    })),
  };
}

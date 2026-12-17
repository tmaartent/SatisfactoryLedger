import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskKind } from '../../api/models/train-risk-kind';
import { TrainRiskOrder } from '../../api/models/train-risk-order';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { TrainRiskSite } from '../../api/models/train-risk-site';
import { place } from './place';
import { trainColour } from './rail-layer';
import { RailKind, kindOf } from './rail-kind';
import { sticksOutText } from './standing-train';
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
  return place(siteTitles[risk.site], risk.position);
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
  riskKinds: RailKind<TrainRiskKind, TrainRiskOrder>[];
  notChecked: string | null;
}

export function trainsOf(
  trains: readonly TrainResponse[],
  risk: TrainRiskResponse,
): (TrainRiskTrain & { id: string })[] {
  return [
    ...risk.trains.map((id) => ({ id, heldUp: false })),
    ...risk.heldUp.map((id) => ({ id, heldUp: true })),
  ].flatMap(({ id, heldUp }) => {
    const index = trains.findIndex((train) => train.id === id);
    return index < 0
      ? []
      : [{ id, name: trainName(trains[index].name), colour: trainColour(index), heldUp }];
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
    trains: trainsOf(report.trains, risk).map(({ name, colour, heldUp }) => ({
      name,
      colour,
      heldUp,
    })),
  };
}

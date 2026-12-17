import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { Position } from '../../shared/display';
import { Area, areaAround, inCentimetres } from './area-model';

const MarginCentimetres = 3000;

type Placed = Pick<RailDesignRiskResponse | TrainRiskResponse, 'kind' | 'sitsAt' | 'position'>;

export type Problem = { snapshot: string } & (
  { railDesignRisk: Placed } | { trainRisk: Placed; train: string }
);

export type SeeIn3dChoice =
  | { tab: 'rail-design'; kind: string; sitsAt: string }
  | { tab: 'trains'; kind: string; sitsAt: string; train: string };

export interface SeeIn3dLink {
  route: string[];
  query: Record<string, string>;
}

export function areaAroundPlace(metres: Position): Area {
  const { x0, y0, x1, y1 } = areaAround([inCentimetres(metres)], MarginCentimetres) ?? {
    x0: 0,
    y0: 0,
    x1: 0,
    y1: 0,
  };
  return { x0, y0, x1, y1 };
}

export function linkTo(problem: Problem): SeeIn3dLink | null {
  const risk = 'railDesignRisk' in problem ? problem.railDesignRisk : problem.trainRisk;
  if (!risk.position) return null;
  const area = areaAroundPlace(risk.position);
  const choice: Record<string, string> =
    'railDesignRisk' in problem
      ? { railDesign: risk.kind, at: risk.sitsAt }
      : { trainRisk: risk.kind, at: risk.sitsAt, train: problem.train };
  return {
    route: ['/snapshots', problem.snapshot, 'area'],
    query: {
      x0: String(Math.round(area.x0)),
      y0: String(Math.round(area.y0)),
      x1: String(Math.round(area.x1)),
      y1: String(Math.round(area.y1)),
      ...choice,
    },
  };
}

export function choiceFrom(query: Readonly<Record<string, unknown>>): SeeIn3dChoice | null {
  const text = (key: string) => {
    const value = query[key];
    return typeof value === 'string' && value !== '' ? value : null;
  };
  const sitsAt = text('at');
  const railDesign = text('railDesign');
  const trainRisk = text('trainRisk');
  const train = text('train');
  if (sitsAt === null) return null;
  if (railDesign !== null) return { tab: 'rail-design', kind: railDesign, sitsAt };
  if (trainRisk !== null && train !== null)
    return { tab: 'trains', kind: trainRisk, sitsAt, train };
  return null;
}

import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { MapConveyor } from '../../api/models/map-conveyor';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { Position } from '../../shared/display';
import { RiskPick } from '../risks/risk-pick';
import { Area, areaAround, inCentimetres } from './area-model';

const MarginCentimetres = 3000;

type Placed = RiskPick &
  Pick<
    | RailDesignRiskResponse
    | TrainRiskResponse
    | VehiclePathDesignRiskResponse
    | VehicleRiskResponse,
    'position'
  >;

export type Problem = { snapshot: string } & (
  | { railDesignRisk: Placed }
  | { trainRisk: Placed; train: string }
  | { pathDesignRisk: Placed }
  | { vehicleRisk: Placed; vehicle: string }
  | { pipeDesignRisk: Pick<DesignRiskResponse, 'kind' | 'piece' | 'position'> }
  | { conveyor: Pick<MapConveyor, 'id' | 'curve'> }
);

export type SeeIn3dChoice =
  | ({ tab: 'rail-design' } & RiskPick)
  | ({ tab: 'path-design' } & RiskPick)
  | ({ tab: 'trains'; chosen: string } & RiskPick)
  | ({ tab: 'vehicles'; chosen: string } & RiskPick)
  | { tab: 'pipe-design'; kind: string; piece: string }
  | { tab: 'info'; piece: string };

interface DesignFamily {
  tab: 'rail-design' | 'path-design';
  parameter: string;
  riskOf: (problem: Problem) => Placed | null;
}

interface FamilyUnderOne {
  tab: 'trains' | 'vehicles';
  parameter: string;
  oneParameter: string;
  riskOf: (problem: Problem) => { risk: Placed; one: string } | null;
}

const designFamilies: readonly DesignFamily[] = [
  {
    tab: 'rail-design',
    parameter: 'railDesign',
    riskOf: (problem) => ('railDesignRisk' in problem ? problem.railDesignRisk : null),
  },
  {
    tab: 'path-design',
    parameter: 'pathDesign',
    riskOf: (problem) => ('pathDesignRisk' in problem ? problem.pathDesignRisk : null),
  },
];

const familiesUnderOne: readonly FamilyUnderOne[] = [
  {
    tab: 'trains',
    parameter: 'trainRisk',
    oneParameter: 'train',
    riskOf: (problem) =>
      'trainRisk' in problem ? { risk: problem.trainRisk, one: problem.train } : null,
  },
  {
    tab: 'vehicles',
    parameter: 'vehicleRisk',
    oneParameter: 'vehicle',
    riskOf: (problem) =>
      'vehicleRisk' in problem ? { risk: problem.vehicleRisk, one: problem.vehicle } : null,
  },
];

export interface SeeIn3dLink {
  route: string[];
  query: Record<string, string>;
}

function areaAroundPlace(metres: Position): Area {
  return everyHeight(areaAround([inCentimetres(metres)], MarginCentimetres));
}

function everyHeight(area: Area | null): Area {
  const { x0, y0, x1, y1 } = area ?? { x0: 0, y0: 0, x1: 0, y1: 0 };
  return { x0, y0, x1, y1 };
}

function sitsAndNth({ sitsAt, nth }: RiskPick): Record<string, string> {
  return nth === undefined ? { at: sitsAt } : { at: sitsAt, nth: String(nth) };
}

function riskAndChoice(problem: Problem): [Placed, Record<string, string>] | null {
  for (const { parameter, riskOf } of designFamilies) {
    const risk = riskOf(problem);
    if (risk) return [risk, { [parameter]: risk.kind, ...sitsAndNth(risk) }];
  }
  for (const { parameter, oneParameter, riskOf } of familiesUnderOne) {
    const found = riskOf(problem);
    if (found) {
      const { risk, one } = found;
      return [risk, { [parameter]: risk.kind, ...sitsAndNth(risk), [oneParameter]: one }];
    }
  }
  return null;
}

function placeAndChoice(problem: Problem): [Area, Record<string, string>] | null {
  const chosen = riskAndChoice(problem);
  if (chosen) {
    const [{ position }, choice] = chosen;
    return position ? [areaAroundPlace(position), choice] : null;
  }
  if ('pipeDesignRisk' in problem) {
    const risk = problem.pipeDesignRisk;
    return [areaAroundPlace(risk.position), { pipeDesign: risk.kind, piece: risk.piece }];
  }
  if (!('conveyor' in problem)) return null;
  const { id, curve } = problem.conveyor;
  if (curve.length === 0) return null;
  const around = areaAround(
    curve.map((point) => point.location),
    MarginCentimetres,
  );
  return [everyHeight(around), { select: id }];
}

export function linkTo(problem: Problem): SeeIn3dLink | null {
  const found = placeAndChoice(problem);
  if (!found) return null;
  const [area, choice] = found;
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
  const [pipeDesign, piece, select] = [text('pipeDesign'), text('piece'), text('select')];
  if (pipeDesign !== null && piece !== null) return { tab: 'pipe-design', kind: pipeDesign, piece };
  if (select !== null) return { tab: 'info', piece: select };
  const sitsAt = text('at');
  if (sitsAt === null) return null;
  const nth = Number(text('nth'));
  const sits = Number.isInteger(nth) && nth > 0 ? { sitsAt, nth } : { sitsAt };
  for (const { tab, parameter } of designFamilies) {
    const kind = text(parameter);
    if (kind !== null) return { tab, kind, ...sits };
  }
  for (const { tab, parameter, oneParameter } of familiesUnderOne) {
    const [kind, chosen] = [text(parameter), text(oneParameter)];
    if (kind !== null && chosen !== null) return { tab, kind, ...sits, chosen };
  }
  return null;
}

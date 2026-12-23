import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { MapConveyor } from '../../api/models/map-conveyor';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { Position } from '../../shared/display';
import { Area, areaAround, inCentimetres } from './area-model';

const MarginCentimetres = 3000;

type Placed = Pick<
  RailDesignRiskResponse | TrainRiskResponse | VehiclePathDesignRiskResponse | VehicleRiskResponse,
  'kind' | 'sitsAt' | 'position'
>;

export type Problem = { snapshot: string } & (
  | { railDesignRisk: Placed }
  | { trainRisk: Placed; train: string }
  | { pathDesignRisk: Placed }
  | { vehicleRisk: Placed; vehicle: string }
  | { pipeDesignRisk: Pick<DesignRiskResponse, 'kind' | 'piece' | 'position'> }
  | { conveyor: Pick<MapConveyor, 'id' | 'curve'> }
);

export type RailChoice =
  | { tab: 'rail-design'; kind: string; sitsAt: string }
  | { tab: 'trains'; kind: string; sitsAt: string; chosen: string };

export type SeeIn3dChoice =
  | RailChoice
  | { tab: 'path-design'; kind: string; sitsAt: string }
  | { tab: 'vehicles'; kind: string; sitsAt: string; chosen: string }
  | { tab: 'pipe-design'; kind: string; piece: string }
  | { tab: 'info'; piece: string };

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

function placeAndChoice(problem: Problem): [Area, Record<string, string>] | null {
  if ('railDesignRisk' in problem) {
    const risk = problem.railDesignRisk;
    return risk.position
      ? [areaAroundPlace(risk.position), { railDesign: risk.kind, at: risk.sitsAt }]
      : null;
  }
  if ('trainRisk' in problem) {
    const risk = problem.trainRisk;
    return risk.position
      ? [
          areaAroundPlace(risk.position),
          { trainRisk: risk.kind, at: risk.sitsAt, train: problem.train },
        ]
      : null;
  }
  if ('pathDesignRisk' in problem) {
    const risk = problem.pathDesignRisk;
    return risk.position
      ? [areaAroundPlace(risk.position), { pathDesign: risk.kind, at: risk.sitsAt }]
      : null;
  }
  if ('vehicleRisk' in problem) {
    const risk = problem.vehicleRisk;
    return risk.position
      ? [
          areaAroundPlace(risk.position),
          { vehicleRisk: risk.kind, at: risk.sitsAt, vehicle: problem.vehicle },
        ]
      : null;
  }
  if ('pipeDesignRisk' in problem) {
    const risk = problem.pipeDesignRisk;
    return [areaAroundPlace(risk.position), { pipeDesign: risk.kind, piece: risk.piece }];
  }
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
  const sitsAt = text('at');
  const railDesign = text('railDesign');
  const trainRisk = text('trainRisk');
  const train = text('train');
  const pathDesign = text('pathDesign');
  const vehicleRisk = text('vehicleRisk');
  const vehicle = text('vehicle');
  const pipeDesign = text('pipeDesign');
  const piece = text('piece');
  const select = text('select');
  if (pipeDesign !== null && piece !== null) return { tab: 'pipe-design', kind: pipeDesign, piece };
  if (select !== null) return { tab: 'info', piece: select };
  if (sitsAt === null) return null;
  if (railDesign !== null) return { tab: 'rail-design', kind: railDesign, sitsAt };
  if (pathDesign !== null) return { tab: 'path-design', kind: pathDesign, sitsAt };
  if (trainRisk !== null && train !== null)
    return { tab: 'trains', kind: trainRisk, sitsAt, chosen: train };
  if (vehicleRisk !== null && vehicle !== null)
    return { tab: 'vehicles', kind: vehicleRisk, sitsAt, chosen: vehicle };
  return null;
}

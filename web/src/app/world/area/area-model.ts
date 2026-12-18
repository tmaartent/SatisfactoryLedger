import { CurvePointDocument } from '../../api/models/curve-point-document';
import { FootprintDocument } from '../../api/models/footprint-document';
import { VolumeDocument } from '../../api/models/volume-document';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { MapHeadLift } from '../../api/models/map-head-lift';
import { conveyorColours, headLiftLook } from '../map/map-model';
import { Position } from '../../shared/display';

export const UnconnectedToFactoryOpacity = 0.18;

export interface Area {
  x0: number;
  y0: number;
  x1: number;
  y1: number;
  z0?: number;
  z1?: number;
}

export function areaBetween(a: Position, b: Position): Area {
  return {
    x0: Math.min(a.x, b.x),
    y0: Math.min(a.y, b.y),
    x1: Math.max(a.x, b.x),
    y1: Math.max(a.y, b.y),
  };
}

export function areaAround(positions: readonly Position[], margin: number): Area | null {
  if (positions.length === 0) return null;
  const [xs, ys, zs] = [
    positions.map((p) => p.x),
    positions.map((p) => p.y),
    positions.map((p) => p.z),
  ];
  return {
    x0: Math.min(...xs) - margin,
    y0: Math.min(...ys) - margin,
    x1: Math.max(...xs) + margin,
    y1: Math.max(...ys) + margin,
    z0: Math.min(...zs) - margin,
    z1: Math.max(...zs) + margin,
  };
}

export function inArea(position: Position, area: Area): boolean {
  return (
    position.x >= area.x0 &&
    position.x <= area.x1 &&
    position.y >= area.y0 &&
    position.y <= area.y1 &&
    (area.z0 === undefined || position.z >= area.z0) &&
    (area.z1 === undefined || position.z <= area.z1)
  );
}

export function inCentimetres({ x, y, z }: Position): Position {
  return { x: x * 100, y: y * 100, z: z * 100 };
}

export function riskInCentimetres({ position }: DesignRiskResponse): Position {
  return inCentimetres(position);
}

export function risksStandingIn(risks: DesignRiskResponse[], area: Area): DesignRiskResponse[] {
  return risks.filter((risk) => inArea(riskInCentimetres(risk), area));
}

export function curveInArea(curve: CurvePointDocument[], area: Area): boolean {
  return curve.some((point) => inArea(point.location, area));
}

export type Box = Position[];

function rotate(q: [number, number, number, number], v: Position): Position {
  const [x, y, z, w] = q;
  const c = { x: y * v.z - z * v.y, y: z * v.x - x * v.z, z: x * v.y - y * v.x };
  const cc = { x: y * c.z - z * c.y, y: z * c.x - x * c.z, z: x * c.y - y * c.x };
  return {
    x: v.x + 2 * w * c.x + 2 * cc.x,
    y: v.y + 2 * w * c.y + 2 * cc.y,
    z: v.z + 2 * w * c.z + 2 * cc.z,
  };
}

export function volumeCorners(volume: VolumeDocument): Box {
  const corners: Box = [];
  for (const x of [volume.minX, volume.maxX]) {
    for (const y of [volume.minY, volume.maxY]) {
      for (const z of [volume.minZ, volume.maxZ]) {
        const turned = rotate(
          [volume.rotationX, volume.rotationY, volume.rotationZ, volume.rotationW],
          { x, y, z },
        );
        corners.push({
          x: turned.x + volume.offsetX,
          y: turned.y + volume.offsetY,
          z: turned.z + volume.offsetZ,
        });
      }
    }
  }
  return corners;
}

function plainBox(min: Position, max: Position): Box {
  return volumeCorners({
    minX: min.x,
    minY: min.y,
    minZ: min.z,
    maxX: max.x,
    maxY: max.y,
    maxZ: max.z,
    rotationX: 0,
    rotationY: 0,
    rotationZ: 0,
    rotationW: 1,
    offsetX: 0,
    offsetY: 0,
    offsetZ: 0,
  });
}

const FootprintHeightWithoutVolumes = 400;

export function buildingBoxes(
  building: { className: string; position: Position; yaw: number },
  footprints: ReadonlyMap<string, FootprintDocument>,
): Box[] {
  const footprint = footprints.get(building.className);
  const local: Box[] = footprint?.volumes?.length
    ? footprint.volumes.map(volumeCorners)
    : footprint
      ? [
          plainBox(
            { x: footprint.minX, y: footprint.minY, z: 0 },
            { x: footprint.maxX, y: footprint.maxY, z: FootprintHeightWithoutVolumes },
          ),
        ]
      : [plainBox({ x: -100, y: -100, z: 0 }, { x: 100, y: 100, z: 200 })];

  const turn = (building.yaw * Math.PI) / 180;
  const [cos, sin] = [Math.cos(turn), Math.sin(turn)];
  const { x, y, z } = building.position;
  return local.map((box) =>
    box.map((c) => ({ x: x + c.x * cos - c.y * sin, y: y + c.x * sin + c.y * cos, z: z + c.z })),
  );
}

export function fromAbove(box: Box): Position[] {
  const points = [...box].sort((a, b) => a.x - b.x || a.y - b.y);
  const cross = (o: Position, a: Position, b: Position) =>
    (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
  const monotoneChainHalfHull = (sorted: Position[]) => {
    const hull: Position[] = [];
    for (const p of sorted) {
      while (hull.length >= 2 && cross(hull[hull.length - 2], hull[hull.length - 1], p) <= 1e-9)
        hull.pop();
      hull.push(p);
    }
    return hull.slice(0, -1);
  };
  return [...monotoneChainHalfHull(points), ...monotoneChainHalfHull([...points].reverse())].map(
    (p) => ({ x: p.x, y: p.y, z: 0 }),
  );
}

export function middleOf(area: Area): { x: number; y: number } {
  return { x: (area.x0 + area.x1) / 2, y: (area.y0 + area.y1) / 2 };
}

export function toScene(
  position: Position,
  middle: { x: number; y: number },
): [number, number, number] {
  return [(position.x - middle.x) / 100, position.z / 100, (position.y - middle.y) / 100];
}

const StepsPerStretch = 6;

export function sampleCurve3d(curve: CurvePointDocument[]): Position[] {
  if (curve.length === 0) return [];
  const points: Position[] = [curve[0].location];
  for (let i = 0; i + 1 < curve.length; i++) {
    const [from, to] = [curve[i].location, curve[i + 1].location];
    const [leave, arrive] = [curve[i].leaveTangent, curve[i + 1].arriveTangent];
    for (let step = 1; step <= StepsPerStretch; step++) {
      const t = step / StepsPerStretch;
      const [h00, h10, h01, h11] = [
        2 * t ** 3 - 3 * t ** 2 + 1,
        t ** 3 - 2 * t ** 2 + t,
        -2 * t ** 3 + 3 * t ** 2,
        t ** 3 - t ** 2,
      ];
      const at = (a: 'x' | 'y' | 'z') =>
        h00 * from[a] + h10 * leave[a] + h01 * to[a] + h11 * arrive[a];
      points.push({ x: at('x'), y: at('y'), z: at('z') });
    }
  }
  return points;
}

export function tubeColour(
  conveyor: {
    id: string;
    kind: 'belt' | 'pipe';
    looseEnds: number;
    headLift?: MapHeadLift | null;
  },
  bottlenecks: ReadonlySet<string>,
): string {
  if (bottlenecks.has(conveyor.id) || conveyor.looseEnds > 0) return conveyorColours.bottleneck;
  return conveyor.headLift
    ? headLiftLook(conveyor.headLift).colour
    : conveyorColours[conveyor.kind];
}

const PortReach = { across: 150, high: 50 };

export function attachmentArrows(
  at: Position,
  conveyors: readonly { curve: readonly CurvePointDocument[] }[],
): { at: Position; along: { x: number; y: number }; way: 'in' | 'out' }[] {
  const near = (point: Position) =>
    Math.hypot(point.x - at.x, point.y - at.y) <= PortReach.across &&
    Math.abs(point.z - at.z) <= PortReach.high;
  const flat = (tangent: Position, from: Position, to: Position) => {
    const [x, y] =
      Math.hypot(tangent.x, tangent.y) > 1e-6
        ? [tangent.x, tangent.y]
        : [to.x - from.x, to.y - from.y];
    const length = Math.hypot(x, y);
    return length > 1e-6 ? { x: x / length, y: y / length } : null;
  };
  const beside = (port: Position, along: { x: number; y: number }, way: 1 | -1): Position => ({
    x: port.x + way * along.x * 150,
    y: port.y + way * along.y * 150,
    z: port.z,
  });
  return conveyors.flatMap((conveyor) => {
    const [first, last] = [conveyor.curve[0], conveyor.curve[conveyor.curve.length - 1]];
    if (!first || !last) return [];
    const arrows: { at: Position; along: { x: number; y: number }; way: 'in' | 'out' }[] = [];
    const into = near(last.location) ? flat(last.arriveTangent, last.location, at) : null;
    if (into) arrows.push({ at: beside(last.location, into, -1), along: into, way: 'in' });
    const out = near(first.location) ? flat(first.leaveTangent, at, first.location) : null;
    if (out) arrows.push({ at: beside(first.location, out, 1), along: out, way: 'out' });
    return arrows;
  });
}

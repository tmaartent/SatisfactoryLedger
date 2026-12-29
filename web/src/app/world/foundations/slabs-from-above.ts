import { FoundationPieceResponse } from '../../api/models/foundation-piece-response';
import { FoundationRotationResponse } from '../../api/models/foundation-rotation-response';
import { FoundationShapeResponse } from '../../api/models/foundation-shape-response';
import { FoundationsResponse } from '../../api/models/foundations-response';
import { Position } from '../../shared/display';
import { fromAbove, rotate } from '../area/area-model';
import { FoundationShape, foundationShapes } from './foundation-shapes';

export interface PlaceFromAbove {
  readonly x: number;
  readonly y: number;
}

export interface PieceFromAbove extends PlaceFromAbove {
  readonly outline: readonly PlaceFromAbove[];
}

export type Side = readonly [PlaceFromAbove, PlaceFromAbove];

export interface SlabFromAbove {
  readonly pieces: readonly PieceFromAbove[];
  readonly edge: readonly Side[];
}

interface TurnedShape {
  readonly outline: PieceFromAbove['outline'];
  readonly highest: number;
  readonly level: boolean;
}

interface Together {
  readonly pieces: PieceFromAbove[];
  levelTop: number;
  lowestTop: number;
}

const Untilted = 0.001;
const CentimetresOfHeightTogetherWithoutASlab = 100;
const MetCentimetres = 5;
const SquareCentimetres = 4 * MetCentimetres;
const MoreSquaresThanTheWorldIsWide = 1_000_000;

export function slabsFromAbove(answer: FoundationsResponse): SlabFromAbove[] {
  const turned = turnedShapes(answer);
  const groups = new Map<string, Together>();
  for (const piece of answer.pieces) {
    const { outline, highest, level } = turned(piece);
    const top = piece.z + highest;
    const key = groupOf(piece, top);
    let group = groups.get(key);
    if (!group) groups.set(key, (group = { pieces: [], levelTop: Infinity, lowestTop: Infinity }));
    group.pieces.push({ x: piece.x, y: piece.y, outline });
    group.lowestTop = Math.min(group.lowestTop, top);
    if (level) group.levelTop = Math.min(group.levelTop, top);
  }
  return [...groups.values()]
    .sort((one, other) => heightOf(one) - heightOf(other))
    .map(({ pieces }) => ({ pieces, edge: edgeAround(pieces) }));
}

const heightOf = ({ levelTop, lowestTop }: Together) =>
  levelTop === Infinity ? lowestTop : levelTop;

const groupOf = ({ slab }: FoundationPieceResponse, top: number) =>
  slab === null
    ? `at ${Math.round(top / CentimetresOfHeightTogetherWithoutASlab)}`
    : `slab ${slab}`;

function turnedShapes({ shapes, rotations }: FoundationsResponse) {
  const known = shapes.map((): TurnedShape[] => []);
  return ({ shape, rotation }: FoundationPieceResponse): TurnedShape =>
    (known[shape][rotation] ??= turnedShape(shapes[shape], rotations[rotation]));
}

function turnedShape(
  box: FoundationShapeResponse,
  { x, y, z, w }: FoundationRotationResponse,
): TurnedShape {
  const shape = foundationShapes[box.shape];
  const at = (a: number, b: number, up: number): Position =>
    rotate([x, y, z, w], {
      x: (a * box.sizeX) / 2,
      y: (b * box.sizeY) / 2,
      z: (up * box.height) / 2,
    });
  const top = shape.rim.map(([a, b]) => at(a, b, shape.top(a, b)));
  const bottom = shape.rim.map(([a, b]) => at(a, b, shape.bottom(a, b)));
  const tilted = Math.abs(x) > Untilted || Math.abs(y) > Untilted;
  return {
    outline: outlineOf(shape, top, bottom),
    highest: Math.max(...[...top, ...bottom].map((corner) => corner.z)),
    level: shape.flatTop && !tilted,
  };
}

function outlineOf(
  { hollow }: FoundationShape,
  top: Position[],
  bottom: Position[],
): PieceFromAbove['outline'] {
  if (!hollow) return fromAbove([...top, ...bottom]);
  return runsTheOtherWay(top) ? top.reverse() : top;
}

const runsTheOtherWay = (ring: Position[]) =>
  ring.reduce((sum, { x, y }, at) => {
    const next = ring[(at + 1) % ring.length];
    return sum + x * next.y - next.x * y;
  }, 0) < 0;

function edgeAround(pieces: readonly PieceFromAbove[]): Side[] {
  const unmet = new Map<number, Side>();
  const besideAnother: Side[] = [];
  for (const { x, y, outline } of pieces) {
    const corners = outline.map((corner) => ({ x: x + corner.x, y: y + corner.y }));
    corners.forEach((from, index) => {
      const side: Side = [from, corners[(index + 1) % corners.length]];
      const met = squaresNearTheMiddle(side).find((square) => {
        const other = unmet.get(square);
        return other && meet(other, side);
      });
      const own = squareAt(from.x + side[1].x, from.y + side[1].y);
      if (met !== undefined) unmet.delete(met);
      else if (unmet.has(own)) besideAnother.push(side);
      else unmet.set(own, side);
    });
  }
  return [...unmet.values(), ...besideAnother];
}

const squareAt = (x: number, y: number) =>
  Math.floor(x / SquareCentimetres) * MoreSquaresThanTheWorldIsWide +
  Math.floor(y / SquareCentimetres);

function squaresNearTheMiddle([from, to]: Side): number[] {
  const [x, y] = [from.x + to.x, from.y + to.y];
  const apart = 2 * MetCentimetres;
  return [
    squareAt(x - apart, y - apart),
    squareAt(x + apart, y - apart),
    squareAt(x - apart, y + apart),
    squareAt(x + apart, y + apart),
  ];
}

const meet = ([from, to]: Side, [otherFrom, otherTo]: Side) =>
  near(from, otherTo) && near(to, otherFrom);

const near = (one: PlaceFromAbove, other: PlaceFromAbove) =>
  Math.hypot(one.x - other.x, one.y - other.y) <= MetCentimetres;

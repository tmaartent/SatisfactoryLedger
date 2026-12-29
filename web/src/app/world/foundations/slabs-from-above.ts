import { FoundationPieceResponse } from '../../api/models/foundation-piece-response';
import { FoundationsResponse } from '../../api/models/foundations-response';
import { Position } from '../../shared/display';
import { fromAbove } from '../area/area-model';
import { foundationShapes } from './foundation-shapes';
import { LongestSideThatMeetsWhole, meeting } from './meeting';
import { eachTurnedShape, Turned } from './turned-shapes';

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
  edge(): readonly Side[];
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

const CentimetresOfHeightTogetherWithoutASlab = 100;

export function slabsFromAbove(answer: FoundationsResponse): SlabFromAbove[] {
  const turned = eachTurnedShape(answer, turnedFromAbove);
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
    .map(({ pieces }) => ({ pieces, edge: () => edgeAround(pieces) }));
}

const heightOf = ({ levelTop, lowestTop }: Together) =>
  levelTop === Infinity ? lowestTop : levelTop;

const groupOf = ({ slab }: FoundationPieceResponse, top: number) =>
  slab === null
    ? `at ${Math.round(top / CentimetresOfHeightTogetherWithoutASlab)}`
    : `slab ${slab}`;

function turnedFromAbove({ box, at, tilted }: Turned): TurnedShape {
  const { blocks, hollowRim } = foundationShapes[box.shape];
  const corners = blocks.flatMap((block) =>
    block.flatMap(({ a, b, top, bottom }) => [at(a, b, top), at(a, b, bottom)]),
  );
  const flatOnTop = blocks.every((block) => block.every(({ top }) => top === 1));
  return {
    outline: hollowRim
      ? theOneWayRound(hollowRim.map(([a, b]) => at(a, b, 1)))
      : fromAbove(corners),
    highest: Math.max(...corners.map((corner) => corner.z)),
    level: flatOnTop && !tilted,
  };
}

const theOneWayRound = (ring: Position[]) => (runsTheOtherWay(ring) ? ring.reverse() : ring);

const runsTheOtherWay = (ring: Position[]) =>
  ring.reduce((sum, { x, y }, at) => {
    const next = ring[(at + 1) % ring.length];
    return sum + x * next.y - next.x * y;
  }, 0) < 0;

function halved(from: PlaceFromAbove, to: PlaceFromAbove): Side[] {
  if (Math.hypot(to.x - from.x, to.y - from.y) <= LongestSideThatMeetsWhole) return [[from, to]];
  const halfway = { x: (from.x + to.x) / 2, y: (from.y + to.y) / 2 };
  return [
    [from, halfway],
    [halfway, to],
  ];
}

function edgeAround(pieces: readonly PieceFromAbove[]): readonly Side[] {
  const sides = pieces.flatMap(({ x, y, outline }) => {
    const corners = outline.map((corner) => ({ x: x + corner.x, y: y + corner.y }));
    return corners.flatMap((from, index) => halved(from, corners[(index + 1) % corners.length]));
  });
  return meeting(sides).alone;
}

import { FoundationsResponse } from '../../api/models/foundations-response';
import { Position } from '../../shared/display';
import { fromAbove } from '../area/area-model';
import { foundationShapes } from './foundation-shapes';
import { Line, meeting, Side } from './meeting';
import { eachTurnedShape, Turned } from './turned-shapes';

export type Outline = readonly Position[];

export interface SlabFromAbove {
  readonly slab: number | null;
  readonly top: number;
  outlines(): readonly Outline[];
  edge(): readonly Line[];
}

interface TurnedShape {
  readonly outline: Outline;
  readonly highest: number;
}

interface PlacedShape {
  readonly outline: Outline;
  readonly x: number;
  readonly y: number;
}

interface Together {
  readonly slab: number | null;
  readonly pieces: PlacedShape[];
  top: number;
}

const CentimetresOfHeightTogetherWithoutASlab = 100;

export function slabsFromAbove(answer: FoundationsResponse): SlabFromAbove[] {
  const turned = eachTurnedShape(answer, turnedFromAbove);
  const slabs = answer.slabTops.map((top, slab): Together => ({ slab, pieces: [], top }));
  const withoutASlab = new Map<number, Together>();
  const togetherAt = (top: number) => {
    const height = Math.round(top / CentimetresOfHeightTogetherWithoutASlab);
    let there = withoutASlab.get(height);
    if (!there) withoutASlab.set(height, (there = { slab: null, pieces: [], top }));
    there.top = Math.min(there.top, top);
    return there;
  };
  for (const { x, y, z, slab, ...piece } of answer.pieces) {
    const { outline, highest } = turned(piece);
    const { pieces } = slab === null ? togetherAt(z + highest) : slabs[slab];
    pieces.push({ x, y, outline });
  }
  return [...slabs, ...withoutASlab.values()]
    .sort((one, other) => one.top - other.top)
    .map(({ slab, pieces, top }) => ({
      slab,
      top,
      outlines: () => pieces.map(outlineOf),
      edge: () => meeting(pieces.map(outlineOf).flatMap(sidesOf)).around,
    }));
}

function turnedFromAbove({ box, at }: Turned): TurnedShape {
  const { blocks, hollowRim } = foundationShapes[box.shape];
  const corners = blocks.flatMap((block) =>
    block.flatMap(({ a, b, top, bottom }) => [at(a, b, top), at(a, b, bottom)]),
  );
  return {
    outline: hollowRim
      ? theOneWayRound(hollowRim.map(([a, b]) => ({ ...at(a, b, 1), z: 0 })))
      : fromAbove(corners),
    highest: Math.max(...corners.map((corner) => corner.z)),
  };
}

const theOneWayRound = (ring: Position[]) => (runsTheOtherWay(ring) ? ring.reverse() : ring);

const runsTheOtherWay = (ring: Position[]) =>
  ring.reduce((sum, { x, y }, at) => {
    const next = ring[(at + 1) % ring.length];
    return sum + x * next.y - next.x * y;
  }, 0) < 0;

const outlineOf = ({ outline, x, y }: PlacedShape): Outline =>
  outline.map((corner) => ({ x: x + corner.x, y: y + corner.y, z: 0 }));

const sidesOf = (outline: Outline): Side[] =>
  outline.map((from, index) => {
    const to = outline[(index + 1) % outline.length];
    return { lines: [[from, to]], outwards: { x: to.y - from.y, y: from.x - to.x, z: 0 } };
  });

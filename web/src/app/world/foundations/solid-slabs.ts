import { FoundationsResponse } from '../../api/models/foundations-response';
import { Position } from '../../shared/display';
import { Area, inArea, middleOf, toScene } from '../area/area-model';
import { Block, Corner, foundationShapes } from './foundation-shapes';
import { Line, meeting, Side } from './meeting';
import { eachTurnedShape, Turned } from './turned-shapes';

export interface SolidSlab {
  readonly slab: number | null;
  readonly top: number | null;
  readonly triangles: Float32Array<ArrayBuffer>;
  readonly edge: Float32Array<ArrayBuffer>;
  readonly grid: Float32Array<ArrayBuffer>;
}

type Face = readonly Position[];
type Spot = readonly [a: number, b: number, up: number];
type SideOfABlock = readonly [Corner, Corner];

interface SolidShape {
  readonly surface: Float32Array;
  readonly sides: readonly Side[];
}

const Same = 1e-6;

interface PiecesOfASlab {
  readonly surfaces: { readonly of: Float32Array; readonly at: Position }[];
  readonly sides: Side[];
}

const inTheMiddle = { x: 0, y: 0 };

export function solidSlabsIn(answer: FoundationsResponse, area: Area): SolidSlab[] {
  const solidOf = eachTurnedShape(answer, solidShape);
  const slabs = new Map<number | null, PiecesOfASlab>();
  for (const piece of answer.pieces) {
    if (!inArea(piece, area)) continue;
    let slab = slabs.get(piece.slab);
    if (!slab) slabs.set(piece.slab, (slab = { surfaces: [], sides: [] }));
    const { surface, sides } = solidOf(piece);
    slab.surfaces.push({ of: surface, at: piece });
    for (const side of sides) slab.sides.push(movedTo(piece, side));
  }
  const middle = middleOf(area);
  return [...slabs].map(([slab, { surfaces, sides }]) => {
    const { between, around, open } = meeting(sides);
    const outerWalls = open.map(wallOf).flatMap(outwardsInTheMirroredScene);
    return {
      slab,
      top: slab === null ? null : answer.slabTops[slab],
      triangles: together(
        surfaces.map(({ of, at }) => ({ of, at: toScene(at, middle) })),
        inTheScene(outerWalls, middle),
      ),
      edge: inTheScene(around.flat(), middle),
      grid: inTheScene(between.flat(), middle),
    };
  });
}

const movedTo = (to: Position, { lines, outwards }: Side): Side => {
  const moved = ({ x, y, z }: Position) => ({ x: x + to.x, y: y + to.y, z: z + to.z });
  return { lines: lines.map(([from, end]): Line => [moved(from), moved(end)]), outwards };
};

const wallOf = ([bottom, top]: Side['lines']): Face => [...bottom, top[1], top[0]];

function together(
  surfaces: readonly { of: Float32Array; at: readonly [number, number, number] }[],
  walls: Float32Array,
): SolidSlab['triangles'] {
  const length = surfaces.reduce((sum, { of }) => sum + of.length, walls.length);
  const triangles = new Float32Array(length);
  let next = 0;
  for (const { of, at } of surfaces)
    for (let index = 0; index < of.length; index++) triangles[next++] = of[index] + at[index % 3];
  triangles.set(walls, next);
  return triangles;
}

function solidShape({ box, at }: Turned): SolidShape {
  const { blocks } = foundationShapes[box.shape];
  const surface: Spot[][] = [];
  const sides: Side[] = [];
  const sidesOfBlocks = blocks.flatMap((block) => sidesOf(block));
  for (const block of blocks) surface.push(block.map(topOf), block.map(bottomOf).reverse());
  for (const [from, to] of sidesOfBlocks) {
    const across = sidesOfBlocks.find(
      ([start, end]) => samePlace(start, to) && samePlace(end, from),
    );
    if (across) {
      if (from.top > across[1].top + Same)
        surface.push([topOf(across[1]), topOf(across[0]), topOf(to), topOf(from)]);
      continue;
    }
    const outwards = crossProduct(at(to.a - from.a, to.b - from.b, 0), at(0, 0, 1));
    const [bottom, top] = [bottomOf, topOf].map((spot): Line => [
      at(...spot(from)),
      at(...spot(to)),
    ]);
    const thin = [from, to].every((corner) => sameSpot(topOf(corner), bottomOf(corner)));
    sides.push({ lines: thin ? [top] : [bottom, top], outwards });
  }
  const placed = (faces: Spot[][]) => faces.map((face) => face.map((spot) => at(...spot)));
  const withoutThinEnds = (faces: Spot[][]) =>
    faces
      .map((face) => face.filter((spot, i) => !face.slice(0, i).some((one) => sameSpot(one, spot))))
      .filter((face) => face.length > 2);
  return {
    surface: inTheScene(
      placed(withoutThinEnds(surface)).flatMap(outwardsInTheMirroredScene),
      inTheMiddle,
    ),
    sides,
  };
}

const topOf = ({ a, b, top }: Corner): Spot => [a, b, top];

const bottomOf = ({ a, b, bottom }: Corner): Spot => [a, b, bottom];

const sidesOf = (block: Block): SideOfABlock[] =>
  block.map((corner, index) => [corner, block[(index + 1) % block.length]]);

const samePlace = (one: Corner, other: Corner) =>
  Math.abs(one.a - other.a) < Same && Math.abs(one.b - other.b) < Same;

const sameSpot = (one: Spot, other: Spot) =>
  one.every((value, index) => Math.abs(value - other[index]) < Same);

const crossProduct = (one: Position, other: Position): Position => ({
  x: one.y * other.z - one.z * other.y,
  y: one.z * other.x - one.x * other.z,
  z: one.x * other.y - one.y * other.x,
});

const outwardsInTheMirroredScene = (face: Face): Position[] =>
  face.slice(2).flatMap((corner, index) => [face[0], corner, face[index + 1]]);

function inTheScene(corners: readonly Position[], middle: { x: number; y: number }) {
  const places = new Float32Array(3 * corners.length);
  let next = 0;
  for (const corner of corners) for (const part of toScene(corner, middle)) places[next++] = part;
  return places;
}

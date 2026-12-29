import { FoundationsResponse } from '../../api/models/foundations-response';
import { Position } from '../../shared/display';
import { Area, inArea, middleOf, toScene } from '../area/area-model';
import { Block, Corner, foundationShapes } from './foundation-shapes';
import { LongestSideThatMeetsWhole, meeting } from './meeting';
import { eachTurnedShape, Turned } from './turned-shapes';

export interface SolidSlab {
  readonly triangles: Float32Array<ArrayBuffer>;
  readonly edge: Float32Array<ArrayBuffer>;
  readonly grid: Float32Array<ArrayBuffer>;
}

type Face = readonly Position[];
type Spot = readonly [a: number, b: number, up: number];
type Side = readonly [Corner, Corner];

interface SolidShape {
  readonly surface: Float32Array;
  readonly walls: readonly Face[];
  readonly lines: readonly Face[];
}

const Same = 1e-6;

interface PiecesOfASlab {
  readonly surfaces: { readonly of: Float32Array; readonly at: Position }[];
  readonly walls: Face[];
  readonly lines: Face[];
}

const inTheMiddle = { x: 0, y: 0 };

export function solidSlabsIn(answer: FoundationsResponse, area: Area): SolidSlab[] {
  const solidOf = eachTurnedShape(answer, solidShape);
  const slabs = new Map<number | null, PiecesOfASlab>();
  for (const piece of answer.pieces) {
    if (!inArea(piece, area)) continue;
    let slab = slabs.get(piece.slab);
    if (!slab) slabs.set(piece.slab, (slab = { surfaces: [], walls: [], lines: [] }));
    const { surface, walls, lines } = solidOf(piece);
    slab.surfaces.push({ of: surface, at: piece });
    for (const wall of walls) slab.walls.push(movedTo(piece, wall));
    for (const line of lines) slab.lines.push(movedTo(piece, line));
  }
  const middle = middleOf(area);
  return [...slabs.values()].map(({ surfaces, walls, lines }) => {
    const { pairs, alone } = meeting(lines);
    const outerWalls = meeting(walls).alone.flatMap(outwardsInTheMirroredScene);
    return {
      triangles: together(
        surfaces.map(({ of, at }) => ({ of, at: toScene(at, middle) })),
        inTheScene(outerWalls, middle),
      ),
      edge: inTheScene(alone.flat(), middle),
      grid: inTheScene(pairs.flat(), middle),
    };
  });
}

const movedTo = (to: Position, face: Face): Face =>
  face.map(({ x, y, z }) => ({ x: x + to.x, y: y + to.y, z: z + to.z }));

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
  const walls: Spot[][] = [];
  const lines: Spot[][] = [];
  const sides = blocks.flatMap((block) => sidesOf(block));
  for (const block of blocks) surface.push(block.map(topOf), block.map(bottomOf).reverse());
  for (const [from, to] of sides) {
    const across = sides.find(([start, end]) => samePlace(start, to) && samePlace(end, from));
    if (across) {
      if (from.top > across[1].top + Same)
        surface.push([topOf(across[1]), topOf(across[0]), topOf(to), topOf(from)]);
      continue;
    }
    for (const [start, end] of noLongerThanHalfAFoundation(from, to, box)) {
      walls.push([bottomOf(start), bottomOf(end), topOf(end), topOf(start)]);
      const [top, bottom] = [topOf, bottomOf].map((spot) => [spot(start), spot(end)]);
      lines.push(top);
      if (!top.every((spot, index) => sameSpot(spot, bottom[index]))) lines.push(bottom);
    }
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
    walls: placed(withoutThinEnds(walls)),
    lines: placed(lines),
  };
}

const topOf = ({ a, b, top }: Corner): Spot => [a, b, top];

const bottomOf = ({ a, b, bottom }: Corner): Spot => [a, b, bottom];

const sidesOf = (block: Block): Side[] =>
  block.map((corner, index) => [corner, block[(index + 1) % block.length]]);

const samePlace = (one: Corner, other: Corner) =>
  Math.abs(one.a - other.a) < Same && Math.abs(one.b - other.b) < Same;

const sameSpot = (one: Spot, other: Spot) =>
  one.every((value, index) => Math.abs(value - other[index]) < Same);

function noLongerThanHalfAFoundation(from: Corner, to: Corner, box: Turned['box']): Side[] {
  const long = Math.hypot(((to.a - from.a) * box.sizeX) / 2, ((to.b - from.b) * box.sizeY) / 2);
  if (long <= LongestSideThatMeetsWhole) return [[from, to]];
  const halfway = {
    a: (from.a + to.a) / 2,
    b: (from.b + to.b) / 2,
    top: (from.top + to.top) / 2,
    bottom: (from.bottom + to.bottom) / 2,
  };
  return [
    [from, halfway],
    [halfway, to],
  ];
}

const outwardsInTheMirroredScene = (face: Face): Position[] =>
  face.slice(2).flatMap((corner, index) => [face[0], corner, face[index + 1]]);

function inTheScene(corners: readonly Position[], middle: { x: number; y: number }) {
  const places = new Float32Array(3 * corners.length);
  let next = 0;
  for (const corner of corners) for (const part of toScene(corner, middle)) places[next++] = part;
  return places;
}

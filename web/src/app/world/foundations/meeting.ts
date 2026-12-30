interface Place {
  readonly x: number;
  readonly y: number;
  readonly z?: number;
}

export interface Meeting<Corners> {
  readonly pairs: readonly Corners[];
  readonly alone: readonly Corners[];
}

const LongestSideThatMeetsWhole = 401;
const MetCentimetres = 5;
const SquareCentimetres = 2 * MetCentimetres;
const MoreSquaresThanTheWorldIsWide = 1_000_000;

export function partsThatMeet<End>(
  from: End,
  to: End,
  centimetres: number,
  halfway: () => End,
): (readonly [End, End])[] {
  if (centimetres <= LongestSideThatMeetsWhole) return [[from, to]];
  const middle = halfway();
  return [
    [from, middle],
    [middle, to],
  ];
}

export function meeting<Corners extends readonly Place[]>(
  all: readonly Corners[],
): Meeting<Corners> {
  const waiting = new Map<number, Corners[]>();
  const takeOneThatMeets = (corners: Corners, x: number, y: number): boolean => {
    for (const left of [x - MetCentimetres, x + MetCentimetres])
      for (const up of [y - MetCentimetres, y + MetCentimetres]) {
        const there = waiting.get(squareAt(left, up));
        const at = there?.findIndex((other) => meet(corners, other)) ?? -1;
        if (at < 0) continue;
        there?.splice(at, 1);
        return true;
      }
    return false;
  };
  const pairs: Corners[] = [];
  for (const corners of all) {
    const { x, y } = middleOf(corners);
    if (takeOneThatMeets(corners, x, y)) {
      pairs.push(corners);
      continue;
    }
    const square = squareAt(x, y);
    const there = waiting.get(square);
    if (there) there.push(corners);
    else waiting.set(square, [corners]);
  }
  return { pairs, alone: [...waiting.values()].flat() };
}

function middleOf(corners: readonly Place[]): Place {
  let [x, y] = [0, 0];
  for (const corner of corners) {
    x += corner.x;
    y += corner.y;
  }
  return { x: x / corners.length, y: y / corners.length };
}

const squareAt = (x: number, y: number) =>
  Math.floor(x / SquareCentimetres) * MoreSquaresThanTheWorldIsWide +
  Math.floor(y / SquareCentimetres);

function meet(one: readonly Place[], other: readonly Place[]): boolean {
  if (one.length !== other.length) return false;
  for (const corner of one) if (!other.some((candidate) => near(corner, candidate))) return false;
  return true;
}

function near(one: Place, other: Place): boolean {
  const [x, y, z] = [one.x - other.x, one.y - other.y, (one.z ?? 0) - (other.z ?? 0)];
  return x * x + y * y + z * z <= MetCentimetres * MetCentimetres;
}

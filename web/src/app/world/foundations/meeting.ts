import { Position } from '../../shared/display';

export type Line = readonly [Position, Position];

export interface Side {
  readonly lines: readonly Line[];
  readonly outwards: Position;
}

export interface Meeting {
  readonly between: readonly Line[];
  readonly around: readonly Line[];
  readonly open: readonly Side['lines'][];
}

interface MeasuredSide extends Side {
  readonly number: number;
  readonly long: number;
  readonly middle: Position;
  readonly toTheFirstLine: Position;
}

interface Neighbour {
  readonly from: number;
  readonly to: number;
  readonly opposite: boolean;
  readonly comesFirst: boolean;
  readonly alongLine: readonly boolean[];
}

interface Stretch {
  readonly from: number;
  readonly to: number;
  readonly met: boolean;
}

const MetCentimetres = 5;
const FacingTheSameWay = 0.5;
const SquareCentimetres = 370;
const MoreSquaresThanTheWorldIsWide = 1_000_000;
const theWholeSideAlone: readonly Stretch[] = [{ from: 0, to: 1, met: false }];

export function meeting(sides: readonly Side[]): Meeting {
  const measured = sides.map(measure);
  const neighboursOf = neighboursAmong(measured);
  const between: Line[] = [];
  const around: Line[] = [];
  const open: Side['lines'][] = [];
  for (const side of measured) {
    const neighbours = neighboursOf(side);
    side.lines.forEach((line, index) => {
      const alongIt = neighbours.filter(({ alongLine }) => alongLine[index]);
      for (const { from, to, met } of stretchesOf(side, alongIt))
        (met ? between : around).push(partOf(line, from, to));
    });
    if (side.lines.length === 1) continue;
    const asHigh = neighbours.filter(({ alongLine }) => alongLine.every((along) => along));
    for (const { from, to, met } of stretchesOf(side, asHigh))
      if (!met) open.push(side.lines.map((line) => partOf(line, from, to)));
  }
  return { between, around, open };
}

function stretchesOf(side: MeasuredSide, neighbours: readonly Neighbour[]): readonly Stretch[] {
  if (neighbours.length === 0) return theWholeSideAlone;
  if (neighbours.every(({ from, to }) => from === 0 && to === 1))
    return stretchBeside(neighbours, 0, 1);
  const cuts = cutsOf(side, neighbours);
  return cuts.slice(1).flatMap((to, index) => stretchBeside(neighbours, cuts[index], to));
}

function stretchBeside(neighbours: readonly Neighbour[], from: number, to: number): Stretch[] {
  const middle = (from + to) / 2;
  let met = false;
  for (const neighbour of neighbours) {
    if (neighbour.from >= middle || neighbour.to <= middle) continue;
    if (neighbour.comesFirst) return [];
    met ||= neighbour.opposite;
  }
  return [{ from, to, met }];
}

function cutsOf({ long }: MeasuredSide, neighbours: readonly Neighbour[]): number[] {
  const cuts = [0];
  const ends = neighbours.flatMap(({ from, to }) => [from, to]).sort((one, other) => one - other);
  for (const end of ends) {
    const farFrom = (other: number) => Math.abs(end - other) * long > MetCentimetres;
    if (farFrom(cuts[cuts.length - 1]) && farFrom(1)) cuts.push(end);
  }
  return [...cuts, 1];
}

function measure({ lines, outwards }: Side, number: number): MeasuredSide {
  const first = middleOf(lines[0]);
  const middle = lines.length === 1 ? first : middleOf([first, middleOf(lines[1])]);
  const along = minus(lines[0][1], lines[0][0]);
  return {
    lines,
    outwards: unit(outwards),
    number,
    long: Math.sqrt(dot(along, along)),
    middle,
    toTheFirstLine: minus(first, middle),
  };
}

function neighboursAmong(sides: readonly MeasuredSide[]) {
  let [longest, leaning] = [0, 0];
  for (const { long, toTheFirstLine } of sides) {
    longest = Math.max(longest, long);
    leaning = Math.max(leaning, Math.hypot(toTheFirstLine.x, toTheFirstLine.y));
  }
  const squareOf = (place: number) => Math.floor(place / SquareCentimetres);
  const inSquare = new Map<number, MeasuredSide[]>();
  for (const side of sides) {
    const { x, y } = side.middle;
    const at = squareOf(x) * MoreSquaresThanTheWorldIsWide + squareOf(y);
    const there = inSquare.get(at);
    if (there) there.push(side);
    else inSquare.set(at, [side]);
  }
  return (side: MeasuredSide): readonly Neighbour[] => {
    const [[from, to]] = side.lines;
    const { x, y } = side.middle;
    const long = side.long || 1;
    const furthest = (long + longest) / 2 + MetCentimetres;
    const beside = Math.min((2 + longest / long) * MetCentimetres, furthest) + 2 * leaning;
    const alongX = (Math.abs(to.x - from.x) / long) * furthest + beside;
    const alongY = (Math.abs(to.y - from.y) / long) * furthest + beside;
    const [lastColumn, lastRow] = [squareOf(x + alongX), squareOf(y + alongY)];
    const neighbours: Neighbour[] = [];
    for (let column = squareOf(x - alongX); column <= lastColumn; column++)
      for (let row = squareOf(y - alongY); row <= lastRow; row++) {
        const there = inSquare.get(column * MoreSquaresThanTheWorldIsWide + row);
        if (!there) continue;
        for (const other of there) {
          const neighbour = other === side ? null : neighbourOf(side, other);
          if (neighbour) neighbours.push(neighbour);
        }
      }
    return neighbours;
  };
}

function neighbourOf(side: MeasuredSide, other: MeasuredSide): Neighbour | null {
  const longer = side.long > other.long || (side.long === other.long && side.number < other.number);
  const long = longer ? side : other;
  const short = longer ? other : side;
  const { outwards, middle } = long;
  const apart =
    (short.middle.x - middle.x) * outwards.x +
    (short.middle.y - middle.y) * outwards.y +
    (short.middle.z - middle.z) * outwards.z;
  const leaning = dot(short.toTheFirstLine, outwards);
  if (Math.abs(apart) > MetCentimetres + Math.abs(leaning)) return null;

  const besideLine = side.lines.map((line) =>
    other.lines.find((one) => (longer ? isAlong(line, one) : isAlong(one, line))),
  );
  const met = besideLine.findIndex((beside) => beside !== undefined);
  const beside = besideLine[met];
  if (!beside) return null;

  const start = shareAt(side.lines[met], beside[0]);
  const end = shareAt(side.lines[met], beside[1]);
  const from = Math.max(0, Math.min(start, end));
  const to = Math.min(1, Math.max(start, end));
  if ((to - from) * side.long < Math.min(MetCentimetres, short.long / 2)) return null;
  return {
    from: from * side.long <= MetCentimetres ? 0 : from,
    to: (1 - to) * side.long <= MetCentimetres ? 1 : to,
    opposite: dot(side.outwards, other.outwards) < FacingTheSameWay,
    comesFirst: other.number < side.number,
    alongLine: besideLine.map((one) => one !== undefined),
  };
}

const isAlong = (line: Line, shorter: Line) => isOn(line, shorter[0]) && isOn(line, shorter[1]);

function isOn([from, to]: Line, corner: Position): boolean {
  const [line, away] = [minus(to, from), minus(corner, from)];
  const along = dot(away, line) / Math.sqrt(dot(line, line));
  return dot(away, away) - along * along <= MetCentimetres * MetCentimetres;
}

function shareAt(line: Line, corner: Position): number {
  const along = minus(line[1], line[0]);
  return dot(minus(corner, line[0]), along) / dot(along, along);
}

function partOf(line: Line, from: number, to: number): Line {
  return from === 0 && to === 1 ? line : [placeOn(line, from), placeOn(line, to)];
}

const placeOn = ([from, to]: Line, share: number): Position => ({
  x: from.x + (to.x - from.x) * share,
  y: from.y + (to.y - from.y) * share,
  z: from.z + (to.z - from.z) * share,
});

const middleOf = (line: Line) => placeOn(line, 1 / 2);

const minus = (one: Position, other: Position): Position => ({
  x: one.x - other.x,
  y: one.y - other.y,
  z: one.z - other.z,
});

const dot = (one: Position, other: Position) => one.x * other.x + one.y * other.y + one.z * other.z;

function unit(vector: Position): Position {
  const long = Math.sqrt(dot(vector, vector)) || 1;
  return { x: vector.x / long, y: vector.y / long, z: vector.z / long };
}

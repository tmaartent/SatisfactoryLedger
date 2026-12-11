import { TrackSpanResponse } from '../../api/models/track-span-response';

type Point = [number, number];

export interface CarPiece {
  car: number;
  span: TrackSpanResponse;
  outside: boolean;
}

const CouplingMetres = 1;

export function frontEnds(
  spans: TrackSpanResponse[],
  pointAt: (track: string, metres: number) => Point,
): number[] {
  const near = (a: Point, b: Point) => Math.hypot(a[0] - b[0], a[1] - b[1]);
  const fronts: number[] = [];
  spans.forEach((span, i) => {
    const [from, to] = [pointAt(span.track, span.from), pointAt(span.track, span.to)];
    if (i > 0) {
      const before = spans[i - 1];
      const back = pointAt(before.track, fronts[i - 1] === before.from ? before.to : before.from);
      fronts.push(near(from, back) <= near(to, back) ? span.from : span.to);
    } else if (spans.length > 1) {
      const next = spans[1];
      const ends = [pointAt(next.track, next.from), pointAt(next.track, next.to)];
      const gap = (p: Point) => Math.min(...ends.map((end) => near(p, end)));
      fronts.push(gap(from) >= gap(to) ? span.from : span.to);
    } else {
      fronts.push(span.to);
    }
  });
  return fronts;
}

export function carPieces(
  spans: TrackSpanResponse[],
  fronts: number[],
  cars: number,
  carMetres: number,
  room: number,
): CarPiece[] {
  const pieces: CarPiece[] = [];
  const cut = (car: number, from: number, to: number, outside: boolean) => {
    let start = 0;
    spans.forEach((span, i) => {
      const length = span.to - span.from;
      const [a, b] = [Math.max(from, start), Math.min(to, start + length)];
      if (b > a) {
        const forwards = fronts[i] === span.from;
        const [x, y] = forwards
          ? [span.from + (a - start), span.from + (b - start)]
          : [span.to - (b - start), span.to - (a - start)];
        pieces.push({ car, span: { track: span.track, from: x, to: y }, outside });
      }
      start += length;
    });
  };
  for (let car = 0; car < cars; car++) {
    const [from, to] = [
      car * carMetres + CouplingMetres / 2,
      (car + 1) * carMetres - CouplingMetres / 2,
    ];
    if (to <= room) cut(car, from, to, false);
    else if (from >= room) cut(car, from, to, true);
    else {
      cut(car, from, room, false);
      cut(car, room, to, true);
    }
  }
  return pieces;
}

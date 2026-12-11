import { TrackSpanResponse } from '../../api/models/track-span-response';

export interface CarPiece {
  car: number;
  span: TrackSpanResponse;
  outside: boolean;
}

export const CarMetres = 16;
const CouplingMetres = 1;

export function carPieces(
  stands: TrackSpanResponse[],
  tail: TrackSpanResponse[],
  cars: number,
): CarPiece[] {
  const under = [
    ...stands.map((span) => ({ span, outside: false })),
    ...tail.map((span) => ({ span, outside: true })),
  ];
  const pieces: CarPiece[] = [];
  for (let car = 0; car < cars; car++) {
    const [front, rear] = [
      car * CarMetres + CouplingMetres / 2,
      (car + 1) * CarMetres - CouplingMetres / 2,
    ];
    let back = 0;
    for (const { span, outside } of under) {
      const length = Math.abs(span.to - span.from);
      const [near, far] = [Math.max(front, back) - back, Math.min(rear, back + length) - back];
      if (far > near) {
        const towardsRear = Math.sign(span.from - span.to);
        pieces.push({
          car,
          span: {
            track: span.track,
            from: span.to + towardsRear * far,
            to: span.to + towardsRear * near,
          },
          outside,
        });
      }
      back += length;
    }
  }
  return pieces;
}

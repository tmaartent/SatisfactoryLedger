import { TrackSpanResponse } from '../../api/models/track-span-response';
import { TrainStandingResponse } from '../../api/models/train-standing-response';
import { VehicleResponse } from '../../api/models/vehicle-response';

export interface CarPiece {
  car: number;
  span: TrackSpanResponse;
  outside: boolean;
}

export type CarKind = 'locomotive' | 'wagon' | 'outside';

export interface StandingCar extends CarPiece {
  kind: CarKind;
}

export const carColours: Record<CarKind, string> = {
  locomotive: '#455a64',
  wagon: '#cfd8dc',
  outside: '#e53935',
};

const CarMetres = 16;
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

export function standingCars({ stands, tail, vehicles }: TrainStandingResponse): StandingCar[] {
  return carPieces(stands, tail, vehicles.length).map((piece) => ({
    ...piece,
    kind: carKind(piece.outside, vehicles[piece.car]),
  }));
}

export function sticksOutText({ tail }: Pick<TrainStandingResponse, 'tail'>): string {
  const metres = tail.reduce((sum, span) => sum + Math.abs(span.to - span.from), 0);
  return `${Math.round(metres)} m of the train sticks out`;
}

function carKind(outside: boolean, vehicle: VehicleResponse): CarKind {
  if (outside) return 'outside';
  return vehicle.kind === 'locomotive' ? 'locomotive' : 'wagon';
}

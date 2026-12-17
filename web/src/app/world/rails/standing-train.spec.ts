import { TrainStandingResponse } from '../../api/models/train-standing-response';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { standingCars } from './standing-train';

const locomotive: VehicleResponse = { id: 'locomotive', kind: 'locomotive', facesBackwards: false };
const wagon: VehicleResponse = { id: 'wagon', kind: 'freightWagon', facesBackwards: false };

function standing(
  stands: TrainStandingResponse['stands'],
  tail: TrainStandingResponse['tail'],
  vehicles: VehicleResponse[],
): TrainStandingResponse {
  return { room: 0, signal: 'signal', stands, tail, vehicles };
}

describe('standingCars: each car of a stopped train on the tracks it stands on', () => {
  it('cuts the cars front first from the front of the room, a coupling apart', () => {
    const stands = [{ track: 'room', from: 0, to: 40 }];

    expect(standingCars(standing(stands, [], [locomotive, wagon]))).toEqual([
      { car: 0, span: { track: 'room', from: 24.5, to: 39.5 }, outside: false, kind: 'locomotive' },
      { car: 1, span: { track: 'room', from: 8.5, to: 23.5 }, outside: false, kind: 'wagon' },
    ]);
  });

  it('walks a track run the other way from its high end down', () => {
    const stands = [{ track: 'room', from: 40, to: 0 }];

    expect(standingCars(standing(stands, [], [locomotive]))).toEqual([
      { car: 0, span: { track: 'room', from: 15.5, to: 0.5 }, outside: false, kind: 'locomotive' },
    ]);
  });

  it('marks the part of a car on the tail as outside, across tracks', () => {
    const stands = [{ track: 'room', from: 0, to: 20 }];
    const tail = [
      { track: 'path block', from: 0, to: 6 },
      { track: 'before', from: 90, to: 100 },
    ];

    expect(standingCars(standing(stands, tail, [locomotive, wagon]))).toEqual([
      { car: 0, span: { track: 'room', from: 4.5, to: 19.5 }, outside: false, kind: 'locomotive' },
      { car: 1, span: { track: 'room', from: 0, to: 3.5 }, outside: false, kind: 'wagon' },
      { car: 1, span: { track: 'path block', from: 0, to: 6 }, outside: true, kind: 'outside' },
      { car: 1, span: { track: 'before', from: 94.5, to: 100 }, outside: true, kind: 'outside' },
    ]);
  });

  it('draws nothing outside for a train that fits', () => {
    const stands = [{ track: 'room', from: 36, to: 100 }];
    const train = standing(stands, [], [locomotive, wagon, wagon, wagon]);

    expect(standingCars(train).some((car) => car.outside)).toBe(false);
  });
});

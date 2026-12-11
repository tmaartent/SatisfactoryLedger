import { carPieces } from './standing-train';

describe('carPieces: each car of a stopped train on the tracks it stands on', () => {
  it('cuts the cars front first from the front of the room, a coupling apart', () => {
    const stands = [{ track: 'room', from: 0, to: 40 }];

    expect(carPieces(stands, [], 2)).toEqual([
      { car: 0, span: { track: 'room', from: 24.5, to: 39.5 }, outside: false },
      { car: 1, span: { track: 'room', from: 8.5, to: 23.5 }, outside: false },
    ]);
  });

  it('walks a track run the other way from its high end down', () => {
    const stands = [{ track: 'room', from: 40, to: 0 }];

    expect(carPieces(stands, [], 1)).toEqual([
      { car: 0, span: { track: 'room', from: 15.5, to: 0.5 }, outside: false },
    ]);
  });

  it('marks the part of a car on the tail as outside, across tracks', () => {
    const stands = [{ track: 'room', from: 0, to: 20 }];
    const tail = [
      { track: 'path block', from: 0, to: 6 },
      { track: 'before', from: 90, to: 100 },
    ];

    expect(carPieces(stands, tail, 2)).toEqual([
      { car: 0, span: { track: 'room', from: 4.5, to: 19.5 }, outside: false },
      { car: 1, span: { track: 'room', from: 0, to: 3.5 }, outside: false },
      { car: 1, span: { track: 'path block', from: 0, to: 6 }, outside: true },
      { car: 1, span: { track: 'before', from: 94.5, to: 100 }, outside: true },
    ]);
  });

  it('draws nothing outside for a train that fits', () => {
    const stands = [{ track: 'room', from: 36, to: 100 }];

    expect(carPieces(stands, [], 4).some((piece) => piece.outside)).toBe(false);
  });
});

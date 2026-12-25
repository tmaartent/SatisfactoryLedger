import { FlightLine, flightLine } from './flight-line';

const at = (x: number, y: number) => ({ x, y, z: 0 });

const middleOf = ({ points }: FlightLine) => points[(points.length - 1) / 2];

const expectAt = ([latitude, longitude]: readonly [number, number], expected: number[]) => {
  expect(latitude).toBeCloseTo(expected[0]);
  expect(longitude).toBeCloseTo(expected[1]);
};

describe('flightLine', () => {
  it('runs from the home port to the paired port', () => {
    const { points } = flightLine(at(100, -50), at(300, 150));

    expectAt(points[0], [50, 100]);
    expectAt(points[points.length - 1], [-150, 300]);
  });

  it.each([
    ['east, so bows south', at(0, 0), at(200, 0), [-30, 100]],
    ['west, so bows north', at(200, 0), at(0, 0), [30, 100]],
    ['north, so bows east', at(0, 0), at(0, -200), [100, 30]],
  ])('bows 15%% of its length to the right of travel: it flies %s', (_, home, paired, middle) => {
    expectAt(middleOf(flightLine(home, paired)), middle);
  });

  it('keeps two ports flying to each other apart', () => {
    const there = middleOf(flightLine(at(0, 0), at(200, 0)));
    const back = middleOf(flightLine(at(200, 0), at(0, 0)));

    expect(Math.abs(there[0] - back[0])).toBeCloseTo(60);
  });

  it('has its arrow at the paired port, pointing the way the arc comes in on the screen', () => {
    const { arrow } = flightLine(at(0, 0), at(200, 0));

    expectAt(arrow.at, [0, 200]);
    expect(Math.atan2(arrow.towards.y, arrow.towards.x)).toBeCloseTo(Math.atan2(-60, 100));
  });
});

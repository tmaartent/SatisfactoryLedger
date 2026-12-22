import { markerColours } from './rails/rail-layer';
import { routeColours } from './route-colours';

const NearestHueApartDegrees = 25;

function hueOf(colour: string): number {
  const [red, green, blue] = [1, 3, 5].map((at) => parseInt(colour.slice(at, at + 2), 16) / 255);
  const high = Math.max(red, green, blue);
  const across = high - Math.min(red, green, blue);
  if (across === 0) return 0;
  const sixths =
    high === red
      ? (green - blue) / across
      : high === green
        ? (blue - red) / across + 2
        : (red - green) / across + 4;
  return (sixths * 60 + 360) % 360;
}

function huesApart(a: string, b: string): number {
  const apart = Math.abs(hueOf(a) - hueOf(b));
  return Math.min(apart, 360 - apart);
}

describe('the route colours', () => {
  const trains = Array.from({ length: 12 }, (_, index) => ({ id: `train ${index}` }));

  it('draws no train near the train station orange', () => {
    const colours = [...new Set(routeColours(trains).values())];
    expect(colours.length).toBeGreaterThan(1);
    for (const colour of colours)
      expect(huesApart(colour, markerColours.station)).toBeGreaterThanOrEqual(
        NearestHueApartDegrees,
      );
  });
});

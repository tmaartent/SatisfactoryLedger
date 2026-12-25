import { Position } from '../../shared/display';
import { fromMetres } from '../map/map-model';
import { pickedColour } from '../route-colours';

type MapPoint = [number, number];

export interface FlightLine {
  readonly points: MapPoint[];
  readonly arrow: { readonly at: MapPoint; readonly towards: { x: number; y: number } };
}

const BowOfTheLength = 0.15;
const Steps = 32;
const WithoutARisk = '#ffffff';

export function flightLine(home: Position, pairedWith: Position): FlightLine {
  const [from, to] = [fromMetres(home), fromMetres(pairedWith)];
  const [north, east] = [to[0] - from[0], to[1] - from[1]];
  const control: MapPoint = [
    (from[0] + to[0]) / 2 - east * BowOfTheLength * 2,
    (from[1] + to[1]) / 2 + north * BowOfTheLength * 2,
  ];
  const along = (step: number, axis: 0 | 1) => {
    const t = step / Steps;
    return (1 - t) ** 2 * from[axis] + 2 * t * (1 - t) * control[axis] + t ** 2 * to[axis];
  };
  return {
    points: Array.from({ length: Steps + 1 }, (_, step) => [along(step, 0), along(step, 1)]),
    arrow: { at: to, towards: { x: to[1] - control[1], y: control[0] - to[0] } },
  };
}

export const flightLineColour = (chosen: boolean): string => (chosen ? pickedColour : WithoutARisk);

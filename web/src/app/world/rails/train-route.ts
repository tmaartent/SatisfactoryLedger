import { routeColours } from '../route-colours';
import { Train } from './rails';
import { trainName } from './train-name';

export interface TrainRoute {
  readonly id: string;
  readonly colour: string;
  readonly name: string;
  readonly tracks: ReadonlySet<string>;
  readonly waitCycleTracks: ReadonlySet<string>;
  readonly stops: ReadonlyMap<string, readonly number[]>;
}

export function tracksOf(train: Train): ReadonlySet<string> {
  return new Set(train.legs.flatMap((leg) => leg.tracks));
}

function routeOf(train: Train, colour: string): TrainRoute {
  const stops = new Map<string, number[]>();
  train.stops.forEach(({ trainStation }, index) => {
    if (trainStation)
      stops.set(trainStation.station, [...(stops.get(trainStation.station) ?? []), index + 1]);
  });
  const waitCycles = train.risks.filter(({ kind }) => kind === 'waitCycle');
  return {
    id: train.id,
    colour,
    name: trainName(train.name),
    tracks: tracksOf(train),
    waitCycleTracks: new Set(waitCycles.flatMap(({ tracks }) => tracks)),
    stops,
  };
}

export function routesOf(allTrains: readonly Train[], trains: readonly string[]): TrainRoute[] {
  const colours = routeColours(allTrains);
  return trains.flatMap((id) =>
    allTrains
      .filter((train) => train.id === id)
      .map((train) => routeOf(train, colours.get(id) ?? '')),
  );
}

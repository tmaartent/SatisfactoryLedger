import { VehicleResponse } from '../../api/models/vehicle-response';

export interface VehicleRoute {
  readonly colour: string;
  readonly name: string;
  readonly paths: ReadonlySet<string>;
  readonly stops: ReadonlyMap<string, readonly number[]>;
}

export function routeOf(vehicle: VehicleResponse, colour: string, name: string): VehicleRoute {
  const stops = new Map<string, number[]>();
  vehicle.stops.forEach(({ station }, index) => {
    if (station) stops.set(station, [...(stops.get(station) ?? []), index + 1]);
  });
  return {
    colour,
    name,
    paths: new Set(vehicle.legs.flatMap((leg) => leg.paths)),
    stops,
  };
}

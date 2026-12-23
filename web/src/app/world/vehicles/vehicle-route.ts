import { VehicleResponse } from '../../api/models/vehicle-response';
import { routeColours } from '../route-colours';
import { vehicleName } from './vehicle-path-facts';

export interface VehicleRoute {
  readonly colour: string;
  readonly name: string;
  readonly paths: ReadonlySet<string>;
  readonly stops: ReadonlyMap<string, readonly number[]>;
}

function routeOf(vehicle: VehicleResponse, colour: string): VehicleRoute {
  const stops = new Map<string, number[]>();
  vehicle.stops.forEach(({ station }, index) => {
    if (station) stops.set(station, [...(stops.get(station) ?? []), index + 1]);
  });
  return {
    colour,
    name: vehicleName(vehicle),
    paths: new Set(vehicle.legs.flatMap((leg) => leg.paths)),
    stops,
  };
}

export function routesOf(
  fleet: readonly VehicleResponse[],
  vehicles: readonly string[],
): VehicleRoute[] {
  const colours = routeColours(fleet);
  return vehicles.flatMap((id) =>
    fleet
      .filter((vehicle) => vehicle.id === id)
      .map((vehicle) => routeOf(vehicle, colours.get(id) ?? '')),
  );
}

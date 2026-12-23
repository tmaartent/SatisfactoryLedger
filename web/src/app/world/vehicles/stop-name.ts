import { MapTruckStation } from '../../api/models/map-truck-station';
import { truckStationName } from './vehicle-path-facts';

const NoStation = 'a path node without a truck station';

export type StopName = (station: string | null) => string;

export function stopNames(stations: readonly MapTruckStation[]): StopName {
  const byId = new Map(stations.map((station) => [station.id, station]));
  return (id) => {
    const station = id === null ? undefined : byId.get(id);
    return station ? truckStationName(station) : NoStation;
  };
}

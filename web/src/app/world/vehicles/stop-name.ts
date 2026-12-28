import { VehicleStopResponse } from '../../api/models/vehicle-stop-response';
import { truckStationName } from './vehicle-path-facts';

const NoStation = 'a path node without a truck station';

export const stopName = (stop: VehicleStopResponse): string =>
  stop.station === null ? NoStation : truckStationName(stop);

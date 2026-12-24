import { MapTruckStation } from '../../api/models/map-truck-station';
import { VehicleLegProblem } from '../../api/models/vehicle-leg-problem';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { ListedVehicle } from './vehicle-listing';
import { stopNames } from './stop-name';
import { fuelHandedOut, savedPlaceText } from './vehicle-path-facts';
import { VehicleRiskFacts, vehicleRiskFacts } from './vehicle-risk-facts';

export interface VehicleDetails {
  readonly id: string;
  readonly name: string;
  readonly kind: string;
  readonly error: string | null;
  readonly savedPlace: string | null;
  readonly stops: readonly string[];
  readonly unpredictable: readonly string[];
  readonly risks: readonly VehicleRiskFacts[];
  readonly routeLength: string;
  readonly roundTrip: string;
  readonly fuel: string;
  readonly refuelsAt: readonly string[];
}

const whyNotPredicted: Record<VehicleLegProblem, string> = {
  tie: 'two ways of equal length, so not predicted',
  noWay: 'no way there',
};

function routeLengthText(vehicle: VehicleResponse): string {
  if (vehicle.routeLengthMetres !== null) return `${vehicle.routeLengthMetres.toFixed(1)} m`;
  if (vehicle.stops.length < 2) return 'none: it has fewer than two stops';
  return 'not known: a leg has no predicted way';
}

export interface VehicleDetailsOf {
  vehicle: VehicleResponse;
  listed: ListedVehicle;
  fleet: VehiclesResponse;
  stations: readonly MapTruckStation[];
  itemName: (item: string) => string;
  stoodInTheArea: boolean | null;
}

export function vehicleDetails(of: VehicleDetailsOf): VehicleDetails {
  const { vehicle, listed, fleet, stations, itemName, stoodInTheArea } = of;
  const byId = new Map(stations.map((station) => [station.id, station]));
  const stationName = stopNames(stations);
  const stops = vehicle.stops.map((stop) => stationName(stop.station));
  return {
    id: vehicle.id,
    name: listed.name,
    kind: listed.kind,
    error: listed.error,
    savedPlace: stoodInTheArea === null ? null : savedPlaceText(stoodInTheArea),
    stops,
    unpredictable: vehicle.legs.flatMap((leg, index) =>
      leg.problem
        ? [
            `${stops[index]} → ${stops[(index + 1) % stops.length]}: ${whyNotPredicted[leg.problem]}`,
          ]
        : [],
    ),
    risks: vehicle.risks.map((risk) => vehicleRiskFacts(fleet, risk, stationName, itemName)),
    routeLength: routeLengthText(vehicle),
    roundTrip:
      vehicle.roundTripSeconds === null
        ? 'not known: no truck station on its route has timed two of its docks'
        : `${vehicle.roundTripSeconds.toFixed(1)} s`,
    fuel: vehicle.fuel ? itemName(vehicle.fuel) : 'none',
    refuelsAt: vehicle.refuelsAt.map((id) => {
      const station = byId.get(id);
      return station?.refuelling === 'known'
        ? `${stationName(id)}, which hands out ${fuelHandedOut(station, itemName)}`
        : stationName(id);
    }),
  };
}

import { VehicleRiskOrder } from '../../api/models/vehicle-risk-order';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { numberText } from '../risk-number';
import { place } from '../risks/place';
import { kindOf } from '../risks/risk-kind';
import { onNoPath } from './path-design';
import { StopName } from './stop-name';
import { routesOf, VehicleRoute } from './vehicle-route';

export interface VehicleRiskFacts {
  readonly risk: VehicleRiskResponse;
  readonly order: string;
  readonly title: string;
  readonly summary: string;
  readonly about: string | null;
  readonly place: string;
  readonly numbers: readonly string[];
  readonly routes: readonly VehicleRoute[];
  readonly sharedBy: string | null;
}

const orderTitles: Record<VehicleRiskOrder, string> = {
  stopsTheVehicle: 'Stops the vehicle',
  stopsLaterOrCanLock: 'Stops the vehicle later, or can lock',
  delays: 'Delays the vehicle',
};

type NamesOf = (vehicles: readonly string[]) => string[];

function waitingInTurn(waits: VehicleRiskResponse['waits'], stopName: StopName, namesOf: NamesOf) {
  const steps = waits.map(
    ({ stop, vehicles }) => `${namesOf(vehicles).join(' or ')} at ${stopName(stop.station)}`,
  );
  return `${steps[0]} waits for ${[...steps.slice(1), steps[0]].join(', which waits for ')}`;
}

function aboutText(
  { from, stop, fluidStation, waits, docking, heldUp }: VehicleRiskResponse,
  stopName: StopName,
  namesOf: NamesOf,
) {
  if (waits.length > 0) return waitingInTurn(waits, stopName, namesOf);
  if (heldUp.length > 0)
    return `docking there: ${namesOf(docking).join(', ')}; held up: ${namesOf(heldUp).join(', ')}`;
  if (from && stop) return `${stopName(from.station)} → ${stopName(stop.station)}`;
  if (fluidStation === null) return null;
  return fluidStation
    ? 'a fluid truck station for a solid vehicle'
    : 'a solid truck station for a fluid truck';
}

function placeText({ stop, position }: VehicleRiskResponse, stopName: StopName): string {
  if (!stop) return place('The vehicle', null, 'it has no stops');
  return place(stop.station ? stopName(stop.station) : 'Path node', position, onNoPath);
}

export function vehicleRiskFacts(
  answer: VehiclesResponse,
  risk: VehicleRiskResponse,
  stopName: StopName,
): VehicleRiskFacts {
  const kind = kindOf(answer.vehicleRiskKinds, risk);
  const routes = routesOf(answer.vehicles, risk.vehicles);
  const namesOf = (vehicles: readonly string[]) =>
    routesOf(answer.vehicles, vehicles).map(({ name }) => name);
  return {
    risk,
    order: kind ? orderTitles[kind.order] : '',
    title: kind?.title ?? risk.kind,
    summary: kind?.summary ?? '',
    about: aboutText(risk, stopName, namesOf),
    place: placeText(risk, stopName),
    numbers: risk.numbers.map(numberText),
    routes,
    sharedBy: routes.length > 1 ? routes.map(({ name }) => name).join(', ') : null,
  };
}

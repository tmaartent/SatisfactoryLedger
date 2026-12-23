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
};

function aboutText({ from, stop, fluidStation }: VehicleRiskResponse, stopName: StopName) {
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
  return {
    risk,
    order: kind ? orderTitles[kind.order] : '',
    title: kind?.title ?? risk.kind,
    summary: kind?.summary ?? '',
    about: aboutText(risk, stopName),
    place: placeText(risk, stopName),
    numbers: risk.numbers.map(numberText),
    routes,
    sharedBy: routes.length > 1 ? routes.map(({ name }) => name).join(', ') : null,
  };
}

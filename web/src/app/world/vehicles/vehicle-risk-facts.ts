import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehicleRiskOrder } from '../../api/models/vehicle-risk-order';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { FuelStopResponse } from '../../api/models/fuel-stop-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { perMinute } from '../../shared/display';
import { numberText } from '../risk-number';
import { place } from '../risks/place';
import { ConcernedList } from '../risks/risk-details';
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
  readonly vehicles: readonly VehicleRoute[];
  readonly concerned: ConcernedList;
  readonly sharedBy: string | null;
}

const orderTitles: Record<VehicleRiskOrder, string> = {
  stopsTheVehicle: 'Stops the vehicle',
  stopsLaterOrCanLock: 'Stops the vehicle later, or can lock',
  delays: 'Delays the vehicle',
};

type ItemName = (item: string) => string;

type NamesOf = (vehicles: readonly string[]) => string[];

function waitingInTurn(waits: VehicleRiskResponse['waits'], stopName: StopName, namesOf: NamesOf) {
  const steps = waits.map(
    ({ stop, vehicles }) => `${namesOf(vehicles).join(' or ')} at ${stopName(stop.station)}`,
  );
  return `${steps[0]} waits for ${[...steps.slice(1), steps[0]].join(', which waits for ')}`;
}

function fuelAndStops({ fuel, stops }: VehicleResponse, stopName: StopName, itemName: ItemName) {
  const names = stops.map(({ station }) => stopName(station)).join(', ');
  return `fuel: ${fuel ? itemName(fuel) : 'none'}; stops: ${names}`;
}

function needAndSupply(
  { fuel, shares }: FuelStopResponse,
  numbers: VehicleRiskResponse['numbers'],
  itemName: ItemName,
  namesOf: NamesOf,
) {
  const shared = shares.map(
    (share) => `${namesOf([share.vehicle]).join()} ${perMinute(share.perMinute)}`,
  );
  const rates = numbers.map(({ name, value }) => `${name} ${perMinute(value)}`);
  return `${itemName(fuel)}: ${rates.join(', ')}; shares: ${shared.join(', ')}`;
}

function aboutText(
  { from, stop, fluidStation, waits, docking, heldUp, fuelStop, numbers }: VehicleRiskResponse,
  stopName: StopName,
  itemName: ItemName,
  namesOf: NamesOf,
) {
  if (fuelStop) return needAndSupply(fuelStop, numbers, itemName, namesOf);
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
  itemName: ItemName,
): VehicleRiskFacts {
  const kind = kindOf(answer.vehicleRiskKinds, risk);
  const vehicles = routesOf(answer.vehicles, risk.vehicles);
  const withoutFuel =
    risk.kind === 'noFuelOnTheRoute'
      ? answer.vehicles.find(({ id }) => risk.vehicles.includes(id))
      : undefined;
  const namesOf = (vehicles: readonly string[]) =>
    routesOf(answer.vehicles, vehicles).map(({ name }) => name);
  return {
    risk,
    order: kind ? orderTitles[kind.order] : '',
    title: kind?.title ?? risk.kind,
    summary: kind?.summary ?? '',
    about: withoutFuel
      ? fuelAndStops(withoutFuel, stopName, itemName)
      : aboutText(risk, stopName, itemName, namesOf),
    place: placeText(risk, stopName),
    numbers: risk.fuelStop ? [] : risk.numbers.map(numberText),
    vehicles,
    concerned: { label: 'Vehicles it concerns', those: vehicles },
    sharedBy: vehicles.length > 1 ? vehicles.map(({ name }) => name).join(', ') : null,
  };
}

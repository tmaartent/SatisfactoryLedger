import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { VehiclePathType } from '../../api/models/vehicle-path-type';
import { VehicleType } from '../../api/models/vehicle-type';
import { TooltipText } from '../marks-on-the-map';
import { PathLooks } from './path-looks';

export interface PathVerdictFacts {
  vehicle: string;
  verdict: string;
  virtualLength: string;
}

export interface VehiclePathFacts {
  id: string;
  type: string;
  network: string;
  legacy: boolean;
  verdicts: PathVerdictFacts[];
}

export const legacyText =
  "Legacy path: made from a route recorded before 1.2, so it can't be edited";
export const notJudgedText = 'The game has neither judged nor measured this path';

const typeNames: Record<VehiclePathType, string> = {
  universal: 'Universal vehicle path',
  truck: 'Truck path',
  tractor: 'Tractor path',
  explorer: 'Explorer vehicle path',
  factoryCart: 'Factory cart vehicle path',
};

export const vehicleTypeNames: Record<VehicleType, string> = {
  truck: 'Truck',
  fluidTruck: 'Fluid truck',
  tractor: 'Tractor',
  explorer: 'Explorer',
  factoryCart: 'Factory cart',
};

const verdictText = (verdict: string): string =>
  verdict === 'Valid' ? 'can drive it' : verdict.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();

export function vehiclePathFacts(path: MapVehiclePath, looks: PathLooks): VehiclePathFacts {
  return {
    id: path.id,
    type: typeNames[path.type],
    network: looks.network(path.id),
    legacy: path.legacy,
    verdicts: path.verdicts.map((verdict) => ({
      vehicle: vehicleTypeNames[verdict.vehicle],
      verdict: verdictText(verdict.verdict),
      virtualLength: `${verdict.virtualLengthMetres.toFixed(2)} m`,
    })),
  };
}

export function vehiclePathText(path: MapVehiclePath, looks: PathLooks): TooltipText {
  const { type, network, legacy, verdicts } = vehiclePathFacts(path, looks);
  const judged = verdicts.map(
    ({ vehicle, verdict, virtualLength }) =>
      `${vehicle}: ${verdict}, ${virtualLength} virtual length`,
  );
  return {
    title: type,
    status: null,
    lines: [
      network,
      ...(legacy ? [legacyText] : []),
      ...(judged.length > 0 ? judged : [notJudgedText]),
    ],
  };
}

export const fuelHandedOut = (
  station: MapTruckStation,
  itemName: (item: string) => string,
): string => `${station.fuelPerMinute} ${station.fuel ? itemName(station.fuel) : 'fuel'} a minute`;

function fuelText(station: MapTruckStation, itemName: (item: string) => string): string {
  switch (station.refuelling) {
    case 'known':
      return `Hands out ${fuelHandedOut(station, itemName)}`;
    case 'notKnown':
      return "What it hands out isn't known: a vehicle that stops here hasn't docked there often enough yet";
    case 'noVehicleRefuels':
      return 'No vehicle refuels here';
  }
}

export const truckStationName = (station: MapTruckStation): string =>
  station.name || (station.fluid ? 'Fluid truck station' : 'Truck station');

export function truckStationText(
  station: MapTruckStation,
  looks: PathLooks,
  itemName: (item: string) => string,
): TooltipText {
  const vehicles = station.vehicles.map(
    (vehicle) => vehicle.name || vehicleTypeNames[vehicle.type],
  );
  return {
    title: truckStationName(station),
    status: null,
    lines: [
      `${station.unloads ? 'Unloads' : 'Loads'} · ${station.fluid ? 'Fluid' : 'Solid'}`,
      fuelText(station, itemName),
      vehicles.length > 0
        ? `Vehicles that stop here: ${vehicles.join(', ')}`
        : 'No vehicle that drives by itself stops here',
      looks.network(station.id),
    ],
  };
}

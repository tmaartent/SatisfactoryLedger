import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { PathVerdictResponse } from '../../api/models/path-verdict-response';
import { VehiclePathType } from '../../api/models/vehicle-path-type';
import { VehicleType } from '../../api/models/vehicle-type';
import { TooltipText } from '../marks-on-the-map';
import { PathLooks } from './path-looks';

export interface VehiclePathFacts {
  id: string;
  type: string;
  lines: string[];
}

const legacyText = "Legacy path: made from a route recorded before 1.2, so it can't be edited";
const notJudgedText = 'The game has neither judged nor measured this path';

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

function averageLength(verdicts: PathVerdictResponse[]): string {
  const total = verdicts.reduce((sum, { virtualLengthMetres }) => sum + virtualLengthMetres, 0);
  return `Average length: ${(total / verdicts.length).toFixed(1)} m`;
}

function drivableText(verdicts: PathVerdictResponse[]): string[] {
  if (verdicts.length === 0) return [notJudgedText];
  const drivable = verdicts.filter(({ verdict }) => verdict === 'Valid');
  if (drivable.length === 0) return ['No vehicle can drive it', averageLength(verdicts)];
  const vehicles = drivable.map(({ vehicle }) => vehicleTypeNames[vehicle]);
  return [`Vehicles that can drive it: ${vehicles.join(', ')}`, averageLength(drivable)];
}

export function vehiclePathFacts(path: MapVehiclePath, looks: PathLooks): VehiclePathFacts {
  return {
    id: path.id,
    type: typeNames[path.type],
    lines: [
      looks.network(path.id),
      ...(path.legacy ? [legacyText] : []),
      ...drivableText(path.verdicts),
    ],
  };
}

export function vehiclePathText(path: MapVehiclePath, looks: PathLooks): TooltipText {
  const { type, lines } = vehiclePathFacts(path, looks);
  return { title: type, status: null, lines };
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

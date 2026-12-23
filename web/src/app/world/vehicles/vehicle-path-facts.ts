import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { PathVerdictResponse } from '../../api/models/path-verdict-response';
import { VehiclePathType } from '../../api/models/vehicle-path-type';
import { VehicleType } from '../../api/models/vehicle-type';
import { describeContents } from '../map/map-model';
import { TooltipText } from '../marks-on-the-map';

export interface VehiclePathFacts {
  id: string;
  type: string;
  lines: string[];
}

const legacyText = "Legacy path: made from a route recorded before 1.2, so it can't be edited";
const unusedText = 'No vehicle stops anywhere on this path or the paths connected to it';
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

export const vehicleName = ({ name }: { name: string }): string => name || 'Unnamed';

export const savedVehicleText = (vehicle: {
  name: string;
  kind: string;
  error: string | null;
}): TooltipText => ({
  title: vehicle.name,
  status: null,
  lines: [vehicle.kind, vehicle.error ?? [], 'Stood here when the game was saved'].flat(),
});

export const savedPlaceText = (stoodInTheArea: boolean): string =>
  `Stood ${stoodInTheArea ? 'in' : 'outside'} this area when the game was saved`;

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

export function vehiclePathFacts(path: MapVehiclePath): VehiclePathFacts {
  return {
    id: path.id,
    type: typeNames[path.type],
    lines: [
      ...(path.legacy ? [legacyText] : []),
      ...(path.unused ? [unusedText] : []),
      ...drivableText(path.verdicts),
    ],
  };
}

export function vehiclePathText(path: MapVehiclePath): TooltipText {
  const { type, lines } = vehiclePathFacts(path);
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
      return "How much fuel it hands out isn't known: a vehicle that stops here hasn't docked there often enough yet";
    case 'noVehicleRefuels':
      return 'No vehicle refuels here';
  }
}

export const truckStationName = (station: MapTruckStation): string =>
  station.name || (station.fluid ? 'Fluid truck station' : 'Truck station');

function cargoText(station: MapTruckStation, itemName: (item: string) => string): string {
  const does = station.unloads ? 'Unloads' : 'Loads';
  const form = station.fluid ? 'Fluid' : 'Solid';
  return station.cargo.length > 0
    ? `${does} ${station.cargo.map(itemName).join(', ')} · ${form}`
    : `${does} · ${form} · no cargo seen in the save`;
}

function fuelInSlotText(fuels: string[], itemName: (item: string) => string): string {
  return fuels.length > 0
    ? `Fuel in its slot: ${fuels.map(itemName).join(', ')}`
    : 'No fuel in its slot';
}

export function truckStationLines(
  station: MapTruckStation,
  itemName: (item: string) => string,
  burns = fuelText(station, itemName),
): string[] {
  const vehicles = station.vehicles.map(
    (vehicle) => vehicle.name || vehicleTypeNames[vehicle.type],
  );
  return [
    cargoText(station, itemName),
    ...(station.holds
      ? [
          `Held at the save${station.fluid ? ' (m³)' : ''}: ${describeContents(station.holds, itemName)}`,
        ]
      : []),
    ...(station.fuelInSlot ? [fuelInSlotText(station.fuelInSlot, itemName)] : []),
    burns,
    vehicles.length > 0
      ? `Vehicles that stop here: ${vehicles.join(', ')}`
      : 'No vehicle that drives by itself stops here',
  ];
}

export function truckStationText(
  station: MapTruckStation,
  itemName: (item: string) => string,
): TooltipText {
  return {
    title: truckStationName(station),
    status: null,
    lines: truckStationLines(station, itemName),
  };
}

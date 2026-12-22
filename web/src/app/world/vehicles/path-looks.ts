import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { VehiclePathCondition } from '../../api/models/vehicle-path-condition';

export type PathKind = VehiclePathCondition | 'legacy';

export interface PathLook {
  colour: string;
  dashes: string | null;
  kind: PathKind;
  unused: boolean;
}

export interface PathKey {
  key: PathKind | 'unused';
  text: string;
  look: PathLook;
}

export interface StationLook {
  letter: 'L' | 'U';
  colour: string;
  form: 'solid' | 'fluid';
  refuels: boolean;
}

export interface StationKey {
  text: string;
  colour: string;
  fuelMark: boolean;
}

export interface PathLooks {
  readonly keys: readonly PathKey[];
  readonly stationKeys: readonly StationKey[];
  readonly legend: string;
  of(path: string): PathLook;
  station(station: string): StationLook;
  network(pathOrStation: string): string;
}

const gameColours: Record<VehiclePathCondition, { used: string; faded: string }> = {
  connected: { used: '#2f9bff', faded: '#2b5a85' },
  intersecting: { used: '#4cd964', faded: '#35733f' },
  looseEnd: { used: '#ffd60a', faded: '#857420' },
  invalid: { used: '#ff3b30', faded: '#85332e' },
};

const legacyLook: PathLook = { colour: '#9575cd', dashes: '6 4', kind: 'legacy', unused: false };

const lookOf = (kind: PathKind, unused: boolean): PathLook =>
  kind === 'legacy'
    ? legacyLook
    : {
        colour: gameColours[kind][unused ? 'faded' : 'used'],
        dashes: unused ? '4 4' : null,
        kind,
        unused,
      };

const stationColours = { solid: '#8d6e63', fluid: '#4fc3f7', fuelMark: '#ffb300' };

const fuelMarkKey: StationKey = {
  text: 'Fuel mark: a vehicle refuels here',
  colour: stationColours.fuelMark,
  fuelMark: true,
};

const stationKeyTexts = {
  solid: 'Truck station: L loads, U unloads',
  fluid: 'Fluid truck station: L loads, U unloads',
};

const formOf = (station: MapTruckStation): StationLook['form'] =>
  station.fluid ? 'fluid' : 'solid';

const refuels = (station: MapTruckStation): boolean => station.refuelling === 'known';

const keyTexts: Record<PathKey['key'], string> = {
  connected: 'Vehicle path connected at both ends',
  intersecting: 'Intersecting vehicle path',
  looseEnd: 'Vehicle path with a loose end',
  invalid: "Invalid vehicle path (not every vehicle it's meant for can drive it)",
  legacy: 'Legacy path (made from a route recorded before 1.2)',
  unused: 'Path on an unused vehicle path network (no vehicle stops on it)',
};

const kindOf = (path: MapVehiclePath): PathKind => (path.legacy ? 'legacy' : path.condition);

const lookOfPath = (path: MapVehiclePath): PathLook => lookOf(kindOf(path), path.unused);

const plural = (count: number, one: string, many = `${one}s`): string =>
  `${count} ${count === 1 ? one : many}`;

export function pathLooks(
  paths: readonly MapVehiclePath[],
  stations: readonly MapTruckStation[] = [],
): PathLooks {
  const onNetworks = [...paths, ...stations];
  const byId = new Map(onNetworks.map((piece) => [piece.id, piece]));
  const pathById = new Map(paths.map((path) => [path.id, path]));
  const stationById = new Map(stations.map((station) => [station.id, station]));
  const networks = Math.max(0, ...onNetworks.map((piece) => piece.vehiclePathNetwork + 1));
  const unusedNetworks = new Set(
    onNetworks.filter((piece) => piece.unused).map((piece) => piece.vehiclePathNetwork),
  ).size;
  const forms = new Set(stations.map(formOf));
  const present = new Set<PathKey['key']>([
    ...paths.map(kindOf),
    ...(paths.some((path) => lookOfPath(path).unused) ? ['unused' as const] : []),
  ]);
  const order: PathKey['key'][] = [
    'connected',
    'intersecting',
    'looseEnd',
    'invalid',
    'legacy',
    'unused',
  ];
  return {
    keys: order
      .filter((key) => present.has(key))
      .map((key) => ({
        key,
        text: keyTexts[key],
        look: key === 'unused' ? lookOf('connected', true) : lookOf(key, false),
      })),
    stationKeys: [
      ...(['solid', 'fluid'] as const)
        .filter((form) => forms.has(form))
        .map((form) => ({
          text: stationKeyTexts[form],
          colour: stationColours[form],
          fuelMark: false,
        })),
      ...(stations.some(refuels) ? [fuelMarkKey] : []),
    ],
    legend:
      plural(paths.length, 'vehicle path') +
      (stations.length > 0 ? ` and ${plural(stations.length, 'truck station')}` : '') +
      ` in ${plural(networks, 'vehicle path network')}` +
      (unusedNetworks > 0 ? `, ${unusedNetworks} unused` : ''),
    of: (id) => {
      const path = pathById.get(id);
      return path ? lookOfPath(path) : lookOf('connected', false);
    },
    station: (id) => {
      const station = stationById.get(id);
      const form = station ? formOf(station) : 'solid';
      return {
        letter: station?.unloads ? 'U' : 'L',
        colour: stationColours[form],
        form,
        refuels: station ? refuels(station) : false,
      };
    },
    network: (id) => {
      const piece = byId.get(id);
      return piece
        ? `Vehicle path network ${piece.vehiclePathNetwork + 1} of ${networks}` +
            (piece.unused ? ', unused: no vehicle stops on it' : '')
        : '';
    },
  };
}

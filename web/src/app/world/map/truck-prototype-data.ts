// PROTOTYPE (#385), throwaway: made-up vehicle paths, truck stations and vehicles for truck-prototype.ts. Our save
// reader doesn't read trucks yet; these are shaped after the research (#380, #381, #382) and the terms (#384).
// Positions are metres from Origin, x east and y south, as the game's. Branch prototype/truck-map only.

export type Point = readonly [number, number];

/** Where the example network sits in the world (metres): an empty square beside Desert Start's main factory. */
export const Origin: Point = [3000, -1000];

export function toLatLng([x, y]: Point): [number, number] {
  return [-(Origin[1] + y), Origin[0] + x];
}

export type PathType = 'universal' | 'truck' | 'tractor' | 'explorer' | 'factory cart';

export const PathTypeNames: Record<PathType, string> = {
  universal: 'Universal path',
  truck: 'Truck path',
  tractor: 'Tractor path',
  explorer: 'Explorer path',
  'factory cart': 'Factory Cart path',
};

export interface Segment {
  id: string;
  type: PathType;
  points: Point[];
  /** Vehicle kinds the game's saved verdict says can't drive it, with why. */
  invalidFor?: { kinds: VehicleKind[]; why: string };
  legacy?: boolean;
  /** No vehicle's route uses it. */
  unused?: boolean;
}

export const Segments: Segment[] = [
  {
    id: 's1',
    type: 'universal',
    points: [
      [0, 0],
      [200, 0],
      [400, 0],
    ],
  },
  {
    id: 's2',
    type: 'universal',
    points: [
      [400, 0],
      [800, 0],
    ],
  },
  {
    id: 's3',
    type: 'universal',
    points: [
      [800, 0],
      [800, 400],
    ],
  },
  {
    id: 's3a',
    type: 'truck',
    points: [
      [800, 0],
      [830, 40],
      [870, 120],
      [870, 200],
      [870, 280],
      [830, 360],
      [800, 400],
    ],
  },
  {
    id: 's4',
    type: 'universal',
    points: [
      [800, 400],
      [400, 400],
    ],
  },
  {
    id: 's4a',
    type: 'truck',
    points: [
      [800, 400],
      [760, 432],
      [700, 444],
      [600, 444],
      [500, 444],
      [440, 430],
      [412, 404],
    ],
  },
  {
    id: 's5',
    type: 'universal',
    points: [
      [400, 400],
      [0, 400],
    ],
  },
  {
    id: 's5a',
    type: 'universal',
    points: [
      [400, 400],
      [360, 440],
      [300, 470],
      [200, 470],
      [100, 470],
      [40, 440],
      [0, 400],
    ],
  },
  {
    id: 's6',
    type: 'universal',
    points: [
      [0, 400],
      [0, 0],
    ],
  },
  {
    id: 's6x',
    type: 'tractor',
    points: [
      [0, 400],
      [-60, 320],
      [-110, 200],
      [-60, 80],
      [0, 0],
    ],
    invalidFor: {
      kinds: ['truck', 'fluid truck'],
      why: 'Terrain too steep: 47° (a truck takes up to 40°)',
    },
  },
  {
    id: 's7',
    type: 'universal',
    points: [
      [400, 0],
      [396, 40],
      [396, 360],
      [400, 400],
    ],
  },
  {
    id: 's8',
    type: 'universal',
    points: [
      [400, 400],
      [404, 360],
      [404, 40],
      [400, 0],
    ],
  },
  {
    id: 's9',
    type: 'universal',
    points: [
      [800, 0],
      [900, -40],
      [960, -40],
    ],
  },
  {
    id: 'legacy',
    type: 'universal',
    legacy: true,
    points: [
      [-260, 150],
      [-40, 150],
      [-40, 250],
      [-260, 250],
      [-260, 150],
    ],
  },
  {
    id: 'u1',
    type: 'truck',
    unused: true,
    points: [
      [300, 620],
      [400, 620],
      [500, 620],
      [500, 720],
    ],
  },
  {
    id: 'u2',
    type: 'truck',
    unused: true,
    points: [
      [500, 720],
      [400, 720],
      [300, 720],
      [300, 620],
    ],
  },
  {
    id: 'u3',
    type: 'truck',
    unused: true,
    points: [
      [500, 720],
      [560, 760],
    ],
  },
];

/** Stretches where the game cuts overlapping path blocks: a vehicle reserves them all before it goes in. */
export const Intersections: { id: string; name: string; points: Point[] }[] = [
  {
    id: 'i-a',
    name: 'Intersection at the north-west corner',
    points: [
      [0, 30],
      [0, 0],
      [30, 0],
    ],
  },
  {
    id: 'i-b',
    name: 'Intersection at the north gate',
    points: [
      [370, 0],
      [430, 0],
    ],
  },
  {
    id: 'i-c',
    name: 'Intersection at the north-east corner',
    points: [
      [770, 0],
      [830, 40],
      [800, 30],
    ],
  },
  {
    id: 'i-d',
    name: 'Intersection at the south-east corner',
    points: [
      [800, 370],
      [800, 400],
      [770, 400],
    ],
  },
  {
    id: 'i-e',
    name: 'Intersection at the south gate',
    points: [
      [440, 400],
      [360, 400],
    ],
  },
  {
    id: 'i-f',
    name: 'Intersection at the south-west corner',
    points: [
      [30, 400],
      [0, 400],
      [0, 370],
    ],
  },
  {
    id: 'i-lanes',
    name: 'Two lanes counted as one',
    points: [
      [400, 30],
      [400, 370],
    ],
  },
];

export type StationMode = 'load' | 'unload';

export interface TruckStation {
  id: string;
  name: string;
  at: Point;
  form: 'solid' | 'fluid';
  mode: StationMode;
  holds: string[];
  /** The fuel in its fuel slot, and what it hands out per minute to each vehicle (the station screen's numbers). */
  fuel?: { item: string; perMinute: { vehicle: string; rate: number }[] };
  unused?: boolean;
}

export const Stations: TruckStation[] = [
  {
    id: 'iron',
    name: 'Iron Mine Load',
    at: [200, 0],
    form: 'solid',
    mode: 'load',
    holds: ['Iron Ore'],
  },
  {
    id: 'smelter',
    name: 'Smelter Unload',
    at: [870, 200],
    form: 'solid',
    mode: 'unload',
    holds: ['Iron Ore', 'Copper Ore'],
    fuel: {
      item: 'Packaged Fuel',
      perMinute: [
        { vehicle: 'iron-hauler', rate: 1.1 },
        { vehicle: 'copper-hauler', rate: 1.3 },
      ],
    },
  },
  {
    id: 'copper',
    name: 'Copper Load',
    at: [200, 470],
    form: 'solid',
    mode: 'load',
    holds: ['Copper Ore'],
  },
  { id: 'tank', name: 'Fuel Tank', at: [600, 444], form: 'fluid', mode: 'load', holds: ['Fuel'] },
  {
    id: 'quarry',
    name: 'Old Quarry',
    at: [400, 620],
    form: 'solid',
    mode: 'load',
    holds: ['Limestone'],
    unused: true,
  },
  {
    id: 'depot',
    name: 'Old Depot',
    at: [400, 720],
    form: 'solid',
    mode: 'unload',
    holds: [],
    unused: true,
  },
];

export type VehicleKind = 'truck' | 'fluid truck' | 'tractor' | 'explorer' | 'factory cart';

export const VehicleLengths: Record<VehicleKind, number> = {
  truck: 16,
  'fluid truck': 16,
  tractor: 8,
  explorer: 6,
  'factory cart': 3,
};

export interface Vehicle {
  id: string;
  name: string;
  kind: VehicleKind;
  colour: string;
  stops: string[];
  /** The route over one round of its stops, as path segments in order. */
  route: string[];
  /** The game's own autopilot error, read from the save. */
  gameSays?: string;
  tank: string;
  roundTrip?: string;
}

export const Vehicles: Vehicle[] = [
  {
    id: 'iron-hauler',
    name: 'Iron Hauler',
    kind: 'truck',
    colour: '#42a5f5',
    stops: ['iron', 'smelter'],
    route: ['s1', 's2', 's3a', 's4', 's5', 's6'],
    tank: 'Packaged Fuel',
    roundTrip: '2 min 40 s',
  },
  {
    id: 'night-shift',
    name: 'Night Shift',
    kind: 'truck',
    colour: '#ab47bc',
    stops: ['iron', 'smelter'],
    route: ['s1', 's2', 's3a', 's4', 's5', 's6'],
    gameSays: 'No fuel',
    tank: 'Turbofuel',
  },
  {
    id: 'copper-hauler',
    name: 'Copper Hauler',
    kind: 'truck',
    colour: '#ffa726',
    stops: ['copper', 'smelter'],
    route: ['s5a', 's6', 's1', 's2', 's3a', 's4'],
    tank: 'Packaged Fuel',
    roundTrip: '3 min 10 s',
  },
  {
    id: 'ore-tractor',
    name: 'Ore Tractor',
    kind: 'tractor',
    colour: '#66bb6a',
    stops: ['iron', 'copper'],
    route: ['s1', 's7', 's5a', 's6x'],
    tank: 'Coal',
    roundTrip: '2 min 05 s',
  },
  {
    id: 'fuel-runner',
    name: 'Fuel Runner',
    kind: 'fluid truck',
    colour: '#26c6da',
    stops: ['tank', 'smelter'],
    route: ['s4a', 's5', 's6', 's1', 's2', 's3a'],
    gameSays: 'Station unreachable',
    tank: 'Packaged Fuel',
  },
  {
    id: 'scout',
    name: 'Scout',
    kind: 'explorer',
    colour: '#ec407a',
    stops: ['copper'],
    route: [],
    gameSays: 'Too few stations',
    tank: 'Packaged Fuel',
  },
];

export type Family = 'path' | 'vehicle';

export type RiskKind =
  | 'lanes-too-close'
  | 'dead-end'
  | 'cant-drive'
  | 'legacy'
  | 'no-room'
  | 'too-few-stations'
  | 'through-station'
  | 'loads-nowhere'
  | 'wrong-form'
  | 'no-fuel'
  | 'wait-cycle';

export const RiskKinds: Record<
  RiskKind,
  { family: Family; title: string; summary: string; colour: string }
> = {
  'lanes-too-close': {
    family: 'path',
    title: 'Lanes so close they count as one',
    summary:
      'Two paths closer than a vehicle is wide overlap all along: only one vehicle at a time may use them.',
    colour: '#ff7043',
  },
  'dead-end': {
    family: 'path',
    title: 'Dead end',
    summary: 'A path that leads nowhere.',
    colour: '#bdbdbd',
  },
  'cant-drive': {
    family: 'path',
    title: 'A path some vehicles can’t drive',
    summary: 'The game’s verdict: too steep, too sharp a turn, no floor, or something in the way.',
    colour: '#e53935',
  },
  legacy: {
    family: 'path',
    title: 'Legacy path',
    summary: 'A route recorded before 1.2: the game doesn’t check it or reserve its crossings.',
    colour: '#7e57c2',
  },
  'no-room': {
    family: 'path',
    title: 'No room after an intersection',
    summary:
      'The next intersection starts before a vehicle is clear of this one, so both are reserved as one.',
    colour: '#ffca28',
  },
  'too-few-stations': {
    family: 'vehicle',
    title: 'Too few stations',
    summary: 'Its route holds fewer than two stations: autopilot won’t run.',
    colour: '#e53935',
  },
  'through-station': {
    family: 'vehicle',
    title: 'Station on its through path',
    summary: 'A vehicle docked here stops every vehicle behind it, also those that don’t stop.',
    colour: '#ffa000',
  },
  'loads-nowhere': {
    family: 'vehicle',
    title: 'Loads that go nowhere',
    summary: 'Every station on its route loads, or every one unloads: the cargo never moves.',
    colour: '#8d6e63',
  },
  'wrong-form': {
    family: 'vehicle',
    title: 'Station of the wrong form',
    summary: 'A fluid vehicle routed to a solid station, or the other way round: it can’t dock.',
    colour: '#29b6f6',
  },
  'no-fuel': {
    family: 'vehicle',
    title: 'No fuel on its route',
    summary: 'No station on its route hands out the fuel in its tank.',
    colour: '#d81b60',
  },
  'wait-cycle': {
    family: 'vehicle',
    title: 'Wait cycle through intersections',
    summary:
      'Vehicles each hold a block the other needs, and wait for one another until the game marks them Deadlocked.',
    colour: '#ef5350',
  },
};

export interface TruckRisk {
  id: string;
  kind: RiskKind;
  /** Where on the map; none for a risk of a whole route. */
  at?: Point;
  /** The path stretch it concerns, drawn while it's chosen. */
  segments?: string[];
  station?: string;
  vehicles: string[];
  heldUp?: string[];
  numbers: string;
  /** On a path no vehicle drives: listed only when asked for. */
  unused?: boolean;
}

export const Risks: TruckRisk[] = [
  {
    id: 'r1',
    kind: 'lanes-too-close',
    at: [400, 200],
    segments: ['s7', 's8'],
    vehicles: ['ore-tractor'],
    numbers: '8 m apart, a truck is 6.5 m wide: 340 m of one shared block',
  },
  {
    id: 'r2',
    kind: 'dead-end',
    at: [960, -40],
    segments: ['s9'],
    vehicles: [],
    numbers: '110 m from the north-east corner',
  },
  {
    id: 'r3',
    kind: 'cant-drive',
    at: [-110, 200],
    segments: ['s6x'],
    vehicles: [],
    numbers: 'Trucks, Fluid Trucks: terrain too steep, 47°. Valid for Tractors and Explorers.',
  },
  {
    id: 'r4',
    kind: 'legacy',
    at: [-260, 150],
    segments: ['legacy'],
    vehicles: [],
    numbers: 'crosses the steep bypass twice',
  },
  {
    id: 'r5',
    kind: 'no-room',
    at: [426, 416],
    segments: ['s4a'],
    vehicles: ['fuel-runner'],
    numbers: '14 m between the intersections; blocks are 32 m (twice a truck)',
  },
  {
    id: 'r6',
    kind: 'dead-end',
    at: [560, 760],
    segments: ['u3'],
    vehicles: [],
    numbers: '72 m past Old Depot',
    unused: true,
  },
  {
    id: 'r7',
    kind: 'too-few-stations',
    vehicles: ['scout'],
    numbers: 'One stop: Copper Load',
  },
  {
    id: 'r8',
    kind: 'through-station',
    at: [200, 0],
    station: 'iron',
    segments: ['s1'],
    vehicles: ['copper-hauler'],
    heldUp: ['copper-hauler', 'fuel-runner'],
    numbers: 'Iron Hauler and Night Shift dock here for at least 8 s',
  },
  {
    id: 'r9',
    kind: 'loads-nowhere',
    vehicles: ['ore-tractor'],
    numbers: 'Iron Mine Load and Copper Load both load',
  },
  {
    id: 'r10',
    kind: 'wrong-form',
    at: [870, 200],
    station: 'smelter',
    vehicles: ['fuel-runner'],
    numbers: 'Fluid Truck to Smelter Unload, a solid station',
  },
  {
    id: 'r11',
    kind: 'no-fuel',
    at: [870, 200],
    station: 'smelter',
    vehicles: ['night-shift'],
    numbers:
      'Its tank holds Turbofuel; Smelter Unload hands out Packaged Fuel, Replace Differing Fuel off',
  },
  {
    id: 'r12',
    kind: 'wait-cycle',
    at: [400, 0],
    segments: ['s1', 's7', 's5a'],
    vehicles: ['copper-hauler', 'ore-tractor'],
    heldUp: ['copper-hauler', 'ore-tractor'],
    numbers: 'Their loops cross at the north gate and the south gate',
  },
];

export const segment = (id: string) => Segments.find((s) => s.id === id)!;
export const station = (id: string) => Stations.find((s) => s.id === id)!;
export const vehicle = (id: string) => Vehicles.find((v) => v.id === id)!;
export const stationName = (id: string) => station(id).name;
export const vehicleNames = (ids: string[]) => ids.map((id) => vehicle(id).name).join(', ');

export function routeLength(v: Vehicle): number {
  let total = 0;
  for (const id of v.route) {
    const points = segment(id).points;
    for (let i = 1; i < points.length; i++) {
      total += Math.hypot(points[i][0] - points[i - 1][0], points[i][1] - points[i - 1][1]);
    }
  }
  return Math.round(total);
}

// PROTOTYPE (#265), throwaway: made-up example rail data. The save reader doesn't read rails yet, so nothing here
// comes from a save. Lives on the branch prototype/rail-map only, never merged.
//
// One rail network in local metres (x east, y south, as the game's axes), placed in the world at Origin, just west
// of the recorded "Development" world so both show in one view.

export const Origin = { x: 1150, y: -1700 }; // metres in the world

export type Point = [number, number]; // local metres

export interface Track {
  id: string;
  points: Point[];
  block: string;
}

export interface Block {
  id: string;
  name: string;
  path: boolean; // a path signal lets trains into it
  twoWay: boolean;
}

export interface Signal {
  id: string;
  kind: 'block' | 'path';
  at: Point;
  toward: Point; // a point it faces: the block it lets trains into lies that way
  into: string; // the block it faces
}

export interface Platform {
  kind: 'freight' | 'fluid' | 'empty';
  from: Point;
  to: Point;
}

export interface TrainStation {
  id: string;
  name: string;
  from: Point; // the station building, along its track
  to: Point;
  platforms: Platform[];
}

export interface BufferStop {
  at: Point;
  toward: Point; // the way the closed track runs out
}

export type Vehicle = 'locomotive' | 'locomotive (backwards)' | 'freight wagon' | 'fluid wagon';

export interface Train {
  id: string;
  name: string;
  vehicles: Vehicle[];
  stops: string[]; // train station ids, in order
  route: string[]; // prototype: the predicted route over one round of the timetable, as track ids
  colour: string;
}

export type RailRiskKind =
  'deadEnd' | 'noExitSignal' | 'longerThanPathBlockExit' | 'stationOnlyBackwards';

export interface RailRisk {
  id: string;
  kind: RailRiskKind;
  at: Point;
  tracks: string[];
  train?: string;
  text: string;
}

export const RiskKinds: Record<
  RailRiskKind,
  { title: string; summary: string; source: string; colour: string }
> = {
  deadEnd: {
    title: 'Dead end',
    summary: 'A track end joined to nothing and closed by no buffer stop.',
    source: 'Our check',
    colour: '#e53935',
  },
  noExitSignal: {
    title: 'Block has no exit signal',
    summary: 'A block with signals into it but none out: trains that enter it wait for ever.',
    source: "The game's signal error (RBV_NoExitSignals), worked out by us",
    colour: '#fb8c00',
  },
  longerThanPathBlockExit: {
    title: 'Train longer than the block after a path signal',
    summary:
      'A train that stops at the far signal with its tail still in the path block, holding the junction.',
    source: 'Our check, against the longest train whose timetable runs there',
    colour: '#8e24aa',
  },
  stationOnlyBackwards: {
    title: 'Train station reachable only facing backwards',
    summary:
      'The train reaches the station only tail first; only a two-headed train can drive that way.',
    source: 'Our check (the game: StationUnreachableWithSignals)',
    colour: '#1e88e5',
  },
};

export const Blocks: Block[] = [
  { id: 'b1', name: 'Iron Works and its turning loop', path: false, twoWay: true },
  { id: 'b2', name: 'West line', path: false, twoWay: true },
  { id: 'b3', name: 'Quarry junction', path: true, twoWay: true },
  { id: 'b4', name: 'Short block after the junction', path: false, twoWay: true },
  { id: 'b5', name: 'Middle line', path: false, twoWay: true },
  { id: 'b6', name: 'East line', path: false, twoWay: true },
  { id: 'b7', name: 'Copper Hill', path: true, twoWay: false },
  { id: 'b8', name: 'Quarry spur', path: false, twoWay: true },
];

export const Tracks: Track[] = [
  {
    id: 't-loop',
    block: 'b1',
    points: [
      [-80, 0],
      [-110, -30],
      [-150, -45],
      [-190, -32],
      [-208, 0],
      [-190, 32],
      [-150, 45],
      [-110, 30],
      [-80, 0],
    ],
  },
  {
    id: 't-iw-stem',
    block: 'b1',
    points: [
      [-48, 0],
      [-80, 0],
    ],
  },
  {
    id: 't-iw-platforms',
    block: 'b1',
    points: [
      [-16, 0],
      [-48, 0],
    ],
  },
  {
    id: 't-iw-station',
    block: 'b1',
    points: [
      [0, 0],
      [-16, 0],
    ],
  },
  {
    id: 't-m1',
    block: 'b1',
    points: [
      [40, 0],
      [0, 0],
    ],
  },
  {
    id: 't-m2',
    block: 'b2',
    points: [
      [280, 0],
      [160, -6],
      [40, 0],
    ],
  },
  {
    id: 't-m3',
    block: 'b3',
    points: [
      [340, 0],
      [300, 0],
      [280, 0],
    ],
  },
  {
    id: 't-br1',
    block: 'b3',
    points: [
      [360, -40],
      [330, -16],
      [300, 0],
    ],
  },
  {
    id: 't-m4',
    block: 'b4',
    points: [
      [370, 0],
      [340, 0],
    ],
  },
  {
    id: 't-m5',
    block: 'b5',
    points: [
      [650, 0],
      [510, 14],
      [370, 0],
    ],
  },
  {
    id: 't-m6',
    block: 'b6',
    points: [
      [900, 0],
      [780, -24],
      [650, 0],
    ],
  },
  {
    id: 't-ch-approach',
    block: 'b7',
    points: [
      [1000, 0],
      [900, 0],
    ],
  },
  {
    id: 't-ch-station',
    block: 'b7',
    points: [
      [1016, 0],
      [1000, 0],
    ],
  },
  {
    id: 't-ch-platforms',
    block: 'b7',
    points: [
      [1064, 0],
      [1016, 0],
    ],
  },
  {
    id: 't-br2',
    block: 'b8',
    points: [
      [700, -150],
      [520, -150],
      [440, -110],
      [360, -40],
    ],
  },
];

export const Switches: Point[] = [
  [-80, 0],
  [300, 0],
];

const along = (from: Point, toward: Point): { at: Point; toward: Point } => ({ at: from, toward });

export const Signals: Signal[] = [
  // Eastbound (facing east)
  { id: 's1', kind: 'block', ...along([40, 0], [60, 0]), into: 'b2' },
  { id: 's2', kind: 'path', ...along([280, 0], [300, 0]), into: 'b3' },
  { id: 's3', kind: 'block', ...along([340, 0], [360, 0]), into: 'b4' },
  { id: 's4', kind: 'block', ...along([370, 0], [390, 1]), into: 'b5' },
  { id: 's5', kind: 'block', ...along([650, 0], [670, -3]), into: 'b6' },
  { id: 's6', kind: 'path', ...along([900, 0], [920, 0]), into: 'b7' },
  { id: 's7', kind: 'block', ...along([360, -40], [376, -54]), into: 'b8' },
  // Westbound (facing west); none at 900 m: Copper Hill has no exit signal
  { id: 's8', kind: 'block', ...along([650, 0], [630, 2]), into: 'b5' },
  { id: 's9', kind: 'block', ...along([370, 0], [350, 0]), into: 'b4' },
  { id: 's10', kind: 'path', ...along([340, 0], [320, 0]), into: 'b3' },
  { id: 's11', kind: 'block', ...along([280, 0], [260, -1]), into: 'b2' },
  { id: 's12', kind: 'block', ...along([40, 0], [20, 0]), into: 'b1' },
  { id: 's13', kind: 'path', ...along([360, -40], [344, -27]), into: 'b3' },
];

export const TrainStations: TrainStation[] = [
  {
    id: 'iron-works',
    name: 'Iron Works',
    from: [0, 0],
    to: [-16, 0],
    platforms: [
      { kind: 'freight', from: [-16, 0], to: [-32, 0] },
      { kind: 'freight', from: [-32, 0], to: [-48, 0] },
    ],
  },
  {
    id: 'copper-hill',
    name: 'Copper Hill',
    from: [1000, 0],
    to: [1016, 0],
    platforms: [
      { kind: 'freight', from: [1016, 0], to: [1032, 0] },
      { kind: 'fluid', from: [1032, 0], to: [1048, 0] },
      { kind: 'empty', from: [1048, 0], to: [1064, 0] },
    ],
  },
];

export const BufferStops: BufferStop[] = [{ at: [1066, 0], toward: [1080, 0] }];

export const DeadEnds: Point[] = [[700, -150]];

export const Trains: Train[] = [
  {
    id: 'iron-shuttle',
    name: 'Iron Shuttle',
    vehicles: ['locomotive', 'freight wagon', 'freight wagon'],
    stops: ['iron-works', 'copper-hill'],
    route: [
      't-iw-station',
      't-m1',
      't-m2',
      't-m3',
      't-m4',
      't-m5',
      't-m6',
      't-ch-approach',
      't-ch-station',
      't-ch-platforms',
    ],
    colour: '#26c6da',
  },
  {
    id: 'copper-run',
    name: 'Copper Run',
    vehicles: ['locomotive', 'freight wagon', 'fluid wagon', 'locomotive (backwards)'],
    stops: ['copper-hill', 'iron-works'],
    route: [
      't-ch-platforms',
      't-ch-station',
      't-ch-approach',
      't-m6',
      't-m5',
      't-m4',
      't-m3',
      't-m2',
      't-m1',
      't-iw-station',
      't-iw-platforms',
    ],
    colour: '#ffca28',
  },
  {
    id: 'coal-express',
    name: 'Coal Express',
    vehicles: ['locomotive', 'locomotive', 'freight wagon', 'freight wagon', 'freight wagon'],
    stops: ['iron-works', 'copper-hill'],
    route: [
      't-iw-platforms',
      't-iw-stem',
      't-loop',
      't-iw-stem',
      't-iw-platforms',
      't-iw-station',
      't-m1',
      't-m2',
      't-m3',
      't-m4',
      't-m5',
      't-m6',
      't-ch-approach',
      't-ch-station',
    ],
    colour: '#66bb6a',
  },
];

export const RailRisks: RailRisk[] = [
  {
    id: 'r1',
    kind: 'deadEnd',
    at: [700, -150],
    tracks: ['t-br2'],
    text: 'The Quarry spur ends 340 m past the junction with no buffer stop.',
  },
  {
    id: 'r2',
    kind: 'noExitSignal',
    at: [900, 0],
    tracks: ['t-ch-approach', 't-ch-station', 't-ch-platforms'],
    text: 'Copper Hill: path signal at 900 m lets trains in, but no signal faces west out of it.',
  },
  {
    id: 'r3',
    kind: 'longerThanPathBlockExit',
    at: [355, 0],
    tracks: ['t-m4'],
    train: 'coal-express',
    text: 'Coal Express (80 m) stops at the signal 30 m past Quarry junction with 50 m of its tail in the junction.',
  },
  {
    id: 'r4',
    kind: 'stationOnlyBackwards',
    at: [1008, 0],
    tracks: ['t-ch-station'],
    train: 'iron-shuttle',
    text: 'Iron Shuttle has one locomotive and nowhere to turn after Copper Hill: it can only leave tail first.',
  },
];

// Geometry helpers (prototype)

export const VehicleLength = 16; // metres, the wiki's

export function trainLength(train: Train): number {
  return train.vehicles.length * VehicleLength;
}

export function twoHeaded(train: Train): boolean {
  return train.vehicles.includes('locomotive') && train.vehicles.includes('locomotive (backwards)');
}

export function trackLength(track: Track): number {
  let length = 0;
  for (let i = 1; i < track.points.length; i++)
    length += Math.hypot(
      track.points[i][0] - track.points[i - 1][0],
      track.points[i][1] - track.points[i - 1][1],
    );
  return length;
}

export function blockLength(block: string): number {
  return Tracks.filter((track) => track.block === block).reduce(
    (sum, t) => sum + trackLength(t),
    0,
  );
}

export function stationName(id: string): string {
  return TrainStations.find((station) => station.id === id)?.name ?? id;
}

/** Local metres to a Leaflet point, as toMapPoint does for world centimetres. */
export function toLatLng([x, y]: Point): [number, number] {
  return [-(Origin.y + y), Origin.x + x];
}

/** The blocks along a train's route, in order, each once per visit. */
export function blocksAlong(train: Train): { block: Block; length: number }[] {
  const out: { block: Block; length: number }[] = [];
  for (const id of train.route) {
    const track = Tracks.find((t) => t.id === id)!;
    const block = Blocks.find((b) => b.id === track.block)!;
    if (out.at(-1)?.block !== block) out.push({ block, length: blockLength(block.id) });
  }
  return out;
}

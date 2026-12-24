import { AnalysisResponse } from '../../api/models/analysis-response';
import { CurvePointDocument } from '../../api/models/curve-point-document';
import { DronePortFinding } from '../../api/models/drone-port-finding';
import { FootprintDocument } from '../../api/models/footprint-document';
import { HeadLiftStatus } from '../../api/models/head-lift-status';
import { buildingBoxes, fromAbove } from '../area/area-model';
import { MachineFinding } from '../../api/models/machine-finding';
import { MachineLimit } from '../../api/models/machine-limit';
import { MapHeadLift } from '../../api/models/map-head-lift';
import { MapProvider } from '../../api/models/map-provider';
import { PipeFlowFinding } from '../../api/models/pipe-flow-finding';
import { TruckStationFinding } from '../../api/models/truck-station-finding';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { Position } from '../../shared/display';
import { ShownStatus } from '../shown-status';

export type MachineStatus = MachineLimit | 'unknown';

export function toMapPoint(position: Position): [number, number] {
  return [-position.y / 100, position.x / 100];
}

export function fromMetres(position: Position): [number, number] {
  return [-position.y, position.x];
}

export function mapArtTiles(
  art:
    { tiles: { x0: number; y0: number; x1: number; y1: number; url: string }[] } | null | undefined,
): { url: string; bounds: [[number, number], [number, number]] }[] {
  return (art?.tiles ?? []).map((tile) => ({
    url: tile.url,
    bounds: [
      toMapPoint({ x: tile.x0, y: tile.y0, z: 0 }),
      toMapPoint({ x: tile.x1, y: tile.y1, z: 0 }),
    ],
  }));
}

export function mapArtExtent(
  art: { x0: number; y0: number; x1: number; y1: number } | null | undefined,
): [[number, number], [number, number]] | null {
  return art
    ? [toMapPoint({ x: art.x0, y: art.y0, z: 0 }), toMapPoint({ x: art.x1, y: art.y1, z: 0 })]
    : null;
}

type EverythingInTheWorld = Pick<
  WorldMapResponse,
  | 'machines'
  | 'providers'
  | 'logistics'
  | 'consumers'
  | 'conveyors'
  | 'rails'
  | 'vehiclePaths'
  | 'truckStations'
  | 'vehicles'
>;

export function placesInTheWorld(world: EverythingInTheWorld): [number, number][] {
  const inCentimetres = [
    ...[...world.machines, ...world.providers, ...world.logistics, ...world.consumers].map(
      (building) => building.position,
    ),
    ...world.conveyors.flatMap(({ curve }) => curve.map((point) => point.location)),
  ];
  const inMetres = [
    ...[...world.rails.tracks, ...world.vehiclePaths].flatMap(({ curve }) =>
      curve.map((point) => point.location),
    ),
    ...world.rails.stations
      .flatMap((station) => [station, ...station.platforms])
      .flatMap(({ from, to }) => [from, to]),
    ...[...world.truckStations, ...world.vehicles].map(({ place }) => place),
  ];
  return [...inCentimetres.map(toMapPoint), ...inMetres.map(fromMetres)];
}

export const MapMargin = 50;

export function mapExtent(
  art: { x0: number; y0: number; x1: number; y1: number } | null | undefined,
  world: EverythingInTheWorld | null | undefined,
): [[number, number], [number, number]] | null {
  const extent = mapArtExtent(art);
  if (!extent) return null;

  const furthest = (world ? placesInTheWorld(world) : []).reduce(
    (far, [lat, lng]) => ({
      south: Math.min(far.south, lat),
      west: Math.min(far.west, lng),
      north: Math.max(far.north, lat),
      east: Math.max(far.east, lng),
    }),
    { south: Infinity, west: Infinity, north: -Infinity, east: -Infinity },
  );
  const widenedToFurthestBuilding = (picture: number, building: number, outwards: number) =>
    building * outwards > picture * outwards ? building + outwards * MapMargin : picture;
  return [
    [
      widenedToFurthestBuilding(Math.min(extent[0][0], extent[1][0]), furthest.south, -1),
      widenedToFurthestBuilding(Math.min(extent[0][1], extent[1][1]), furthest.west, -1),
    ],
    [
      widenedToFurthestBuilding(Math.max(extent[0][0], extent[1][0]), furthest.north, 1),
      widenedToFurthestBuilding(Math.max(extent[0][1], extent[1][1]), furthest.east, 1),
    ],
  ];
}

export function fromMapPoint(lat: number, lng: number): Position {
  return { x: Math.round(lng * 100), y: Math.round(-lat * 100), z: 0 };
}

export function footprintShapes(
  building: { className: string; position: Position; yaw: number },
  footprints: ReadonlyMap<string, FootprintDocument>,
): [number, number][][] {
  return buildingBoxes(building, footprints).map((box) => fromAbove(box).map(toMapPoint));
}

const StepsPerBend = 8;

export function sampleCurve(
  curve: CurvePointDocument[],
  toPoint: (position: Position) => [number, number] = toMapPoint,
): [number, number][] {
  if (curve.length === 0) return [];
  const line: [number, number][] = [toPoint(curve[0].location)];
  for (let i = 0; i + 1 < curve.length; i++) {
    const [from, to] = [curve[i].location, curve[i + 1].location];
    const [leave, arrive] = [curve[i].leaveTangent, curve[i + 1].arriveTangent];
    const steps = isStraight(from, to, leave, arrive) ? 1 : StepsPerBend;
    for (let step = 1; step <= steps; step++) {
      const t = step / steps;
      const [h00, h10, h01, h11] = [
        2 * t ** 3 - 3 * t ** 2 + 1,
        t ** 3 - 2 * t ** 2 + t,
        -2 * t ** 3 + 3 * t ** 2,
        t ** 3 - t ** 2,
      ];
      line.push(
        toPoint({
          x: h00 * from.x + h10 * leave.x + h01 * to.x + h11 * arrive.x,
          y: h00 * from.y + h10 * leave.y + h01 * to.y + h11 * arrive.y,
          z: 0,
        }),
      );
    }
  }
  return line;
}

function isStraight(from: Position, to: Position, leave: Position, arrive: Position): boolean {
  const [dx, dy] = [to.x - from.x, to.y - from.y];
  const length = Math.hypot(dx, dy);
  if (length < 1) return true;
  const along = (tangent: Position) => {
    const size = Math.hypot(tangent.x, tangent.y);
    return size < 1e-9 || Math.abs(dx * tangent.y - dy * tangent.x) / (length * size) < 0.01;
  };
  return along(leave) && along(arrive);
}

export function locate(world: WorldMapResponse, id: string): [number, number] | null {
  const building = [
    ...world.machines,
    ...world.providers,
    ...world.logistics,
    ...world.consumers,
  ].find((b) => b.id === id);
  if (building) return toMapPoint(building.position);

  const railPiece = world.rails.stations
    .flatMap((station) => [station, ...station.platforms])
    .find((piece) => piece.id === id);
  if (railPiece) {
    const [fromMetres, toMetres] = [railPiece.from, railPiece.to];
    return [-(fromMetres.y + toMetres.y) / 2, (fromMetres.x + toMetres.x) / 2];
  }

  const conveyor = world.conveyors.find((c) => c.id === id);
  if (!conveyor || conveyor.curve.length === 0) return null;
  const [first, last] = [
    conveyor.curve[0].location,
    conveyor.curve[conveyor.curve.length - 1].location,
  ];
  return toMapPoint({ x: (first.x + last.x) / 2, y: (first.y + last.y) / 2, z: 0 });
}

export function machineStatuses(
  findings: Pick<MachineFinding, 'id' | 'limit'>[] | undefined,
): Map<string, MachineLimit> {
  return new Map((findings ?? []).map((machine) => [machine.id, machine.limit]));
}

export function buildingsShown(
  analysis:
    | {
        machines: { id: string; limit: MachineLimit }[];
        generators: { id: string; limit: MachineLimit }[];
        bottlenecks?: { id: string }[];
      }
    | undefined,
  shown: ShownStatus | null,
): Set<string> | null {
  if (!shown) return null;
  if (shown.of === 'bottlenecks')
    return new Set((analysis?.bottlenecks ?? []).map((bottleneck) => bottleneck.id));
  const buildings =
    shown.of === 'machines' ? (analysis?.machines ?? []) : (analysis?.generators ?? []);
  return new Set(
    buildings.filter((building) => building.limit === shown.limit).map((building) => building.id),
  );
}

export function nodeTakers(providers: MapProvider[]): Map<string, MapProvider> {
  return new Map(
    providers
      .filter((provider) => provider.node !== null)
      .map((provider) => [provider.node!, provider]),
  );
}

export const statusColours: Record<MachineStatus, string> = {
  none: '#4caf50',
  starved: '#ef5350',
  outputBlocked: '#ffa726',
  noRecipe: '#9e9e9e',
  unknown: '#78909c',
};

export const statusLabels: Record<MachineStatus, string> = {
  none: 'Running',
  starved: 'Starved',
  outputBlocked: 'Output blocked',
  noRecipe: 'No recipe',
  unknown: 'Not analysed yet',
};

export type Contents = Record<string, number>;

export function contentEntries(contents: Contents): { item: string; count: number }[] {
  return Object.entries(contents)
    .sort(([, a], [, b]) => b - a)
    .map(([item, count]) => ({ item, count: Number(count.toFixed(2)) }));
}

export function describeContents(
  contents: Contents | null | undefined,
  name: (item: string) => string,
): string {
  if (!contents) return '';
  const entries = contentEntries(contents);
  return entries.length === 0
    ? 'empty'
    : entries.map(({ item, count }) => `${name(item)} × ${count}`).join(', ');
}

export const conveyorColours = {
  belt: '#90a4ae',
  pipe: '#4dd0e1',
  bottleneck: '#ef5350',
  headLift: '#ffa726',
};

export const dragColours = { '3d': '#ffeb3b', arrangement: '#448aff' } as const;

const headLiftLooks: Record<HeadLiftStatus, { colour: string; says: (metres: number) => string }> =
  {
    withinHeadLift: {
      colour: conveyorColours.pipe,
      says: (metres) => `${metres} m to spare`,
    },
    nearTheLimit: {
      colour: conveyorColours.pipe,
      says: (metres) => `near the limit, ${metres} m left under the max`,
    },
    shortOfHeadLift: {
      colour: conveyorColours.headLift,
      says: (metres) => `${metres} m short: fluid may not get across`,
    },
  };

export function headLiftLook(headLift: MapHeadLift): {
  colour: string;
  shortOfHeadLift: boolean;
  sentence: string;
} {
  const look = headLiftLooks[headLift.status];
  return {
    colour: look.colour,
    shortOfHeadLift: headLift.status === 'shortOfHeadLift',
    sentence: `Head lift: ${look.says(headLift.metres)}`,
  };
}

export function describePipeFlow(flow: PipeFlowFinding, name: (item: string) => string): string {
  const fluids = contentEntries(flow.perMinute)
    .map(({ item, count }) => `${name(item)} ${count}`)
    .join(', ');
  return flow.ofNetwork
    ? `its network takes in ${fluids} m³/min`
    : `${fluids}${flow.capacity ? ` of ${flow.capacity}` : ''} m³/min`;
}

export type RefuellingFinding = DronePortFinding | TruckStationFinding;

export function refuellingFindings(
  analysis: Pick<AnalysisResponse, 'dronePorts' | 'truckStations'> | undefined,
): Map<string, RefuellingFinding> {
  const findings: RefuellingFinding[] = [
    ...(analysis?.dronePorts ?? []),
    ...(analysis?.truckStations ?? []),
  ];
  return new Map(findings.map((finding) => [finding.id, finding]));
}

export function describeRefuelling(
  finding: RefuellingFinding,
  name: (item: string) => string,
): string {
  const vehicles = 'noVehicleRefuels' in finding;
  const noOne = vehicles ? finding.noVehicleRefuels : finding.noDroneRefuels;
  return noOne || finding.burns === null
    ? `No ${vehicles ? 'vehicle' : 'drone'} refuels here: its ${name(finding.fuel)} burns nothing`
    : `${vehicles ? 'Vehicles' : 'Drones'} burn ${name(finding.fuel)} ${finding.burns}/min · gets ${finding.supplied}`;
}

export const purityColours: Record<string, string> = {
  impure: '#e53935',
  normal: '#fdd835',
  pure: '#43a047',
};

export function iconTag(url: string | null): string {
  return url
    ? `<img class="tooltip-icon" src="${escapeHtml(url)}" width="16" height="16" alt="">`
    : '';
}

export function nodeMarkerHtml(url: string, purityColour: string): string {
  return `<div class="node-pin" style="--purity: ${purityColour}"><div class="node-marker"><img src="${escapeHtml(url)}" alt=""></div></div>`;
}

export function nodeMarkerSize(zoom: number): number {
  return Math.round(Math.min(72, Math.max(18, 22 * 2 ** ((zoom + 2) / 2))));
}

export function escapeHtml(text: string): string {
  return text
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

export function buildingStyle(
  fill: string,
  factoryColour: string | undefined,
  inHighlighted: boolean | null,
) {
  const dimmed = inHighlighted === false;
  return {
    color: factoryColour ?? fill,
    weight: inHighlighted ? 3.5 : factoryColour ? 2 : 1,
    fillColor: fill,
    fillOpacity: dimmed ? 0.15 : 0.75,
    opacity: dimmed ? 0.15 : 1,
  };
}

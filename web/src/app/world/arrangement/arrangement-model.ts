import { ArrangedFactoryResponse } from '../../api/models/arranged-factory-response';
import { RoutedBeltResponse } from '../../api/models/routed-belt-response';
import { WorldPoint } from '../../api/models/world-point';
import { WorldRectangle } from '../../api/models/world-rectangle';
import { perMinute } from '../../shared/display';
import { FootprintDocument } from '../../api/models/footprint-document';
import { buildingBoxes } from '../area/area-model';
import { CatalogNames } from '../../shared/catalog-names';
import { toMapPoint } from '../map/map-model';

export function mapBounds(rectangle: WorldRectangle): [[number, number], [number, number]] {
  return [
    toMapPoint({ x: rectangle.x0, y: rectangle.y0, z: 0 }),
    toMapPoint({ x: rectangle.x1, y: rectangle.y1, z: 0 }),
  ];
}

export function movedMetres(now: WorldRectangle, proposed: WorldRectangle): number {
  const centre = (r: WorldRectangle) => [(r.x0 + r.x1) / 2, (r.y0 + r.y1) / 2];
  const [[x0, y0], [x1, y1]] = [centre(now), centre(proposed)];
  return Math.round(Math.hypot(x1 - x0, y1 - y0) / 100);
}

export function placedMachines<
  T extends { className: string; position: { x: number; y: number; z: number }; yaw: number },
>(
  machines: readonly T[],
  footprints: ReadonlyMap<string, FootprintDocument>,
  plot: WorldRectangle,
): T[] {
  if (machines.length === 0) return [];
  const corners = machines.flatMap((machine) => buildingBoxes(machine, footprints).flat());
  const middle = (values: number[]) => (Math.min(...values) + Math.max(...values)) / 2;
  const dx = (plot.x0 + plot.x1) / 2 - middle(corners.map((corner) => corner.x));
  const dy = (plot.y0 + plot.y1) / 2 - middle(corners.map((corner) => corner.y));
  return machines.map((machine) => ({
    ...machine,
    position: { x: machine.position.x + dx, y: machine.position.y + dy, z: machine.position.z },
  }));
}

export interface AreaFactory {
  factoryId: string;
  name: string;
  middle: { x: number; y: number };
  bounds: WorldRectangle;
}

export function factoriesInArea(
  machines: readonly { id: string; position: WorldPoint }[],
  owners: ReadonlyMap<string, { owner: { factoryId: string; name: string } }>,
  area: WorldRectangle | null,
): AreaFactory[] {
  if (!area) return [];
  const spans = new Map<string, { name: string; x0: number; y0: number; x1: number; y1: number }>();
  for (const machine of machines) {
    const owner = owners.get(machine.id)?.owner;
    if (!owner) continue;
    const { x, y } = machine.position;
    const span = spans.get(owner.factoryId);
    if (span)
      Object.assign(span, {
        x0: Math.min(span.x0, x),
        y0: Math.min(span.y0, y),
        x1: Math.max(span.x1, x),
        y1: Math.max(span.y1, y),
      });
    else spans.set(owner.factoryId, { name: owner.name, x0: x, y0: y, x1: x, y1: y });
  }
  const [left, right] = [Math.min(area.x0, area.x1), Math.max(area.x0, area.x1)];
  const [top, bottom] = [Math.min(area.y0, area.y1), Math.max(area.y0, area.y1)];
  return [...spans]
    .map(([factoryId, { name, x0, y0, x1, y1 }]) => ({
      factoryId,
      name,
      middle: { x: (x0 + x1) / 2, y: (y0 + y1) / 2 },
      bounds: { x0, y0, x1, y1 },
    }))
    .filter(
      ({ middle }) =>
        middle.x >= left && middle.x <= right && middle.y >= top && middle.y <= bottom,
    )
    .sort((a, b) => a.name.localeCompare(b.name));
}

export function arrangedFactories(factories: readonly ArrangedFactoryResponse[]): AreaFactory[] {
  const middleOf = (rectangle: WorldRectangle) => ({
    x: (rectangle.x0 + rectangle.x1) / 2,
    y: (rectangle.y0 + rectangle.y1) / 2,
  });
  return factories
    .map((factory) => ({
      factoryId: factory.factoryId,
      name: factory.name ?? '(deleted)',
      middle: middleOf(factory.proposed ?? factory.now),
      bounds: factory.proposed ?? factory.now,
    }))
    .sort((a, b) => a.name.localeCompare(b.name));
}

export function areaFromQuery(
  x0: string | undefined,
  y0: string | undefined,
  x1: string | undefined,
  y1: string | undefined,
): WorldRectangle | null {
  const corners = [x0, y0, x1, y1].map((corner) => (corner === undefined ? NaN : Number(corner)));
  if (corners.some((corner) => !Number.isFinite(corner))) return null;
  const [cx0, cy0, cx1, cy1] = corners;
  return { x0: cx0, y0: cy0, x1: cx1, y1: cy1 };
}

export function beltLine(corners: readonly WorldPoint[]): [number, number][] {
  return corners.map((corner) => toMapPoint({ x: corner.x, y: corner.y, z: 0 }));
}

export function beltEnds(
  belt: Pick<RoutedBeltResponse, 'from' | 'to'>,
  factories: ReadonlySet<string>,
): { factory: string; spot: 'start' | 'end' | null } {
  if (factories.has(belt.from) && factories.has(belt.to)) return { factory: belt.from, spot: null };
  return factories.has(belt.to)
    ? { factory: belt.to, spot: 'start' }
    : { factory: belt.from, spot: 'end' };
}

export function joinedWays<
  Belt extends Pick<
    RoutedBeltResponse,
    | 'from'
    | 'to'
    | 'leavesFloor'
    | 'corners'
    | 'levels'
    | 'item'
    | 'perMinute'
    | 'pipe'
    | 'injection'
  >,
>(
  ways: readonly { spotId: string; points: WorldPoint[] }[],
  belts: readonly Belt[],
  factories: ReadonlySet<string>,
  names: { item: (item: string) => string; building: (className: string) => string },
): {
  points: WorldPoint[];
  factory: string;
  entry: WorldPoint;
  links: WorldPoint[][];
  tooltip: string;
  levels: number[];
  joining: Belt[];
}[] {
  return ways.flatMap((way) => {
    const joining = belts.filter(
      (belt) => belt.leavesFloor && (belt.from === way.spotId || belt.to === way.spotId),
    );
    const entry = way.points[way.points.length - 1];
    if (joining.length === 0 || !entry) return [];
    const links = joining.map((belt) =>
      across(
        belt.from === way.spotId ? belt.corners[0] : belt.corners[belt.corners.length - 1],
        entry,
      ),
    );
    const carried = [
      ...new Set(joining.map((belt) => carries(belt, names.item)).filter((text) => text !== null)),
    ];
    return [
      {
        points: way.points,
        factory: beltEnds(joining[0], factories).factory,
        entry,
        links,
        tooltip: [
          `<b>Existing belt</b> from ${spotName(way.spotId, names.building)}`,
          ...carried,
        ].join('<br>'),
        levels: [
          ...new Set(
            joining.map((belt) =>
              belt.from === way.spotId
                ? (belt.levels[0] ?? 0)
                : (belt.levels[belt.levels.length - 1] ?? 0),
            ),
          ),
        ],
        joining,
      },
    ];
  });
}

function across(end: WorldPoint, entry: WorldPoint): WorldPoint[] {
  const corner =
    Math.abs(entry.x - end.x) >= Math.abs(entry.y - end.y)
      ? { x: entry.x, y: end.y }
      : { x: end.x, y: entry.y };
  const same = (a: WorldPoint, b: WorldPoint) => a.x === b.x && a.y === b.y;
  return same(corner, end) || same(corner, entry) ? [end, entry] : [end, corner, entry];
}

function spotName(spotId: string, building: (className: string) => string): string {
  const className = /(Build_\w+?_C)_\d+/.exec(spotId)?.[1];
  const more = /\+(\d+)/.exec(spotId)?.[1];
  return `${className ? building(className) : spotId}${more ? ` and ${more} more` : ''}`;
}

const minerColour = '#e53935';
const extractorColour = '#1e88e5';
const stationColour = '#37474f';
const undefinedFactoryColour = '#90a4ae';

export const stationClasses: ReadonlySet<string> = new Set([
  'Build_TrainDockingStation_C',
  'Build_TrainDockingStationLiquid_C',
  'Build_TruckStation_C',
  'Build_FluidTruckStation_C',
  'Build_DroneStation_C',
]);

export type SourceKind = 'miner' | 'extractor' | 'station' | 'factory' | 'undefined';

export interface NodeNames {
  item: (item: string) => string;
  building: (className: string) => string;
  extractorForm: (className: string) => 'solid' | 'fluid' | null;
  fluidColour: (item: string) => string | null;
  ownerOf: (machine: string) => { name: string; colour: string } | undefined;
}

export function spotNames(
  catalog: Pick<CatalogNames, 'item' | 'building' | 'extractorForm' | 'fluidColour'>,
  ownerOf: NodeNames['ownerOf'],
): NodeNames {
  return {
    item: (item) => catalog.item(item),
    building: (className) => catalog.building(className),
    extractorForm: (className) => catalog.extractorForm(className),
    fluidColour: (item) => catalog.fluidColour(item),
    ownerOf,
  };
}

function nodeMark(
  spotId: string,
  belts: readonly Pick<RoutedBeltResponse, 'item' | 'perMinute' | 'pipe' | 'injection'>[],
  names: NodeNames,
): { kind: SourceKind; colour: string; tooltip: string } {
  const className = /(Build_\w+?_C)_\d+/.exec(spotId)?.[1];
  const form = className ? names.extractorForm(className) : null;
  const item = belts.find((belt) => belt.item)?.item;
  const carried = [
    ...new Set(belts.map((belt) => carries(belt, names.item)).filter((text) => text !== null)),
  ];
  const named = (title: string, ...more: string[]) => [title, ...more, ...carried].join('<br>');
  const building = spotName(spotId, names.building);
  if (form !== null)
    return {
      kind: form === 'solid' ? 'miner' : 'extractor',
      colour:
        form === 'solid'
          ? minerColour
          : ((item ? names.fluidColour(item) : null) ?? extractorColour),
      tooltip: named(`<b>${building}</b>`),
    };
  if (className && stationClasses.has(className))
    return { kind: 'station', colour: stationColour, tooltip: named(`<b>${building}</b>`) };
  const firstMergedBuilding = /[^>+]*Build_\w+?_C_\d+/.exec(spotId)?.[0] ?? spotId;
  const owner = names.ownerOf(firstMergedBuilding);
  return owner
    ? {
        kind: 'factory',
        colour: owner.colour,
        tooltip: named(`<b>${owner.name}</b> · factory outside the area`, building),
      }
    : {
        kind: 'undefined',
        colour: undefinedFactoryColour,
        tooltip: named('<b>Undefined factory</b>', building),
      };
}

export function spotMark(
  belt: Pick<RoutedBeltResponse, 'from' | 'to' | 'item' | 'perMinute' | 'pipe' | 'injection'> &
    Partial<Pick<RoutedBeltResponse, 'leavesFloor'>>,
  factories: ReadonlySet<string>,
  names: NodeNames,
): { kind: SourceKind; end: 'start' | 'end'; colour: string; tooltip: string } | null {
  const { spot } = beltEnds(belt, factories);
  if (spot === null || belt.leavesFloor) return null;
  return { ...nodeMark(spot === 'start' ? belt.from : belt.to, [belt], names), end: spot };
}

export function wayMark(
  way: { spotId: string; points: WorldPoint[] },
  belts: readonly Pick<
    RoutedBeltResponse,
    'from' | 'to' | 'leavesFloor' | 'item' | 'perMinute' | 'pipe' | 'injection'
  >[],
  names: NodeNames,
): { kind: SourceKind; at: WorldPoint; colour: string; tooltip: string } | null {
  const joining = belts.filter(
    (belt) => belt.leavesFloor && (belt.from === way.spotId || belt.to === way.spotId),
  );
  const at = way.points[0];
  if (joining.length === 0 || !at) return null;
  return { ...nodeMark(way.spotId, joining, names), at };
}

export function levelShown(
  picked: ReadonlySet<number> | null,
  pieceLevels: readonly number[],
  beltRunLevels: readonly number[],
): 'full' | 'faded' | 'hidden' {
  if (picked === null) return 'full';
  if (!beltRunLevels.some((level) => picked.has(level))) return 'hidden';
  return pieceLevels.some((level) => picked.has(level)) ? 'full' : 'faded';
}

export function shownFactories(
  levels: ReadonlySet<number> | null,
  belts: readonly Pick<RoutedBeltResponse, 'from' | 'to' | 'levels'>[],
): Set<string> | null {
  if (levels === null) return null;
  return new Set(
    belts
      .filter((belt) => belt.levels.some((level) => levels.has(level)))
      .flatMap((belt) => [belt.from, belt.to]),
  );
}

export function pickedAlone(focused: ReadonlySet<string>, factoryId: string): ReadonlySet<string> {
  return focused.has(factoryId) && focused.size === 1 ? new Set() : new Set([factoryId]);
}

export function relatedFactories(
  focused: ReadonlySet<string>,
  links: readonly { from: string; to: string }[],
): Set<string> | null {
  if (focused.size === 0) return null;
  const related = new Set(focused);
  for (const link of links) {
    if (focused.has(link.to)) related.add(link.from);
  }
  return related;
}

const rampLengthMetres = 4;

export function beltPath3d(
  belt: Pick<RoutedBeltResponse, 'corners' | 'heights' | 'lifts'> &
    Partial<Pick<RoutedBeltResponse, 'from' | 'to' | 'startsOnBelt' | 'endsOnBelt'>>,
  middle: { x: number; y: number },
  ceilingMetres: number,
  factories?: ReadonlySet<string>,
): [number, number, number][] {
  const liftTo = (end: string | undefined, joins: boolean | undefined): number | null =>
    joins
      ? null
      : factories === undefined || (end !== undefined && factories.has(end))
        ? ceilingMetres
        : 0;
  const { corners } = belt;
  const heights = belt.heights.length > 0 ? belt.heights : corners.slice(1).map(() => 0);
  const at = (point: WorldPoint, height: number): [number, number, number] => [
    (point.x - middle.x) / 100,
    height,
    (point.y - middle.y) / 100,
  ];
  const onLift = (point: WorldPoint) =>
    belt.lifts.some((lift) => lift.x === point.x && lift.y === point.y);

  const start = liftTo(belt.from, belt.startsOnBelt);
  const path = [
    ...(start !== null && start !== heights[0] ? [at(corners[0], start)] : []),
    at(corners[0], heights[0]),
  ];
  for (let i = 1; i < corners.length - 1; i++) {
    const [before, corner, after] = [heights[i - 1], corners[i], heights[i]];
    if (before === after) {
      path.push(at(corner, before));
    } else if (onLift(corner)) {
      path.push(at(corner, before), at(corner, after));
    } else {
      const from = corners[i - 1];
      const length = Math.hypot(corner.x - from.x, corner.y - from.y);
      const back = Math.min(rampLengthMetres * 100, length) / length;
      const start = {
        x: corner.x - (corner.x - from.x) * back,
        y: corner.y - (corner.y - from.y) * back,
      };
      path.push(at(start, before), at(corner, after));
    }
  }

  const last = corners[corners.length - 1];
  path.push(at(last, heights[heights.length - 1]));
  const end = liftTo(belt.to, belt.endsOnBelt);
  if (end !== null && end !== heights[heights.length - 1]) path.push(at(last, end));
  return path;
}

export function carries(
  belt: Pick<RoutedBeltResponse, 'item' | 'perMinute' | 'pipe' | 'injection'>,
  name: (item: string) => string,
): string | null {
  if (belt.item == null || belt.perMinute == null) return null;
  return [
    name(belt.item),
    perMinute(belt.perMinute),
    ...(belt.pipe ? ['pipe'] : []),
    ...(belt.injection ? ['into a priority merger'] : []),
  ].join(' · ');
}

export function lineJoints(
  belts: readonly (Pick<
    RoutedBeltResponse,
    'corners' | 'heights' | 'levels' | 'item' | 'perMinute' | 'pipe' | 'injection' | 'overflow'
  > &
    Partial<Pick<RoutedBeltResponse, 'startsOnBelt' | 'endsOnBelt'>>)[],
  name: (item: string) => string,
): {
  kind: 'smart-splitter' | 'splitter' | 'merger';
  at: WorldPoint;
  height: number | null;
  level: number;
  tooltip: string;
}[] {
  return belts.flatMap((belt) => {
    const [first, last] = [belt.corners[0], belt.corners[belt.corners.length - 1]];
    if (!first || !last) return [];
    const what = belt.item ? name(belt.item) : 'the item';
    return [
      ...(belt.overflow
        ? [
            {
              kind: 'smart-splitter' as const,
              at: first,
              height: belt.startsOnBelt ? (belt.heights[0] ?? 0) : null,
              level: belt.levels[0] ?? 0,
              tooltip: `<b>Smart splitter</b><br>the overflow of ${what} runs on${belt.perMinute != null ? `: ${perMinute(belt.perMinute)}` : ''}`,
            },
          ]
        : belt.startsOnBelt
          ? [
              {
                kind: 'splitter' as const,
                at: first,
                height: belt.heights[0] ?? 0,
                level: belt.levels[0] ?? 0,
                tooltip: `<b>Splitter</b><br>the line of ${what} runs on${belt.perMinute != null ? `: ${perMinute(belt.perMinute)}` : ''}`,
              },
            ]
          : []),
      ...(belt.injection
        ? [
            {
              kind: 'merger' as const,
              at: last,
              height: belt.endsOnBelt ? (belt.heights[belt.heights.length - 1] ?? 0) : null,
              level: belt.levels[belt.levels.length - 1] ?? 0,
              tooltip: `<b>Priority merger</b><br>${carries(belt, name) ?? what}`,
            },
          ]
        : []),
    ];
  });
}

export const jointColours = {
  merger: '#ff9800',
  'smart-splitter': '#29b6f6',
  splitter: '#eceff1',
} as const;

export function factoryTooltip(name: string, metres: number): string {
  return `<b>${name}</b><br>${metres > 0 ? `moves ${metres} m` : 'stays'}`;
}

export function levelText(levels: readonly number[]): string | null {
  const changes = levels.filter((level, i) => i === 0 || level !== levels[i - 1]);
  if (changes.length === 0) return null;
  return changes.length === 1 ? `level ${changes[0]}` : `levels ${changes.join(' → ')}`;
}

export function beltTooltip(
  belt: Pick<RoutedBeltResponse, 'item' | 'perMinute' | 'pipe' | 'injection' | 'levels'>,
  name: (item: string) => string,
): string {
  return [carries(belt, name) ?? 'From a run before loads', levelText(belt.levels)]
    .filter((part) => part !== null)
    .join(' · ');
}

export function beltStretches3d(
  belt: Pick<RoutedBeltResponse, 'corners' | 'heights' | 'levels' | 'lifts'> &
    Partial<Pick<RoutedBeltResponse, 'from' | 'to' | 'startsOnBelt' | 'endsOnBelt'>>,
  middle: { x: number; y: number },
  ceilingMetres: number,
  factories?: ReadonlySet<string>,
): { from: [number, number, number]; to: [number, number, number]; level: number }[] {
  const levelAt = (height: number) => belt.levels[belt.heights.indexOf(height)] ?? 0;
  const path = beltPath3d(belt, middle, ceilingMetres, factories);
  const last = path.length - 2;
  return path.slice(1).map((to, i) => {
    const from = path[i];
    const lift = from[0] === to[0] && from[2] === to[2];
    const height =
      lift && i === 0 ? to[1] : lift && i === last ? from[1] : Math.min(from[1], to[1]);
    return { from, to, level: levelAt(height) };
  });
}

export interface PickedConnections {
  supplies: ReadonlySet<string>;
  handovers: ReadonlyMap<string, readonly string[]>;
}

export function relationsOf(
  picked: ReadonlyMap<string, PickedConnections>,
  ownerOf: (id: string) => string | undefined,
): { factories: Map<string, string>; parts: Map<string, string> } {
  const factories = new Map<string, string>();
  const parts = new Map<string, string>();
  for (const factoryId of picked.keys()) factories.set(factoryId, factoryId);
  for (const [factoryId, { supplies }] of picked) {
    for (const id of supplies) {
      const owner = ownerOf(id);
      if (owner) {
        if (!factories.has(owner)) factories.set(owner, factoryId);
      } else if (!parts.has(id)) parts.set(id, factoryId);
    }
  }
  return { factories, parts };
}

export interface LinePiece {
  id: string;
  from: { x: number; y: number; z: number };
  to: { x: number; y: number; z: number };
}

export function lineGroups(pieces: readonly LinePiece[]): string[][] {
  const parent = new Map<string, string>(pieces.map((piece) => [piece.id, piece.id]));
  const find = (id: string): string => {
    let root = id;
    while (parent.get(root) !== root) root = parent.get(root)!;
    parent.set(id, root);
    return root;
  };
  const cell = (p: { x: number; y: number; z: number }) =>
    `${Math.round(p.x / 100)}:${Math.round(p.y / 100)}:${Math.round(p.z / 100)}`;
  const atEnd = new Map<string, string>();
  for (const piece of pieces)
    for (const end of [cell(piece.from), cell(piece.to)]) {
      const other = atEnd.get(end);
      if (other) parent.set(find(piece.id), find(other));
      else atEnd.set(end, piece.id);
    }
  const lines = new Map<string, string[]>();
  for (const piece of pieces) {
    const root = find(piece.id);
    lines.set(root, [...(lines.get(root) ?? []), piece.id]);
  }
  return [...lines.values()];
}

export function lineItems(
  line: readonly string[],
  contents: ReadonlyMap<string, Record<string, number> | null>,
  handovers: ReadonlyMap<string, readonly string[]>,
): Set<string> {
  const items = new Set<string>();
  for (const id of line) {
    for (const item of Object.keys(contents.get(id) ?? {})) items.add(item);
    for (const item of handovers.get(id) ?? []) items.add(item);
  }
  return items;
}

const ShortestLabelledLineCentimetres = 3000;

export function linesToLabel(
  lines: readonly string[][],
  lengthOf: (id: string) => number,
): string[][] {
  return lines.filter(
    (line) => line.reduce((sum, id) => sum + lengthOf(id), 0) >= ShortestLabelledLineCentimetres,
  );
}

function lengthAlong(corners: readonly WorldPoint[]): number {
  let length = 0;
  for (let i = 1; i < corners.length; i++)
    length += Math.hypot(corners[i].x - corners[i - 1].x, corners[i].y - corners[i - 1].y);
  return length;
}

export function beltsToLabel<
  Belt extends Pick<
    RoutedBeltResponse,
    'from' | 'to' | 'item' | 'corners' | 'injection' | 'overflow'
  >,
>(belts: readonly Belt[], focused: ReadonlySet<string>): Belt[] {
  if (focused.size === 0) return [];
  const shown = suppliedBelts(belts, focused);
  return belts.filter(
    (belt) =>
      belt.item != null &&
      shown.has(belt) &&
      lengthAlong(belt.corners) >= ShortestLabelledLineCentimetres,
  );
}

export function suppliedBelts<
  Belt extends Pick<RoutedBeltResponse, 'from' | 'to' | 'item' | 'injection' | 'overflow'>,
>(belts: readonly Belt[], focused: ReadonlySet<string>): Set<Belt> {
  if (focused.size === 0) return new Set(belts);
  const into = (factory: string, item: string | null) =>
    item == null ? [] : belts.filter((belt) => belt.to === factory && belt.item === item);
  const shown = new Set<Belt>();
  const back = (belt: Belt): void => {
    if (shown.has(belt)) return;
    shown.add(belt);
    for (const before of into(belt.from, belt.item))
      if (!belt.overflow || before.injection) back(before);
  };
  for (const belt of belts)
    if (focused.has(belt.to)) back(belt);
    else if (focused.has(belt.from) && into(belt.from, belt.item).length === 0) shown.add(belt);
  return shown;
}

export interface CrossingMark {
  at: WorldPoint;
  height: number;
  level: number;
  tooltip: string;
}

export function crossingMarks(
  belts: readonly Pick<
    RoutedBeltResponse,
    'corners' | 'heights' | 'levels' | 'lastResortCrossings'
  >[],
): CrossingMark[] {
  const between = (value: number, a: number, b: number) =>
    value >= Math.min(a, b) - 1 && value <= Math.max(a, b) + 1;
  return belts.flatMap((belt) =>
    belt.lastResortCrossings.map((at) => {
      const run = Math.max(
        0,
        belt.corners.findIndex(
          (corner, i) =>
            i + 1 < belt.corners.length &&
            between(at.x, corner.x, belt.corners[i + 1].x) &&
            between(at.y, corner.y, belt.corners[i + 1].y),
        ),
      );
      return {
        at,
        height: belt.heights[run] ?? 0,
        level: belt.levels[run] ?? 0,
        tooltip:
          '<b>Crosses another belt here</b><br>on another level: a last resort, where it could not get through otherwise',
      };
    }),
  );
}

export function halfway(corners: readonly WorldPoint[]): WorldPoint {
  let left = lengthAlong(corners) / 2;
  for (let i = 1; i < corners.length; i++) {
    const [a, b] = [corners[i - 1], corners[i]];
    const step = Math.hypot(b.x - a.x, b.y - a.y);
    if (step >= left && step > 0) {
      const t = left / step;
      return { x: a.x + (b.x - a.x) * t, y: a.y + (b.y - a.y) * t, z: a.z };
    }
    left -= step;
  }
  return corners[corners.length - 1];
}

export function wayHeight(point: WorldPoint, entry: WorldPoint): number {
  return point.z != null && entry.z != null ? (point.z - entry.z) / 100 : 0;
}

export function beltLevels(belts: readonly Pick<RoutedBeltResponse, 'levels'>[]): number[] {
  return [...new Set(belts.flatMap((belt) => belt.levels))].sort((a, b) => a - b);
}

export function shownLevels(
  all: readonly number[],
  ticked: readonly number[],
): ReadonlySet<number> | null {
  return all.every((level) => ticked.includes(level)) ? null : new Set(ticked);
}

export function floorDistance(reach: number, aspect: number): number {
  return (reach * 0.9) / Math.min(1, aspect);
}

function heading(from: WorldPoint, to: WorldPoint): { x: number; y: number } {
  return { x: Math.sign(to.x - from.x), y: Math.sign(to.y - from.y) };
}

function wayThrough(
  corners: readonly WorldPoint[],
  at: WorldPoint,
): { into?: { x: number; y: number }; onward?: { x: number; y: number } } | null {
  const same = (a: WorldPoint) => a.x === at.x && a.y === at.y;
  const corner = corners.findIndex(same);
  if (corner >= 0)
    return {
      into: corner > 0 ? heading(corners[corner - 1], corners[corner]) : undefined,
      onward:
        corner < corners.length - 1 ? heading(corners[corner], corners[corner + 1]) : undefined,
    };
  for (let i = 0; i + 1 < corners.length; i++) {
    const [a, b] = [corners[i], corners[i + 1]];
    const within =
      Math.min(a.x, b.x) <= at.x &&
      at.x <= Math.max(a.x, b.x) &&
      Math.min(a.y, b.y) <= at.y &&
      at.y <= Math.max(a.y, b.y) &&
      (a.x === b.x ? at.x === a.x : at.y === a.y);
    if (within) return { into: heading(a, b), onward: heading(a, b) };
  }
  return null;
}

export function jointArrows(
  belt: Pick<RoutedBeltResponse, 'corners' | 'item' | 'pipe' | 'injection'> &
    Partial<Pick<RoutedBeltResponse, 'startsOnBelt' | 'endsOnBelt'>>,
  end: 'start' | 'end',
  belts: readonly Pick<RoutedBeltResponse, 'corners' | 'item' | 'pipe'>[],
): { at: WorldPoint; along: { x: number; y: number }; way: 'in' | 'out' }[] {
  const corners = belt.corners;
  const n = corners.length;
  const onFloor = end === 'start' ? belt.startsOnBelt === true : belt.endsOnBelt === true;
  if (!onFloor || n < 2) return [];
  const at = end === 'start' ? corners[0] : corners[n - 1];
  const own =
    end === 'start' ? heading(corners[0], corners[1]) : heading(corners[n - 2], corners[n - 1]);
  const line = belts
    .filter((other) => other !== belt && other.item === belt.item && other.pipe === belt.pipe)
    .map((other) => wayThrough(other.corners, at))
    .find((way) => way !== null);
  const halfFoundationCentimetres = 400;
  const arrow = (along: { x: number; y: number }, way: 'in' | 'out') => ({
    at:
      way === 'in'
        ? {
            x: at.x - along.x * halfFoundationCentimetres,
            y: at.y - along.y * halfFoundationCentimetres,
          }
        : {
            x: at.x + along.x * halfFoundationCentimetres,
            y: at.y + along.y * halfFoundationCentimetres,
          },
    along,
    way,
  });
  const lineIn = line?.into ? [arrow(line.into, 'in')] : [];
  const lineOut = line?.onward ? [arrow(line.onward, 'out')] : [];
  return end === 'end'
    ? [arrow(own, 'in'), ...lineIn, ...lineOut]
    : [...lineIn, ...lineOut, arrow(own, 'out')];
}

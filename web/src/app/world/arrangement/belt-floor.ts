import { ArrangementResponse } from '../../api/models/arrangement-response';
import { RoutedBeltResponse } from '../../api/models/routed-belt-response';
import { WorldPoint } from '../../api/models/world-point';
import { WorldRectangle } from '../../api/models/world-rectangle';
import {
  beltEnds,
  beltsToLabel,
  beltTooltip,
  CrossingMark,
  crossingMarks,
  factoryTooltip,
  halfway,
  jointArrows,
  jointColours,
  joinedWays,
  levelShown,
  lineJoints,
  movedMetres,
  relatedFactories,
  shownFactories,
  NodeNames,
  SourceKind,
  spotMark,
  suppliedBelts,
  wayMark,
} from './arrangement-model';

export interface BeltFloorOf {
  arrangement: ArrangementResponse;
  colourOf: (factoryId: string) => string | undefined;
  names: NodeNames;
  focused: ReadonlySet<string>;
  levels: ReadonlySet<number> | null;
}

export interface Shown {
  faded: boolean;
  hidden: boolean;
}

interface Keyed {
  key: string;
}

export interface FactoryMark extends Shown, Keyed {
  factoryId: string;
  plot: WorldRectangle;
  colour: string;
  tooltip: string;
  standsOut: boolean;
}

export interface BeltMark extends Shown, Keyed {
  belt: RoutedBeltResponse;
  colour: string;
  tooltip: string;
  standsOut: boolean;
  fadedOn: (level: number) => boolean;
  spot: SpotMark | null;
  lifts: LiftMark[];
  label: { item: string; at: WorldPoint } | null;
}

export interface SpotMark extends Shown, Keyed {
  kind: SourceKind;
  at: WorldPoint;
  colour: string;
  tooltip: string;
}

export interface LiftMark {
  at: WorldPoint;
  colour: string;
  spot: SpotMark | null;
  ring: boolean;
}

export interface JointMark extends Shown, Keyed {
  kind: 'smart-splitter' | 'splitter' | 'merger';
  at: WorldPoint;
  height: number | null;
  colour: string;
  tooltip: string;
  arrows: ReturnType<typeof jointArrows>;
}

export type CrossingOnFloor = Omit<CrossingMark, 'level'> & Shown & Keyed;

export interface WayMark extends Shown, Keyed {
  points: WorldPoint[];
  entry: WorldPoint;
  links: WorldPoint[][];
  colour: string;
  tooltip: string;
  standsOut: boolean;
  spot: Omit<SpotMark, keyof Shown | keyof Keyed> | null;
}

export interface BeltFloor {
  factories: FactoryMark[];
  belts: BeltMark[];
  ways: WayMark[];
  joints: JointMark[];
  crossings: CrossingOnFloor[];
}

const noFactoryColour = '#e0e0e0';

export function beltFloor(of: BeltFloorOf): BeltFloor {
  const floor: Floor = {
    ...of,
    arranged: new Set(of.arrangement.factories.map((factory) => factory.factoryId)),
    standingOut: suppliedBelts(of.arrangement.belts, of.focused),
    labelled: new Set(beltsToLabel(of.arrangement.belts, of.focused)),
  };
  return {
    factories: factoryMarks(floor),
    belts: of.arrangement.belts.map((belt, i) => beltMark(floor, belt, i)),
    ways: wayMarks(floor),
    joints: jointMarks(floor),
    crossings: crossingsOnFloor(floor),
  };
}

type Floor = BeltFloorOf & {
  arranged: ReadonlySet<string>;
  standingOut: ReadonlySet<RoutedBeltResponse>;
  labelled: ReadonlySet<RoutedBeltResponse>;
};

function onLevels(
  floor: Floor,
  pieceLevels: readonly number[],
  beltRunLevels: readonly number[],
  fadedForFactoriesPicked: boolean,
): Shown {
  const onPicked = levelShown(floor.levels, pieceLevels, beltRunLevels);
  return { faded: fadedForFactoriesPicked || onPicked === 'faded', hidden: onPicked === 'hidden' };
}

function factoryMarks({ arrangement, colourOf, focused, levels }: Floor): FactoryMark[] {
  const related = relatedFactories(focused, arrangement.links);
  const connected = shownFactories(levels, arrangement.belts);
  return arrangement.factories.flatMap(({ factoryId, name, now, proposed }) =>
    proposed
      ? [
          {
            key: `factory ${factoryId}`,
            factoryId,
            plot: proposed,
            colour: colourOf(factoryId) ?? '#90a4ae',
            tooltip: factoryTooltip(name ?? '(deleted)', movedMetres(now, proposed)),
            standsOut: focused.has(factoryId),
            faded: related !== null && !related.has(factoryId),
            hidden: connected !== null && !connected.has(factoryId),
          },
        ]
      : [],
  );
}

function beltMark(floor: Floor, belt: RoutedBeltResponse, index: number): BeltMark {
  const { arranged, colourOf, focused, names, standingOut } = floor;
  const faded = !standingOut.has(belt);
  const ends = beltEnds(belt, arranged);
  const colour = colourOf(ends.factory) ?? noFactoryColour;
  const spot = spotOf(floor, belt, index, faded);
  const comingIn = (spotId: string) => floor.arrangement.ways.some((way) => way.spotId === spotId);
  const lift = (at: WorldPoint, end: 'start' | 'end'): LiftMark => {
    const atSpot = ends.spot === end;
    return {
      at,
      colour: atSpot ? '#37474f' : colour,
      spot: atSpot ? spot : null,
      ring: atSpot && belt.leavesFloor && !comingIn(end === 'start' ? belt.from : belt.to),
    };
  };
  const [first, last] = [belt.corners[0], belt.corners[belt.corners.length - 1]];
  return {
    key: `belt ${index}`,
    belt,
    colour,
    tooltip: beltTooltip(belt, names.item),
    standsOut: focused.size > 0 && !faded,
    faded,
    hidden: levelShown(floor.levels, [], belt.levels) === 'hidden',
    fadedOn: (level) => onLevels(floor, [level], belt.levels, faded).faded,
    spot,
    lifts: [
      ...(belt.startsOnBelt || !first ? [] : [lift(first, 'start')]),
      ...(belt.endsOnBelt || !last ? [] : [lift(last, 'end')]),
    ],
    label:
      floor.labelled.has(belt) && belt.item != null
        ? { item: belt.item, at: halfway(belt.corners) }
        : null,
  };
}

function spotOf(
  floor: Floor,
  belt: RoutedBeltResponse,
  index: number,
  faded: boolean,
): SpotMark | null {
  const mark = spotMark(belt, floor.arranged, floor.names);
  if (!mark) return null;
  const [at, level] =
    mark.end === 'start'
      ? [belt.corners[0], belt.levels[0]]
      : [belt.corners[belt.corners.length - 1], belt.levels[belt.levels.length - 1]];
  if (!at) return null;
  const { kind, colour, tooltip } = mark;
  return {
    key: `spot ${index}`,
    kind,
    at,
    colour,
    tooltip,
    ...onLevels(floor, [level ?? 0], belt.levels, faded),
  };
}

function wayMarks(floor: Floor): WayMark[] {
  const { arrangement, arranged, colourOf, focused, names, standingOut } = floor;
  return arrangement.ways.flatMap((spot, index) =>
    joinedWays([spot], arrangement.belts, arranged, names).map((way): WayMark => {
      const faded = !way.joining.some((belt) => standingOut.has(belt));
      const joiningLevels = [...new Set(way.joining.flatMap((belt) => belt.levels))];
      const mark = wayMark(spot, arrangement.belts, names);
      return {
        key: `way ${index}`,
        points: way.points,
        entry: way.entry,
        links: way.links,
        colour: colourOf(way.factory) ?? noFactoryColour,
        tooltip: way.tooltip,
        standsOut: focused.size > 0 && !faded,
        ...onLevels(floor, way.levels, joiningLevels, faded),
        spot: mark && { kind: mark.kind, at: mark.at, colour: mark.colour, tooltip: mark.tooltip },
      };
    }),
  );
}

function jointMarks(floor: Floor): JointMark[] {
  const { arrangement, names, standingOut } = floor;
  return arrangement.belts.flatMap((belt, index) =>
    lineJoints([belt], names.item).map((joint): JointMark => ({
      key: `joint ${index} ${joint.kind}`,
      kind: joint.kind,
      at: joint.at,
      height: joint.height,
      colour: jointColours[joint.kind],
      tooltip: joint.tooltip,
      arrows: jointArrows(belt, joint.kind === 'merger' ? 'end' : 'start', arrangement.belts),
      ...onLevels(floor, [joint.level], belt.levels, !standingOut.has(belt)),
    })),
  );
}

function crossingsOnFloor(floor: Floor): CrossingOnFloor[] {
  return floor.arrangement.belts.flatMap((belt, index) =>
    crossingMarks([belt]).map(({ at, height, level, tooltip }, j): CrossingOnFloor => ({
      key: `crossing ${index} ${j}`,
      at,
      height,
      tooltip,
      ...onLevels(floor, [level], belt.levels, !floor.standingOut.has(belt)),
    })),
  );
}

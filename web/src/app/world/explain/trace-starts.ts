import { TraceCause } from '../../api/models/trace-cause';
import { MoreCapacity, TraceBuildings, TraceStart, TraceStep } from './assistant';

export interface StartRow {
  cause: string;
  item: string;
  perMinute: number | null;
  atLabel: string;
  at: Place[];
  heldLabel: string | null;
  held: Place[];
  via: string | null;
  othersLabel: string | null;
  others: Place[];
  needs: { what: string; perMinute: number } | null;
}

export interface Place {
  name: string;
  building: string;
  count: number;
  perMinute: number | null;
  focus: string | null;
}

const causes: Record<TraceCause, { at: string; hasRate: boolean }> = {
  tooFewProducers: { at: 'Made at full speed by', hasRate: true },
  beltFull: { at: 'At capacity', hasRate: true },
  sourceAtLimit: { at: 'Given by', hasRate: true },
  takenByOthers: { at: 'Sent by', hasRate: true },
  nothingBringsIt: { at: 'At', hasRate: false },
  noRecipe: { at: 'Without a recipe', hasRate: false },
  unknownSupply: { at: 'Sent by', hasRate: true },
  producerOutputBlocked: { at: 'Sent by', hasRate: true },
  tooFewConsumers: { at: 'Taken at full speed by', hasRate: true },
  suppliedByOthers: { at: 'Taken by', hasRate: true },
  consumerStarved: { at: 'Taken by', hasRate: true },
  storageFull: { at: 'Full', hasRate: false },
  nowhereToGo: { at: 'At', hasRate: false },
  noDroneRefuels: { at: 'At', hasRate: false },
  noVehicleRefuels: { at: 'At', hasRate: false },
  unclear: { at: 'At', hasRate: false },
};

interface Row extends Omit<StartRow, 'at' | 'held' | 'others'> {
  at: Map<string, Merged>;
  held: Map<string, Merged>;
  others: Map<string, Merged>;
}

interface Merged extends Place {
  ids: Set<string>;
}

export function whereItStarts(starts: TraceStart[]): StartRow[] {
  const rows = new Map<string, Row>();
  for (const start of starts) {
    const way = wayTo(start);
    const needs = start.moreCapacity ? needsOf(start.moreCapacity) : null;
    const key = `${start.cause}|${start.item}|${way.via ?? ''}|${needs?.what ?? ''}|${needs?.perMinute ?? ''}`;
    const cause = causes[start.cause];
    let row = rows.get(key);
    if (!row) {
      row = {
        cause: start.causeTerm.charAt(0).toUpperCase() + start.causeTerm.slice(1),
        item: start.item,
        perMinute: cause.hasRate ? start.perMinute : null,
        atLabel: cause.at,
        at: new Map(),
        heldLabel: way.heldLabel,
        held: new Map(),
        via: way.via,
        othersLabel: null,
        others: new Map(),
        needs,
      };
      rows.set(key, row);
    } else if (row.perMinute !== start.perMinute) {
      row.perMinute = null;
    }
    addUnseenMachines(row.at, start.at);
    addUnseenMachines(row.held, way.held);
    addUnseenMachines(row.others, start.others ?? []);
    if (row.others.size > 0)
      row.othersLabel = start.cause === 'suppliedByOthers' ? 'Also supplied by' : 'Also taken by';
  }
  return [...rows.values()].map((row) => ({
    ...row,
    at: places(row.at),
    held: places(row.held),
    others: places(row.others),
  }));
}

function needsOf(more: MoreCapacity): { what: string; perMinute: number } {
  return {
    what: more.lines > 1 ? `${more.lines} lines of ${more.tier} side by side` : more.tier,
    perMinute: more.carriesPerMinute,
  };
}

function wayTo(start: TraceStart): {
  heldLabel: string | null;
  held: TraceBuildings[];
  via: string | null;
} {
  const last = start.path.at(-1);
  if (!last) return { heldLabel: null, held: [], via: null };
  const upstream = last.shortOf !== undefined;
  const items: string[] = [];
  for (const step of start.path) {
    if (items.at(-1) !== itemOf(step)) items.push(itemOf(step));
  }
  if (items.at(-1) === start.item) items.pop();
  return {
    heldLabel: upstream ? 'Short of it' : "Can't get it away",
    held: lastStep(start.path).map((step) => ({
      building: step.building,
      recipe: step.recipe,
      count: step.machines,
      ids: step.ids,
    })),
    via: items.length > 0 ? items.join(upstream ? ' ← ' : ' → ') : null,
  };
}

function lastStep(path: TraceStep[]): TraceStep[] {
  const item = itemOf(path[path.length - 1]);
  let first = path.length - 1;
  while (first > 0 && itemOf(path[first - 1]) === item) first--;
  return path.slice(first);
}

function itemOf(step: TraceStep): string {
  return step.shortOf ?? step.cannotLeave ?? '';
}

function addUnseenMachines(places: Map<string, Merged>, groups: TraceBuildings[]): void {
  for (const group of groups) {
    const name = group.recipe ? `${group.building} (${group.recipe})` : group.building;
    const place = places.get(name) ?? {
      name,
      building: group.building,
      count: 0,
      perMinute: null,
      focus: group.ids[0] ?? null,
      ids: new Set<string>(),
    };
    places.set(name, place);
    const added = group.ids.filter((id) => !place.ids.has(id));
    if (group.ids.length > 0 && added.length === 0) continue;
    added.forEach((id) => place.ids.add(id));
    place.count += group.count - (group.ids.length - added.length);
    if (group.perMinute !== undefined) place.perMinute = (place.perMinute ?? 0) + group.perMinute;
  }
}

function places(merged: Map<string, Merged>): Place[] {
  return [...merged.values()].map(({ name, building, count, perMinute, focus }) => ({
    name,
    building,
    count,
    perMinute,
    focus,
  }));
}

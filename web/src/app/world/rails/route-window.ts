import { TrackResponse } from '../../api/models/track-response';
import { TrainResponse } from '../../api/models/train-response';
import { blockColour } from './rail-layer';

export const WindowSize = 11;

export interface RouteFocus {
  track: string;
  why: string;
}

export interface RoutePart {
  number: number;
  block: number;
  colour: string;
  pathBlock: boolean;
  lengthMetres: number;
  focus: boolean;
  tracks: string[];
}

export interface RouteWindow {
  parts: RoutePart[];
  first: number;
  last: number;
  total: number;
  centre: number;
  centredOn: string;
}

interface Visit {
  track: TrackResponse;
  tracks: Set<string>;
  lengthMetres: number;
}

function blocksAlong(train: TrainResponse, tracks: TrackResponse[]): Visit[] {
  const byId = new Map(tracks.map((track) => [track.id, track]));
  const visits: Visit[] = [];
  let previous: string | undefined;
  for (const id of train.legs.flatMap((leg) => leg.tracks)) {
    const track = byId.get(id);
    if (!track || id === previous) continue;
    previous = id;
    const last = visits.at(-1);
    if (last?.track.block === track.block) {
      last.tracks.add(id);
      last.lengthMetres += track.lengthMetres;
    } else visits.push({ track, tracks: new Set([id]), lengthMetres: track.lengthMetres });
  }
  return visits;
}

export function routeWindow(
  train: TrainResponse,
  tracks: TrackResponse[],
  focus: RouteFocus | null,
  near = 0,
): RouteWindow | null {
  const visits = blocksAlong(train, tracks);
  if (visits.length === 0) return null;
  const clicked = visits.reduce(
    (nearest, visit, i) =>
      focus &&
      visit.tracks.has(focus.track) &&
      (nearest < 0 || Math.abs(i - near) < Math.abs(nearest - near))
        ? i
        : nearest,
    -1,
  );
  const centre = Math.max(0, clicked);
  const first = Math.max(
    0,
    Math.min(centre - Math.floor(WindowSize / 2), visits.length - WindowSize),
  );
  const shown = visits.slice(first, first + WindowSize);
  return {
    parts: shown.map((visit, i) => ({
      number: first + i + 1,
      block: visit.track.block,
      colour: blockColour(visit.track.blockColour),
      pathBlock: visit.track.pathBlock,
      lengthMetres: visit.lengthMetres,
      focus: first + i === centre,
      tracks: [...visit.tracks],
    })),
    first: first + 1,
    last: first + shown.length,
    total: visits.length,
    centre,
    centredOn:
      clicked >= 0 && focus ? `block ${clicked + 1}, ${focus.why}` : 'the start of the route',
  };
}

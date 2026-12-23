import * as L from 'leaflet';

import { escapeHtml } from './map/map-model';

const RouteStopSize = 22;
const DashMetres = 14;

export type FitVisible = (bounds: L.LatLngBounds, margin: number, maxZoom?: number) => void;

export interface OutlineLook {
  pane: string;
  renderer: L.Renderer | undefined;
  weight: number;
}

export interface DashTurn {
  turn: number;
  of: number;
}

function dashedLine(
  line: [number, number][],
  look: L.PolylineOptions,
  { turn, of }: DashTurn,
): L.Polyline {
  const turns = Math.max(2, of);
  const metres = line
    .slice(1)
    .reduce(
      (sum, point, index) => sum + Math.hypot(point[0] - line[index][0], point[1] - line[index][1]),
      0,
    );
  const rounds = Math.max(1, Math.round(metres / (DashMetres * turns)));
  const dashed = L.polyline(line, {
    ...look,
    noClip: true,
    lineCap: 'butt',
    dashArray: `1 ${turns - 1}`,
    dashOffset: `${-turn}`,
    className: 'route-outline dashed',
  });
  return dashed.on('add', () =>
    dashed.getElement()?.setAttribute('pathLength', `${rounds * turns}`),
  );
}

export function routeOutline(
  line: [number, number][],
  colour: string,
  look: OutlineLook,
  dashed: DashTurn | null = null,
): L.Polyline {
  const outline: L.PolylineOptions = {
    pane: look.pane,
    renderer: look.renderer,
    color: colour,
    weight: look.weight,
    opacity: 0.95,
    interactive: false,
    className: 'route-outline',
  };
  return dashed ? dashedLine(line, outline, dashed) : L.polyline(line, outline);
}

export function pickedOutline(
  line: L.LatLngExpression[],
  colour: string,
  className: string,
  look: OutlineLook,
): L.Polyline {
  return L.polyline(line, {
    pane: look.pane,
    renderer: look.renderer,
    color: colour,
    weight: look.weight,
    opacity: 0.8,
    interactive: false,
    className,
  });
}

export interface RouteStop {
  at: L.LatLngExpression;
  numbers: readonly number[];
  station: string;
  route: string;
  colour: string;
}

export interface RouteStopPlace {
  pane?: string;
  belowBy?: number;
}

export function routeStopMarker(stop: RouteStop, place: RouteStopPlace = {}): L.Marker {
  const numbers = stop.numbers.join(', ');
  const title = `Stop ${numbers}: ${stop.station}`;
  return L.marker(stop.at, {
    ...(place.pane === undefined ? {} : { pane: place.pane, keyboard: false }),
    icon: L.divIcon({
      className: 'route-stop',
      html:
        `<span style="display: flex; align-items: center; justify-content: center; ` +
        `width: ${RouteStopSize}px; height: ${RouteStopSize}px; border-radius: 50%; ` +
        `background: ${stop.colour}; border: 2px solid #000; box-sizing: border-box; ` +
        `color: #000; font: bold 12px/1 sans-serif">${stop.numbers.join(' · ')}</span>`,
      iconSize: [RouteStopSize, RouteStopSize],
      iconAnchor: [
        RouteStopSize / 2,
        place.belowBy === undefined ? RouteStopSize / 2 : -place.belowBy,
      ],
    }),
    title,
    alt: title,
  }).bindTooltip(
    `<b>Stop ${numbers}</b> of ${escapeHtml(stop.route)}<br>${escapeHtml(stop.station)}`,
  );
}

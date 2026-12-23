import * as L from 'leaflet';

import { escapeHtml } from './map/map-model';

const RouteStopSize = 22;
const DashLength = 14;

export type FitVisible = (bounds: L.LatLngBounds, margin: number, maxZoom?: number) => void;

export interface OutlineLook {
  pane: string;
  renderer: L.Renderer | undefined;
  weight: number;
}

export function routeOutline(
  line: L.LatLngExpression[],
  colour: string,
  look: OutlineLook,
): L.Polyline {
  return L.polyline(line, {
    pane: look.pane,
    renderer: look.renderer,
    color: colour,
    weight: look.weight,
    opacity: 0.95,
    interactive: false,
    className: 'route-outline',
  });
}

export interface DashTurn {
  turn: number;
  of: number;
}

export function dashedOutline(
  line: L.LatLngExpression[],
  colour: string,
  { turn, of }: DashTurn,
  look: OutlineLook,
): L.Polyline {
  return L.polyline(line, {
    pane: look.pane,
    renderer: look.renderer,
    color: colour,
    weight: look.weight,
    opacity: 0.95,
    lineCap: 'butt',
    dashArray: `${DashLength} ${DashLength * Math.max(1, of - 1)}`,
    dashOffset: `${-DashLength * turn}`,
    interactive: false,
    className: 'route-outline dashed',
  });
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

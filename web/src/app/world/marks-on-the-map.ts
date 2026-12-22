import * as L from 'leaflet';

import { escapeHtml } from './map/map-model';

export interface TooltipText {
  title: string;
  status: string | null;
  lines: string[];
}

export function tooltipOf({ title, status, lines }: TooltipText): string {
  return [`<b>${escapeHtml(title)}</b>`, ...[status ?? [], lines].flat().map(escapeHtml)].join(
    '<br>',
  );
}

export interface TurnedMark {
  shape: string;
  size: number;
  towards: { x: number; y: number };
  rightOfLine?: number;
  className: string;
}

export function turnedMark({
  shape,
  size,
  towards,
  rightOfLine = 0,
  className,
}: TurnedMark): L.DivIcon {
  const length = Math.hypot(towards.x, towards.y) || 1;
  const [dx, dy] = [towards.x / length, towards.y / length];
  const angle = Math.round((Math.atan2(dy, dx) * 180) / Math.PI);
  return L.divIcon({
    className,
    html:
      `<svg width="${size}" height="${size}" viewBox="0 0 16 16" ` +
      `style="transform: rotate(${angle}deg); display: block">${shape}</svg>`,
    iconSize: [size, size],
    iconAnchor: [size / 2 + dy * rightOfLine, size / 2 - dx * rightOfLine],
  });
}

export function showFromZoom(
  map: L.Map | undefined,
  marks: L.LayerGroup,
  lines: L.LayerGroup,
  zoom: number,
): void {
  if (!map?.hasLayer(lines)) return;
  if (map.getZoom() >= zoom) marks.addTo(map);
  else marks.remove();
}

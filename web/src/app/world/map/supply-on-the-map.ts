// PROTOTYPE (#565), throwaway: what the Unused supply and Unknown supply tabs list, on the map.
import { signal } from '@angular/core';
import * as L from 'leaflet';

import { PositionDocument } from '../../api/models/position-document';
import { layerOnTheMap } from './layer-on-the-map';
import { escapeHtml, toMapPoint } from './map-model';

export interface SuppliedPlace {
  readonly id: string;
  readonly item: string;
  readonly icon: string | null;
  readonly rate: number;
  /** What part of what it offers is left, for unused supply. */
  readonly left: number | null;
  readonly colour: string;
  readonly position: PositionDocument;
  readonly says: string;
}

export const supplyColours = { left: '#ffca28', taken: '#546e7a', confirmed: '#66bb6a', assumed: '#ffa726', short: '#ef5350' };

const Pane = 'supply';
const LabelsFromZoom = -1;

interface Pile { places: SuppliedPlace[]; at: L.Point; rate: number }

export function supplyOnTheMap(view: {
  readonly places: () => readonly SuppliedPlace[];
  readonly rateText: (rate: number) => string;
  readonly choose: (id: string) => void;
}): { attach(map: L.Map): void } {
  const markers = L.layerGroup();
  const zoom = signal(0);

  const pilesOf = (map: L.Map): Pile[] => {
    const piles: Pile[] = [];
    for (const place of [...view.places()].sort((a, b) => b.rate - a.rate)) {
      const at = map.project(toMapPoint(place.position));
      const near = piles.find((p) => p.places[0].item === place.item && p.places[0].colour === place.colour && p.at.distanceTo(at) < 30);
      if (near) { near.places.push(place); near.rate += place.rate; }
      else piles.push({ places: [place], at, rate: place.rate });
    }
    return piles;
  };

  return layerOnTheMap({
    add: (map) => {
      map.createPane(Pane).style.zIndex = '610';
      zoom.set(map.getZoom());
      map.on('zoomend', () => zoom.set(map.getZoom()));
      markers.addTo(map);
    },
    draws: [
      (map) => {
        const labelled = zoom() >= LabelsFromZoom;
        markers.clearLayers();
        const piles = pilesOf(map);
        const most = Math.max(1, ...piles.map((p) => p.rate));
        for (const pile of piles) {
          const [first] = pile.places;
          const n = pile.places.length;
          const size = Math.round(20 + 18 * Math.sqrt(pile.rate / most));
          const left = first.left === null ? null : pile.places.reduce((sum, p) => sum + p.rate, 0) / pile.places.reduce((sum, p) => sum + p.rate / p.left!, 0);
          const ring = left === null ? first.colour : `conic-gradient(${supplyColours.left} ${100 * left}%, ${supplyColours.taken} 0)`;
          const picture = first.icon ? `<img src="${escapeHtml(first.icon)}" alt="" style="width:100%;height:100%;object-fit:contain">` : '';
          const text = labelled ? view.rateText(pile.rate) + (n > 1 ? ` from ${n}` : '') : n > 1 ? `${n}×` : '';
          const mark = first.left === null ? `<b style="position:absolute;right:-5px;top:-5px;width:13px;height:13px;border-radius:50%;background:${first.colour};color:#102027;font:700 10px/13px Roboto,sans-serif;text-align:center">?</b>` : '';
          L.marker(toMapPoint(first.position), {
            pane: Pane,
            zIndexOffset: Math.round(pile.rate),
            icon: L.divIcon({
              className: 'supply-mark',
              iconSize: [size, size],
              html:
                `<div style="position:relative;width:${size}px;height:${size}px;box-sizing:border-box;padding:3px;border-radius:50%;background:${ring};box-shadow:0 0 0 1.5px #0b1114">` +
                `<div style="width:100%;height:100%;box-sizing:border-box;padding:1px;border-radius:50%;background:#1b2529">${picture}</div>${mark}</div>` +
                (text ? `<span style="position:absolute;left:50%;top:100%;transform:translate(-50%,2px);padding:0 5px;border-radius:4px;background:#0b1114d9;color:#fff;font:600 11px/15px Roboto,sans-serif;white-space:nowrap">${text}</span>` : ''),
            }),
          })
            .bindTooltip(n > 1 ? `<b>${n} × ${first.says.split('<br>')[0].replace(/<\/?b>/g, '')}</b><br>${view.rateText(pile.rate)} together<br>Click to zoom in` : first.says, { direction: 'top', offset: [0, -size / 2] })
            .on('click', () => {
              if (n === 1) { view.choose(first.id); return; }
              map.fitBounds(L.latLngBounds(pile.places.map((p) => toMapPoint(p.position))), { maxZoom: Math.max(1, map.getZoom() + 1), padding: [60, 60] });
            })
            .addTo(markers);
        }
      },
    ],
  });
}

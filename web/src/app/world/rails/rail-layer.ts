import * as L from 'leaflet';

import { RailsResponse } from '../../api/models/rails-response';
import { SignalResponse } from '../../api/models/signal-response';
import { TrackResponse } from '../../api/models/track-response';
import { Position } from '../../shared/display';
import { sampleCurve } from '../map/map-model';

export const blockColours = [
  '#42a5f5',
  '#66bb6a',
  '#ffa726',
  '#ec407a',
  '#26c6da',
  '#ab47bc',
  '#ffee58',
  '#8d6e63',
];

export const blockColour = (block: number): string => blockColours[block % blockColours.length];

export const signalShapes = {
  block: '<polygon points="1,1 15,8 1,15" fill="#fafafa" stroke="#000" stroke-width="1.5"/>',
  path:
    '<polygon points="1,1 15,8 1,15" fill="#ffb300" stroke="#000" stroke-width="1.5"/>' +
    '<circle cx="6" cy="8" r="2.4" fill="#000"/>',
};

const signalNames = { block: 'Block signal', path: 'Path signal' };

const Pane = 'rails';
const AboveBuildingsBelowMarkers = '450';
const Casing = '#111111';
const CasingWeight = 7;
const TrackWeight = 4;
const Hatching = '2 5';
const SignalSize = 18;
const SignalBesideTrack = 8;

const fromMetres = (position: Position): [number, number] => [-position.y, position.x];

export class RailLayer {
  private readonly tracks = L.layerGroup();
  private map?: L.Map;
  private renderer?: L.Renderer;

  attach(map: L.Map): void {
    const pane = map.createPane(Pane);
    pane.style.zIndex = AboveBuildingsBelowMarkers;
    pane.style.pointerEvents = 'none';
    this.renderer = L.svg({ pane: Pane }) ?? undefined;
    this.map = map;
  }

  draw(rails: RailsResponse | undefined, shown: boolean): void {
    if (!this.map) return;

    this.tracks.clearLayers();
    if (!shown || !rails?.holdsRails) {
      this.tracks.remove();
      return;
    }
    const networks = Math.max(0, ...rails.tracks.map((track) => track.railNetwork + 1));
    for (const track of rails.tracks) this.drawTrack(track, networks);
    for (const signal of rails.signals) this.drawSignal(signal);
    this.tracks.addTo(this.map);
  }

  private drawTrack(track: TrackResponse, networks: number): void {
    const line = sampleCurve(track.curve, fromMetres);
    const look: L.PolylineOptions = { pane: Pane, renderer: this.renderer, lineCap: 'butt' };
    L.polyline(line, {
      ...look,
      color: Casing,
      weight: CasingWeight,
      opacity: 0.9,
      interactive: false,
      className: 'track-casing',
    }).addTo(this.tracks);
    L.polyline(line, {
      ...look,
      color: blockColour(track.blockColour),
      weight: TrackWeight,
      opacity: 1,
      className: `track block-${track.block}`,
    })
      .bindTooltip(
        `<b>Track</b> · ${Math.round(track.lengthMetres)} m<br>` +
          `${track.pathBlock ? 'Path block' : 'Block'} ${track.block + 1}<br>` +
          `Rail network ${track.railNetwork + 1} of ${networks}`,
        { sticky: true },
      )
      .addTo(this.tracks);
    if (track.pathBlock) {
      L.polyline(line, {
        ...look,
        color: Casing,
        weight: TrackWeight,
        dashArray: Hatching,
        interactive: false,
        className: 'path-block-hatching',
      }).addTo(this.tracks);
    }
  }

  private drawSignal(signal: SignalResponse): void {
    const length = Math.hypot(signal.towards.x, signal.towards.y) || 1;
    const [dx, dy] = [signal.towards.x / length, signal.towards.y / length];
    const angle = Math.round((Math.atan2(dy, dx) * 180) / Math.PI);
    const [right, down] = [-dy * SignalBesideTrack, dx * SignalBesideTrack];
    const name = signalNames[signal.kind];
    L.marker(fromMetres(signal.at), {
      icon: L.divIcon({
        className: `signal ${signal.kind}-signal`,
        html:
          `<svg width="${SignalSize}" height="${SignalSize}" viewBox="0 0 16 16" ` +
          `style="transform: rotate(${angle}deg); display: block">${signalShapes[signal.kind]}</svg>`,
        iconSize: [SignalSize, SignalSize],
        iconAnchor: [SignalSize / 2 - right, SignalSize / 2 - down],
      }),
      title: name,
      alt: name,
    })
      .bindTooltip(`<b>${name}</b>${signal.twoWay ? '<br>One of a two-way pair' : ''}`)
      .addTo(this.tracks);
  }
}

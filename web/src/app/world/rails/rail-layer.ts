import * as L from 'leaflet';

import { RailsResponse } from '../../api/models/rails-response';
import { TrackResponse } from '../../api/models/track-response';
import { Position } from '../../shared/display';
import { sampleCurve } from '../map/map-model';

export const railNetworkColours = [
  '#42a5f5',
  '#66bb6a',
  '#ffa726',
  '#ec407a',
  '#26c6da',
  '#ab47bc',
  '#ffee58',
  '#8d6e63',
];

export const railNetworkColour = (network: number): string =>
  railNetworkColours[network % railNetworkColours.length];

const Pane = 'rails';
const AboveBuildingsBelowMarkers = '450';
const Casing = '#111111';
const CasingWeight = 7;
const TrackWeight = 4;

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
      color: railNetworkColour(track.railNetwork),
      weight: TrackWeight,
      opacity: 1,
      className: `track rail-network-${track.railNetwork}`,
    })
      .bindTooltip(
        `<b>Track</b> · ${Math.round(track.lengthMetres)} m<br>` +
          `Rail network ${track.railNetwork + 1} of ${networks}`,
        { sticky: true },
      )
      .addTo(this.tracks);
  }
}

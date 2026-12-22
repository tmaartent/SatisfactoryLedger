import * as L from 'leaflet';

import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { Position } from '../../shared/display';
import { sampleCurve } from '../map/map-model';
import { PathLooks } from './path-looks';

const Pane = 'vehicle-paths';
const BelowTheRails = '449';
const StationPane = 'truck-stations';
const AboveLeafletsSvgAt200 = '201';
const Casing = '#111111';
const CasingWeight = 6;
const PathWeight = 3;
const Hatching = '2 5';
const PickedColour = '#ffeb3b';
const PickedWeight = 13;
const WayMarkSize = 14;
const WayMarksFromZoom = 1;
const StationSize = 16;

const fromMetres = (position: Position): [number, number] => [-position.y, position.x];

export class VehiclePathLayer {
  private readonly paths = L.layerGroup();
  private readonly wayMarks = L.layerGroup();
  private readonly picked = L.layerGroup();
  private readonly stations = L.layerGroup();
  private map?: L.Map;
  private renderer?: L.Renderer;

  constructor(private readonly onPick: (path: string | null) => void) {}

  attach(map: L.Map): void {
    const pane = map.createPane(Pane);
    pane.style.zIndex = BelowTheRails;
    map.createPane(StationPane, pane).style.zIndex = AboveLeafletsSvgAt200;
    this.renderer = L.svg({ pane: Pane }) ?? undefined;
    this.map = map;
    map.on('zoomend', () => this.showWayMarksWhenZoomedIn());
    map.on('click', () => this.onPick(null));
  }

  draw(
    paths: readonly MapVehiclePath[],
    stations: readonly MapTruckStation[],
    looks: PathLooks,
    shown: boolean,
    picked: string | null,
  ): void {
    if (!this.map) return;
    const groups = [this.paths, this.wayMarks, this.picked, this.stations];
    for (const group of groups) group.clearLayers();
    if (!shown || paths.length + stations.length === 0) {
      for (const group of groups) group.remove();
      return;
    }
    for (const path of paths) this.drawPath(path, looks, path.id === picked);
    for (const station of stations) this.drawStation(station, looks, station.id === picked);
    this.picked.addTo(this.map);
    this.paths.addTo(this.map);
    this.stations.addTo(this.map);
    this.showWayMarksWhenZoomedIn();
  }

  private drawStation(station: MapTruckStation, looks: PathLooks, picked: boolean): void {
    const look = looks.station(station.id);
    L.marker(fromMetres(station.place), {
      pane: StationPane,
      keyboard: false,
      title: station.name,
      icon: L.divIcon({
        className: '',
        html:
          `<div class="truck-station ${look.form}${look.refuels ? ' refuels' : ''}${picked ? ' picked' : ''}" ` +
          `style="background: ${look.colour}">${look.letter}</div>`,
        iconSize: [StationSize, StationSize],
        iconAnchor: [StationSize / 2, StationSize / 2],
      }),
    })
      .on('click', (event: L.LeafletMouseEvent) => {
        L.DomEvent.stopPropagation(event);
        this.onPick(station.id);
      })
      .addTo(this.stations);
  }

  private showWayMarksWhenZoomedIn(): void {
    if (!this.map || !this.map.hasLayer(this.paths)) return;
    if (this.map.getZoom() >= WayMarksFromZoom) this.wayMarks.addTo(this.map);
    else this.wayMarks.remove();
  }

  private drawPath(path: MapVehiclePath, looks: PathLooks, picked: boolean): void {
    const look = looks.of(path.id);
    const line = sampleCurve(path.curve, fromMetres);
    if (line.length < 2) return;
    const style: L.PolylineOptions = { pane: Pane, renderer: this.renderer, lineCap: 'butt' };
    if (picked)
      L.polyline(line, {
        ...style,
        color: PickedColour,
        weight: PickedWeight,
        opacity: 0.8,
        interactive: false,
        className: 'picked-vehicle-path',
      }).addTo(this.picked);
    L.polyline(line, {
      ...style,
      color: Casing,
      weight: CasingWeight,
      opacity: look.kind === 'unused' ? 0.5 : 0.9,
      interactive: false,
      className: 'vehicle-path-casing',
    }).addTo(this.paths);
    L.polyline(line, {
      ...style,
      color: look.colour,
      weight: PathWeight,
      dashArray: look.dashes ?? undefined,
      className: `vehicle-path ${look.kind}${look.hatched ? ' intersection' : ''}`,
    })
      .on('click', (event: L.LeafletMouseEvent) => {
        L.DomEvent.stopPropagation(event);
        this.onPick(path.id);
      })
      .addTo(this.paths);
    if (look.hatched)
      L.polyline(line, {
        ...style,
        color: Casing,
        weight: PathWeight,
        dashArray: Hatching,
        interactive: false,
        className: 'intersection-hatching',
      }).addTo(this.paths);
    if (look.showsWay) this.drawWayMark(line, look.colour);
  }

  private drawWayMark(line: [number, number][], colour: string): void {
    const middle = Math.floor((line.length - 1) / 2);
    const [from, to] = [line[middle], line[middle + 1]];
    const angle = Math.round((Math.atan2(-(to[0] - from[0]), to[1] - from[1]) * 180) / Math.PI);
    L.marker([(from[0] + to[0]) / 2, (from[1] + to[1]) / 2], {
      pane: Pane,
      interactive: false,
      icon: L.divIcon({
        className: 'vehicle-path-way',
        html:
          `<svg width="${WayMarkSize}" height="${WayMarkSize}" viewBox="0 0 16 16" ` +
          `style="transform: rotate(${angle}deg); display: block">` +
          `<polyline points="4,2 11,8 4,14" fill="none" stroke="${Casing}" stroke-width="5"/>` +
          `<polyline points="4,2 11,8 4,14" fill="none" stroke="${colour}" stroke-width="2.5"/></svg>`,
        iconSize: [WayMarkSize, WayMarkSize],
        iconAnchor: [WayMarkSize / 2, WayMarkSize / 2],
      }),
    }).addTo(this.wayMarks);
  }
}

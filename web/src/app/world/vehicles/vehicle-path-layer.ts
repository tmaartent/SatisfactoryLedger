import * as L from 'leaflet';

import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { escapeHtml, fromMetres, sampleCurve } from '../map/map-model';
import { showFromZoom, tooltipOf, turnedMark } from '../marks-on-the-map';
import { PathLooks } from './path-looks';
import { truckStationName, truckStationText, vehiclePathText } from './vehicle-path-facts';
import { VehicleRoute } from './vehicle-route';
import { pickedOutline, routeOutline, routeStopMarker } from '../route-on-the-map';

const Pane = 'vehicle-paths';
const BelowTheRails = '449';
const StationPane = 'truck-stations';
const AboveLeafletsSvgAt200 = '201';
const Casing = '#111111';
const CasingWeight = 6;
const PathWeight = 3;
const Hatching = '2 5';
const PickedWeight = 13;
const WayMarkSize = 14;
const WayMarksFromZoom = 1;
const StationSize = 16;
const RouteOutlineWeight = 15;
const TruckStationsFromZoom = 0;

const TooltipClass = 'vehicle-tooltip';
const OffRoute = { casing: 0.35, path: 0.4 };

export class VehiclePathLayer {
  private readonly paths = L.layerGroup();
  private readonly wayMarks = L.layerGroup();
  private readonly routeOutlines = L.layerGroup();
  private readonly routeStops = L.layerGroup();
  private readonly pickedPath = L.layerGroup();
  private readonly stations = L.layerGroup();
  private readonly lines = new Map<string, [number, number][]>();
  private readonly stationMarkers = new Map<string, L.Marker>();
  private pickedId: string | null = null;
  private map?: L.Map;
  private renderer?: L.Renderer;

  constructor(private readonly itemName: (item: string) => string) {}

  attach(map: L.Map): void {
    const pane = map.createPane(Pane);
    pane.style.zIndex = BelowTheRails;
    map.createPane(StationPane, pane).style.zIndex = AboveLeafletsSvgAt200;
    this.renderer = L.svg({ pane: Pane }) ?? undefined;
    this.map = map;
    map.on('zoomend', () => this.showMarksWhenZoomedIn());
    map.on('preclick', () => this.pick(null));
  }

  draw(
    paths: readonly MapVehiclePath[],
    stations: readonly MapTruckStation[],
    looks: PathLooks,
    shown: boolean,
    route: VehicleRoute | null = null,
  ): void {
    if (!this.map) return;
    const groups = [
      this.routeOutlines,
      this.pickedPath,
      this.paths,
      this.wayMarks,
      this.stations,
      this.routeStops,
    ];
    for (const group of groups) group.clearLayers();
    this.lines.clear();
    this.stationMarkers.clear();
    if (!shown || paths.length + stations.length === 0) {
      for (const group of groups) group.remove();
      return;
    }
    if (route)
      for (const path of paths.filter((path) => route.paths.has(path.id)))
        this.drawRouteOutline(path, route.colour);
    for (const path of paths) this.drawPath(path, looks, !route || route.paths.has(path.id));
    for (const station of stations) this.drawStation(station, looks);
    if (route) this.drawRouteStops(route, stations);
    this.routeOutlines.addTo(this.map);
    this.pickedPath.addTo(this.map);
    this.paths.addTo(this.map);
    this.routeStops.addTo(this.map);
    this.showMarksWhenZoomedIn();
  }

  private pick(id: string | null): void {
    this.pickedId = id;
    this.highlightPicked();
  }

  private highlightPicked(): void {
    for (const [id, marker] of this.stationMarkers)
      marker.getElement()?.firstElementChild?.classList.toggle('picked', id === this.pickedId);
    this.pickedPath.clearLayers();
    const line = this.pickedId === null ? undefined : this.lines.get(this.pickedId);
    if (!line) return;
    pickedOutline(line, 'picked-vehicle-path', {
      pane: Pane,
      renderer: this.renderer,
      weight: PickedWeight,
    }).addTo(this.pickedPath);
    this.pickedPath.invoke('bringToBack');
    this.routeOutlines.invoke('bringToBack');
  }

  private drawStation(station: MapTruckStation, looks: PathLooks): void {
    const look = looks.station(station.id);
    const marker = L.marker(fromMetres(station.place), {
      pane: StationPane,
      keyboard: false,
      icon: L.divIcon({
        className: '',
        html:
          `<div class="truck-station ${look.form}${look.refuels ? ' refuels' : ''}" ` +
          `role="img" aria-label="${escapeHtml(truckStationName(station))}" ` +
          `style="background: ${look.colour}">${look.letter}</div>`,
        iconSize: [StationSize, StationSize],
        iconAnchor: [StationSize / 2, StationSize / 2],
      }),
    })
      .bindTooltip(tooltipOf(truckStationText(station, looks, this.itemName)), {
        className: TooltipClass,
      })
      .on('click', () => this.pick(station.id))
      .addTo(this.stations);
    this.stationMarkers.set(station.id, marker);
  }

  private showMarksWhenZoomedIn(): void {
    showFromZoom(this.map, this.stations, this.paths, TruckStationsFromZoom);
    showFromZoom(this.map, this.wayMarks, this.paths, WayMarksFromZoom);
    this.highlightPicked();
  }

  routeBounds(paths: readonly MapVehiclePath[], route: VehicleRoute | null): L.LatLngBounds | null {
    const points = paths
      .filter((path) => route?.paths.has(path.id))
      .flatMap((path) => sampleCurve(path.curve, fromMetres));
    return points.length > 0 ? L.latLngBounds(points) : null;
  }

  private drawRouteOutline(path: MapVehiclePath, colour: string): void {
    routeOutline(sampleCurve(path.curve, fromMetres), colour, {
      pane: Pane,
      renderer: this.renderer,
      weight: RouteOutlineWeight,
    }).addTo(this.routeOutlines);
  }

  private drawRouteStops(route: VehicleRoute, stations: readonly MapTruckStation[]): void {
    for (const station of stations) {
      const numbers = route.stops.get(station.id);
      if (!numbers) continue;
      routeStopMarker(
        {
          at: fromMetres(station.place),
          numbers,
          station: truckStationName(station),
          route: route.name,
          colour: route.colour,
        },
        { pane: StationPane, belowBy: StationSize / 2 },
      ).addTo(this.routeStops);
    }
  }

  private drawPath(path: MapVehiclePath, looks: PathLooks, onRoute: boolean): void {
    const look = looks.of(path.id);
    const line = sampleCurve(path.curve, fromMetres);
    if (line.length < 2) return;
    this.lines.set(path.id, line);
    const style: L.PolylineOptions = { pane: Pane, renderer: this.renderer, lineCap: 'butt' };
    L.polyline(line, {
      ...style,
      color: Casing,
      weight: CasingWeight,
      opacity: onRoute ? (look.kind === 'unused' ? 0.5 : 0.9) : OffRoute.casing,
      interactive: false,
      className: 'vehicle-path-casing',
    }).addTo(this.paths);
    L.polyline(line, {
      ...style,
      color: look.colour,
      weight: PathWeight,
      dashArray: look.dashes ?? undefined,
      opacity: onRoute ? 1 : OffRoute.path,
      className:
        `vehicle-path ${look.kind}${look.hatched ? ' intersection' : ''}` +
        `${onRoute ? '' : ' off-route'}`,
    })
      .bindTooltip(tooltipOf(vehiclePathText(path, looks)), {
        sticky: true,
        className: TooltipClass,
      })
      .on('click', () => this.pick(path.id))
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
    this.drawWayMark(line, look.colour);
  }

  private drawWayMark(line: [number, number][], colour: string): void {
    const middle = Math.floor((line.length - 1) / 2);
    const [from, to] = [line[middle], line[middle + 1]];
    L.marker([(from[0] + to[0]) / 2, (from[1] + to[1]) / 2], {
      pane: Pane,
      interactive: false,
      icon: turnedMark({
        shape:
          `<polyline points="4,2 11,8 4,14" fill="none" stroke="${Casing}" stroke-width="5"/>` +
          `<polyline points="4,2 11,8 4,14" fill="none" stroke="${colour}" stroke-width="2.5"/>`,
        size: WayMarkSize,
        towards: { x: to[1] - from[1], y: from[0] - to[0] },
        className: 'vehicle-path-way',
      }),
    }).addTo(this.wayMarks);
  }
}

import * as L from 'leaflet';

import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { TruckStationFinding } from '../../api/models/truck-station-finding';
import { VehiclePathDesignRiskKind } from '../../api/models/vehicle-path-design-risk-kind';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { escapeHtml, fromMetres, sampleCurve } from '../map/map-model';
import { showFromZoom, tooltipOf, turnedMark } from '../marks-on-the-map';
import { pathDesign } from './path-design';
import { PathLooks } from './path-looks';
import { truckStationName, truckStationText, vehiclePathText } from './vehicle-path-facts';
import { VehicleRoute } from './vehicle-route';
import { pickedColour, pickedPathColour } from '../route-colours';
import { pickedOutline, routeOutline, routeStopMarker } from '../route-on-the-map';

const Pane = 'vehicle-paths';
const BelowTheRails = '449';
const StationPane = 'truck-stations';
const AboveLeafletsSvgAt200 = '201';
const Casing = '#111111';
const CasingWeight = 6;
const PathWeight = 3;
const TouchWeight = 28;
const PickedWeight = 13;
const WayMarkSize = 14;
const WayMarksFromZoom = 1;
const StationSize = 16;
const RouteOutlineWeight = 15;
export const TruckStationsFromZoom = 0;
const RiskDot = 10;
const PickedRiskRadius = 22;
const riskDotOffsets: Record<VehiclePathDesignRiskKind, [number, number]> = {
  stationOffThePaths: [9, -9],
  deadEnd: [0, 0],
};

const TooltipClass = 'vehicle-tooltip';
const OffRoute = { casing: 0.35, path: 0.4 };

export interface RoutesOnTheMap {
  readonly chosen: VehicleRoute | null;
  readonly atRisk: readonly VehicleRoute[];
}

export interface ClickedPath {
  readonly id: string;
  readonly at: L.LatLng;
}

export class VehiclePathLayer {
  private readonly touchTargets = L.layerGroup();
  private readonly paths = L.layerGroup();
  private readonly wayMarks = L.layerGroup();
  private readonly routeOutlines = L.layerGroup();
  private readonly routeStops = L.layerGroup();
  private readonly pickedPath = L.layerGroup();
  private readonly stations = L.layerGroup();
  private readonly risks = L.layerGroup();
  private readonly pickedRisk = L.layerGroup();
  private readonly lines = new Map<string, [number, number][]>();
  private readonly stationMarkers = new Map<string, L.Marker>();
  private pickedId: string | null = null;
  private map?: L.Map;
  private renderer?: L.Renderer;

  constructor(
    private readonly itemName: (item: string) => string,
    private readonly pathClicked: (clicked: ClickedPath | null) => void,
    private readonly choosesAnArea: () => boolean,
  ) {}

  attach(map: L.Map): HTMLElement {
    const pane = map.createPane(Pane);
    pane.style.zIndex = BelowTheRails;
    map.createPane(StationPane, pane).style.zIndex = AboveLeafletsSvgAt200;
    this.renderer = L.svg({ pane: Pane }) ?? undefined;
    this.map = map;
    this.risks.addTo(map);
    this.pickedRisk.addTo(map);
    map.on('zoomend', () => this.showMarksWhenZoomedIn());
    map.on('preclick', () => {
      this.pick(null);
      this.pathClicked(null);
    });
    return pane;
  }

  draw(
    paths: readonly MapVehiclePath[],
    stations: readonly MapTruckStation[],
    looks: PathLooks,
    shown: boolean,
    { chosen, atRisk }: RoutesOnTheMap,
    stationFindings: ReadonlyMap<string, TruckStationFinding>,
  ): void {
    if (!this.map) return;
    const groups = [
      this.routeOutlines,
      this.pickedPath,
      this.touchTargets,
      this.paths,
      this.wayMarks,
      this.stations,
      this.routeStops,
    ];
    const told = [...this.stationMarkers].find(([, marker]) => marker.isTooltipOpen())?.[0];
    for (const group of groups) group.clearLayers();
    this.lines.clear();
    this.stationMarkers.clear();
    if (!shown || paths.length + stations.length === 0) {
      for (const group of groups) group.remove();
      return;
    }
    const routes = atRisk.length === 0 && chosen ? [chosen] : atRisk;
    const routesAlong = (path: MapVehiclePath) =>
      routes.filter((route) => route.paths.has(path.id));
    for (const path of paths) this.drawRouteOutlines(path, routesAlong(path), atRisk.length > 1);
    for (const path of paths) this.drawTouchTarget(path);
    for (const path of paths)
      this.drawPath(path, looks, routes.length === 0 || routesAlong(path).length > 0);
    for (const station of stations)
      this.drawStation(station, looks, stationFindings.get(station.id));
    if (chosen) this.drawRouteStops(chosen, stations);
    this.routeOutlines.addTo(this.map);
    this.pickedPath.addTo(this.map);
    this.touchTargets.addTo(this.map);
    this.paths.addTo(this.map);
    this.routeStops.addTo(this.map);
    this.showMarksWhenZoomedIn();
    if (told) this.stationMarkers.get(told)?.openTooltip();
  }

  drawRisks(
    risks: readonly VehiclePathDesignRiskResponse[],
    choose: (risk: VehiclePathDesignRiskResponse) => void,
  ): void {
    this.risks.clearLayers();
    for (const risk of risks) {
      if (!risk.position) continue;
      const [x, y] = riskDotOffsets[risk.kind];
      const place = pathDesign.placeOf(risk);
      L.marker(fromMetres(risk.position), {
        icon: L.divIcon({
          html: `<span style="background-color: ${pathDesign.colours[risk.kind]}"></span>`,
          className: 'design-risk',
          iconSize: [RiskDot, RiskDot],
          iconAnchor: [RiskDot / 2 - x, RiskDot / 2 - y],
        }),
        title: place,
        alt: place,
      })
        .on('click', () => choose(risk))
        .addTo(this.risks);
    }
  }

  highlight(
    paths: readonly MapVehiclePath[],
    risk: Pick<VehiclePathDesignRiskResponse, 'paths' | 'position'> | null,
  ): L.LatLngBounds | null {
    this.pickedRisk.clearLayers();
    if (!this.map || !risk) return null;
    const lit = new Set(risk.paths);
    const lines = paths
      .filter((path) => lit.has(path.id))
      .map((path) => sampleCurve(path.curve, fromMetres));
    const look = { pane: Pane, renderer: this.renderer };
    for (const line of lines)
      pickedOutline(line, pickedColour, 'picked-risk', { ...look, weight: PickedWeight })
        .addTo(this.pickedRisk)
        .bringToBack();
    const marked: L.LatLngTuple[] = lines.flat();
    if (risk.position) {
      const at = fromMetres(risk.position);
      marked.push(at);
      L.circleMarker(at, {
        ...look,
        radius: PickedRiskRadius,
        color: pickedColour,
        weight: 3,
        fill: false,
        interactive: false,
        className: 'picked-risk-place',
      }).addTo(this.pickedRisk);
    }
    return marked.length > 0 ? L.latLngBounds(marked) : null;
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
    pickedOutline(line, pickedPathColour, 'picked-vehicle-path', {
      pane: Pane,
      renderer: this.renderer,
      weight: PickedWeight,
    }).addTo(this.pickedPath);
    this.pickedPath.invoke('bringToBack');
    this.routeOutlines.invoke('bringToBack');
  }

  private drawStation(
    station: MapTruckStation,
    looks: PathLooks,
    finding: TruckStationFinding | undefined,
  ): void {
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
      .bindTooltip(tooltipOf(truckStationText(station, this.itemName, finding)), {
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

  private drawRouteOutlines(
    path: MapVehiclePath,
    routes: readonly VehicleRoute[],
    dashed: boolean,
  ): void {
    const line = sampleCurve(path.curve, fromMetres);
    const look = { pane: Pane, renderer: this.renderer, weight: RouteOutlineWeight };
    routes.forEach(({ colour }, turn) =>
      routeOutline(line, colour, look, dashed ? { turn, of: routes.length } : null).addTo(
        this.routeOutlines,
      ),
    );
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

  private click(id: string, at: L.LatLng): void {
    if (this.choosesAnArea()) return;
    this.pick(id);
    this.pathClicked({ id, at });
  }

  private drawTouchTarget({ id, curve }: MapVehiclePath): void {
    const line = sampleCurve(curve, fromMetres);
    if (line.length < 2) return;
    L.polyline(line, {
      pane: Pane,
      renderer: this.renderer,
      weight: TouchWeight,
      opacity: 0,
      className: 'vehicle-path-touch',
    })
      .on('click', ({ latlng }: L.LeafletMouseEvent) => this.click(id, latlng))
      .addTo(this.touchTargets);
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
      opacity: onRoute ? (look.unused ? 0.5 : 0.9) : OffRoute.casing,
      interactive: false,
      className: 'vehicle-path-casing',
    }).addTo(this.paths);
    const drawn = L.polyline(line, {
      ...style,
      color: look.colour,
      weight: PathWeight,
      dashArray: look.dashes ?? undefined,
      opacity: onRoute ? 1 : OffRoute.path,
      className:
        `vehicle-path ${look.kind}${look.unused ? ' unused' : ''}` +
        `${onRoute ? '' : ' off-route'}`,
    })
      .bindTooltip(tooltipOf(vehiclePathText(path)), {
        sticky: true,
        className: TooltipClass,
      })
      .on('click', ({ latlng }: L.LeafletMouseEvent) => {
        drawn.closeTooltip();
        this.click(path.id, latlng);
      })
      .addTo(this.paths);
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

import * as L from 'leaflet';

import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehicle } from '../../api/models/map-vehicle';
import { escapeHtml, fromMetres } from '../map/map-model';
import { tooltipOf } from '../marks-on-the-map';
import { ListedVehicle } from './vehicle-listing';
import { savedVehicleText } from './vehicle-path-facts';

const VehiclePane = 'vehicles';
const AboveTheTruckStations = '202';
const AboveTheOtherVehicles = 10_000;
const DockedWithinMetres = 3;
const AboveAMarker: L.PointTuple = [0, -16];
const AboveADockedMarker: L.PointTuple = [-20, -16];

export interface VehicleOnTheMap extends Pick<
  ListedVehicle,
  'id' | 'name' | 'kind' | 'colour' | 'error'
> {
  readonly place: MapVehicle['place'];
  readonly yaw: number;
  readonly docked: boolean;
}

export function vehiclesWhereTheyStood(
  vehicles: readonly MapVehicle[],
  stations: readonly MapTruckStation[],
  listed: readonly ListedVehicle[],
): VehicleOnTheMap[] {
  const stood = new Map(vehicles.map((vehicle) => [vehicle.id, vehicle]));
  return listed.flatMap(({ id, name, kind, colour, error }) => {
    const vehicle = stood.get(id);
    if (!vehicle) return [];
    const { place, yaw } = vehicle;
    const docked = stations.some(
      (station) =>
        Math.hypot(station.place.x - place.x, station.place.y - place.y) <= DockedWithinMetres,
    );
    return [{ id, name, kind, colour, error, place, yaw: Math.round(yaw), docked }];
  });
}

export class VehicleMarkers {
  private readonly markers = L.layerGroup();
  private readonly byVehicle = new Map<string, L.Marker>();
  private chosen: string | null = null;

  constructor(private readonly clicked: (vehicle: string) => void) {}

  attach(map: L.Map, beside: HTMLElement): void {
    const pane = map.createPane(VehiclePane, beside);
    pane.style.zIndex = AboveTheTruckStations;
    const size = (zoom: number) =>
      pane.style.setProperty('--vehicle-size', `${vehicleMarkerSize(zoom)}px`);
    size(map.getZoom());
    map.on('zoomanim', ({ zoom }: L.ZoomAnimEvent) => size(zoom));
    map.on('zoom', () => size(map.getZoom()));
    this.markers.addTo(map);
  }

  draw(vehicles: readonly VehicleOnTheMap[]): void {
    this.markers.clearLayers();
    this.byVehicle.clear();
    for (const vehicle of vehicles) {
      const marker = L.marker(fromMetres(vehicle.place), {
        pane: VehiclePane,
        keyboard: false,
        icon: L.divIcon({ className: '', html: markerHtml(vehicle), iconSize: [0, 0] }),
      })
        .bindTooltip(tooltipOf(savedVehicleText(vehicle)), {
          className: 'vehicle-tooltip',
          direction: 'top',
          offset: vehicle.docked ? AboveADockedMarker : AboveAMarker,
        })
        .on('click', () => this.clicked(vehicle.id))
        .addTo(this.markers);
      this.byVehicle.set(vehicle.id, marker);
    }
    this.standOut(this.chosen);
  }

  standOut(chosen: string | null): void {
    this.chosen = chosen;
    for (const [vehicle, marker] of this.byVehicle) {
      const drawn = marker.getElement()?.firstElementChild;
      drawn?.classList.toggle('chosen', vehicle === chosen);
      drawn?.classList.toggle('faded', chosen !== null && vehicle !== chosen);
      marker.setZIndexOffset(vehicle === chosen ? AboveTheOtherVehicles : 0);
    }
  }
}

const vehicleMarkerSize = (zoom: number): number =>
  Math.round(Math.min(24, Math.max(12, 20 * 2 ** (zoom / 2))));

const markerHtml = ({ name, colour, error, yaw, docked }: VehicleOnTheMap): string =>
  `<button type="button" tabindex="-1" ` +
  `class="vehicle-marker${error ? ' with-error' : ''}${docked ? ' docked' : ''}" ` +
  `aria-label="${escapeHtml(name)}" style="--vehicle: ${colour}">` +
  `<svg viewBox="0 0 16 16" style="transform: rotate(${yaw}deg)">` +
  `<path d="M1.5 2.5 15 8 1.5 13.5 5 8Z"/></svg></button>`;

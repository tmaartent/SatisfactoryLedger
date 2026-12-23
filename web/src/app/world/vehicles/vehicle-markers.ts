import * as L from 'leaflet';

import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehicle } from '../../api/models/map-vehicle';
import { escapeHtml, fromMetres } from '../map/map-model';
import { tooltipOf } from '../marks-on-the-map';
import { ListedVehicle } from './vehicle-listing';
import { savedVehicleText } from './vehicle-path-facts';

const VehiclePane = 'vehicles';
const AboveTheTruckStations = '202';
const DockedWithinMetres = 3;
const AboveAMarker: L.PointTuple = [0, -16];
const AboveADockedMarker: L.PointTuple = [-20, -16];

export interface VehicleOnTheMap extends Pick<ListedVehicle, 'name' | 'kind' | 'colour' | 'error'> {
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
    return [{ name, kind, colour, error, place, yaw: Math.round(yaw), docked }];
  });
}

export class VehicleMarkers {
  private readonly markers = L.layerGroup();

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
    for (const vehicle of vehicles)
      L.marker(fromMetres(vehicle.place), {
        pane: VehiclePane,
        keyboard: false,
        icon: L.divIcon({ className: '', html: markerHtml(vehicle), iconSize: [0, 0] }),
      })
        .bindTooltip(tooltipOf(savedVehicleText(vehicle)), {
          className: 'vehicle-tooltip',
          direction: 'top',
          offset: vehicle.docked ? AboveADockedMarker : AboveAMarker,
        })
        .addTo(this.markers);
  }
}

const vehicleMarkerSize = (zoom: number): number =>
  Math.round(Math.min(24, Math.max(12, 20 * 2 ** (zoom / 2))));

const markerHtml = ({ name, colour, error, yaw, docked }: VehicleOnTheMap): string =>
  `<div class="vehicle-marker${error ? ' with-error' : ''}${docked ? ' docked' : ''}" role="img" ` +
  `aria-label="${escapeHtml(name)}" style="--vehicle: ${colour}">` +
  `<svg viewBox="0 0 16 16" style="transform: rotate(${yaw}deg)">` +
  `<path d="M1.5 2.5 15 8 1.5 13.5 5 8Z"/></svg></div>`;

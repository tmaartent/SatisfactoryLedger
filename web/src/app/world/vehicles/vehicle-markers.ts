import * as L from 'leaflet';

import { MapTruckStation } from '../../api/models/map-truck-station';
import { touchScreen } from '../../shared/touch-screen';
import { escapeHtml, fromMetres } from '../map/map-model';
import { tooltipOf } from '../marks-on-the-map';
import { savedVehicleText, VehicleAtItsSavedPlace } from './vehicle-listing';
import { TruckStationsFromZoom } from './vehicle-path-layer';

const VehiclePane = 'vehicles';
const AboveTheTruckStations = '202';
const AboveTheOtherVehicles = 10_000;
const AtAStationWithinMetres = 3;
const AboveAMarker: L.PointTuple = [0, -16];
const AboveAMarkerAside: L.PointTuple = [-20, -16];

export type VehicleOnTheMap = VehicleAtItsSavedPlace & { readonly atAStation: boolean };

export function atAStationOrNot(
  vehicles: readonly VehicleAtItsSavedPlace[],
  stations: readonly MapTruckStation[],
): VehicleOnTheMap[] {
  return vehicles.map((vehicle) => ({
    ...vehicle,
    atAStation: stations.some(
      ({ place }) =>
        Math.hypot(place.x - vehicle.place.x, place.y - vehicle.place.y) <= AtAStationWithinMetres,
    ),
  }));
}

export class VehicleMarkers {
  private readonly markers = L.layerGroup();
  private readonly byVehicle = new Map<string, L.Marker>();
  private readonly atTheStations = new Set<L.Marker>();
  private chosen: string | null = null;
  private map?: L.Map;

  constructor(private readonly clicked: (vehicle: string) => void) {}

  attach(map: L.Map, beside: HTMLElement): void {
    const pane = map.createPane(VehiclePane, beside);
    pane.style.zIndex = AboveTheTruckStations;
    const size = (zoom: number) =>
      pane.style.setProperty('--vehicle-size', `${vehicleMarkerSize(zoom)}px`);
    size(map.getZoom());
    map.on('zoomanim', ({ zoom }: L.ZoomAnimEvent) => size(zoom));
    map.on('zoom', () => size(map.getZoom()));
    map.on('zoomend', () => this.moveAsideOfTheStations());
    this.map = map;
    this.markers.addTo(map);
  }

  draw(vehicles: readonly VehicleOnTheMap[]): void {
    this.markers.clearLayers();
    this.byVehicle.clear();
    this.atTheStations.clear();
    for (const vehicle of vehicles) {
      const marker = L.marker(fromMetres(vehicle.place), {
        pane: VehiclePane,
        keyboard: false,
        icon: L.divIcon({ className: '', html: markerHtml(vehicle), iconSize: [0, 0] }),
      })
        .bindTooltip(tooltipOf(savedVehicleText(vehicle)), {
          className: 'vehicle-tooltip',
          direction: 'top',
          offset: AboveAMarker,
        })
        .on('click', () => {
          if (touchScreen()) marker.closeTooltip();
          this.clicked(vehicle.id);
        })
        .addTo(this.markers);
      this.byVehicle.set(vehicle.id, marker);
      if (vehicle.atAStation) this.atTheStations.add(marker);
    }
    this.moveAsideOfTheStations();
    this.standOut(this.chosen);
  }

  private moveAsideOfTheStations(): void {
    if (!this.map) return;
    const aside = this.map.getZoom() >= TruckStationsFromZoom;
    for (const marker of this.atTheStations) {
      marker.getElement()?.firstElementChild?.classList.toggle('aside', aside);
      const tooltip = marker.getTooltip();
      if (!tooltip) continue;
      tooltip.options.offset = aside ? AboveAMarkerAside : AboveAMarker;
      if (tooltip.isOpen()) tooltip.update();
    }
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

const markerHtml = ({ name, colour, error, yaw }: VehicleAtItsSavedPlace): string =>
  `<button type="button" tabindex="-1" class="vehicle-marker${error ? ' with-error' : ''}" ` +
  `aria-label="${escapeHtml(name)}" style="--vehicle: ${colour}">` +
  `<svg viewBox="0 0 16 16" style="transform: rotate(${Math.round(yaw)}deg)">` +
  `<path d="M1.5 2.5 15 8 1.5 13.5 5 8Z"/></svg></button>`;

import * as L from 'leaflet';

import { ListedVehicle } from './vehicle-listing';
import { VehiclePathFacts } from './vehicle-path-facts';

const PopupWidth = 260;
const PopupEdges = 52;
const PopupHeight = 240;
const LegendGap = 8;
const ClearOfTheZoomButtons = 48;
const ClearOfTheLayerButtons = 112;

export interface PathInThePopup {
  readonly at: L.LatLng;
  readonly facts: VehiclePathFacts;
  readonly vehicles: readonly ListedVehicle[] | null;
}

export class VehiclePathPopup {
  private popup?: L.Popup;
  private map?: L.Map;

  constructor(
    private readonly vehicleClicked: (vehicle: string) => void,
    private readonly closed: () => void,
  ) {}

  attach(map: L.Map): void {
    this.map = map;
  }

  draw(path: PathInThePopup | null): void {
    if (!path) {
      this.popup?.remove();
      return;
    }
    if (!this.map) return;
    if (this.popup?.getLatLng()?.equals(path.at)) {
      this.popup.setContent(this.content(path));
      return;
    }
    const popup = L.popup({
      className: 'vehicle-path-popup',
      maxWidth: PopupWidth,
      maxHeight: PopupHeight,
      closeOnClick: false,
      autoPanPaddingTopLeft: [clearOnTheLeft(this.map.getContainer()), ClearOfTheLayerButtons],
    })
      .setLatLng(path.at)
      .setContent(this.content(path))
      .on('remove', () => {
        if (this.popup !== popup) return;
        this.popup = undefined;
        this.closed();
      });
    this.popup = popup;
    popup.openOn(this.map);
  }

  private content({ facts, vehicles }: PathInThePopup): HTMLElement {
    const content = document.createElement('div');
    content.append(
      textIn('b', facts.type),
      ...facts.lines.map((line) => textIn('p', line)),
      ...this.drivenBy(vehicles),
    );
    return content;
  }

  private drivenBy(vehicles: readonly ListedVehicle[] | null): HTMLElement[] {
    if (!vehicles) return [textIn('p', "Which vehicles drive here isn't known", 'driven-by')];
    if (vehicles.length === 0) return [textIn('p', "No vehicle's route drives here", 'driven-by')];
    const list = document.createElement('ul');
    list.setAttribute('aria-label', 'Vehicles whose route drives here');
    for (const vehicle of vehicles) {
      const item = document.createElement('li');
      item.append(this.vehicleButton(vehicle));
      list.append(item);
    }
    return [textIn('p', 'Vehicles whose route drives here:', 'driven-by'), list];
  }

  private vehicleButton({ id, name, kind, colour }: ListedVehicle): HTMLButtonElement {
    const button = document.createElement('button');
    button.type = 'button';
    const swatch = textIn('span', '', 'swatch');
    swatch.style.setProperty('--vehicle', colour);
    button.append(swatch, textIn('span', name, 'name'), textIn('span', kind, 'kind'));
    button.addEventListener('click', () => this.vehicleClicked(id));
    return button;
  }
}

function clearOnTheLeft(map: HTMLElement): number {
  const legend = map.parentElement?.querySelector('.legend');
  if (!legend) return ClearOfTheZoomButtons;
  const { left, width } = map.getBoundingClientRect();
  const besideIt = legend.getBoundingClientRect().right - left + LegendGap;
  const fits = besideIt + PopupWidth + PopupEdges <= width;
  return fits ? Math.max(besideIt, ClearOfTheZoomButtons) : ClearOfTheZoomButtons;
}

function textIn(tag: string, text: string, className = ''): HTMLElement {
  const element = document.createElement(tag);
  element.textContent = text;
  if (className) element.className = className;
  return element;
}

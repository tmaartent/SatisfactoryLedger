import { ApplicationRef, ComponentRef, createComponent, inject } from '@angular/core';
import * as L from 'leaflet';

import { PressedPath, VehiclePathInfo } from './vehicle-path-info';

const PopupWidth = 260;
const PopupEdges = 52;
const PopupHeight = 240;
const LegendGap = 8;
const ClearOfTheZoomButtons = 48;
const ClearOfTheLayerButtons = 112;

export interface PathInThePopup extends PressedPath {
  readonly at: L.LatLng;
}

export class VehiclePathPopup {
  private readonly app = inject(ApplicationRef);
  private popup?: L.Popup;
  private info?: ComponentRef<VehiclePathInfo>;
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
    if (this.info && this.popup?.getLatLng()?.equals(path.at)) {
      show(this.info, path);
      this.popup.update();
      return;
    }
    const info = this.infoOf(path);
    const popup = L.popup({
      className: 'vehicle-path-popup',
      maxWidth: PopupWidth,
      maxHeight: PopupHeight,
      closeOnClick: false,
      autoPanPaddingTopLeft: [clearOnTheLeft(this.map.getContainer()), ClearOfTheLayerButtons],
    })
      .setLatLng(path.at)
      .setContent(info.location.nativeElement)
      .on('remove', () => {
        info.destroy();
        if (this.popup !== popup) return;
        this.popup = undefined;
        this.info = undefined;
        this.closed();
      });
    this.popup = popup;
    this.info = info;
    popup.openOn(this.map);
  }

  private infoOf(path: PathInThePopup): ComponentRef<VehiclePathInfo> {
    const info = createComponent(VehiclePathInfo, { environmentInjector: this.app.injector });
    info.instance.vehiclePressed.subscribe(this.vehicleClicked);
    this.app.attachView(info.hostView);
    show(info, path);
    return info;
  }
}

function show(info: ComponentRef<VehiclePathInfo>, path: PressedPath): void {
  info.setInput('path', path);
  info.changeDetectorRef.detectChanges();
}

function clearOnTheLeft(map: HTMLElement): number {
  const legend = map.parentElement?.querySelector('.legend');
  if (!legend) return ClearOfTheZoomButtons;
  const { left, width } = map.getBoundingClientRect();
  const besideIt = legend.getBoundingClientRect().right - left + LegendGap;
  const fits = besideIt + PopupWidth + PopupEdges <= width;
  return fits ? Math.max(besideIt, ClearOfTheZoomButtons) : ClearOfTheZoomButtons;
}

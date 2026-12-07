import * as L from 'leaflet';

declare module 'leaflet' {
  interface Map {
    _animatingZoom: boolean;
  }
}

export function removeMapWorkingAroundLeafletZoomTimer(map: L.Map): void {
  map._animatingZoom = false;
  map.remove();
}

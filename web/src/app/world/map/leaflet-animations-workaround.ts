import 'leaflet';

declare module 'leaflet' {
  interface Map {
    _animatingZoom: boolean;
    _stop(): this;
  }
}

export interface RemovableLeafletMap {
  _animatingZoom: boolean;
  _panAnim?: { off(): unknown };
  remove(): unknown;
}

export function removeMapWorkingAroundLeafletAnimations(map: RemovableLeafletMap): void {
  map._animatingZoom = false;
  map.remove();
  map._panAnim?.off();
}

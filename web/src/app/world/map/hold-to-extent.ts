import * as L from 'leaflet';

export type MapExtent = [[number, number], [number, number]];

export interface HoldableLeafletMap {
  getSize(): { x: number; y: number };
  getBoundsZoom(bounds: L.LatLngBounds): number;
  getZoom(): number;
  setZoom(zoom: number, options: { animate: boolean }): unknown;
  setMinZoom(zoom: number): unknown;
  panInsideBounds(bounds: L.LatLngBounds, options: { animate: boolean }): unknown;
  setMaxBounds(bounds?: L.LatLngBounds): unknown;
}

export function holdToExtent(
  map: HoldableLeafletMap,
  mapPictureExtent: MapExtent | null,
  leastZoom: number,
): void {
  if (!mapPictureExtent) {
    map.setMaxBounds();
    map.setMinZoom(leastZoom);
    return;
  }
  const size = map.getSize();
  const laidOut = size.x > 0 && size.y > 0;
  if (!laidOut) return;
  const bounds = L.latLngBounds(mapPictureExtent);
  const wholePicture = map.getBoundsZoom(bounds);
  if (map.getZoom() < wholePicture) map.setZoom(wholePicture, { animate: false });
  map.setMinZoom(wholePicture);
  map.panInsideBounds(bounds, { animate: false });
  map.setMaxBounds(bounds);
}

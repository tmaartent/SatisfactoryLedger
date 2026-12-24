import * as L from 'leaflet';

interface HoldableLeafletMap {
  getSize(): { x: number; y: number };
  getBoundsZoom(bounds: L.LatLngBounds): number;
  getZoom(): number;
  setZoom(zoom: number, options: { animate: boolean }): unknown;
  setMinZoom(zoom: number): unknown;
  setMaxBounds(bounds?: L.LatLngBounds): unknown;
}

export function holdToExtent(
  map: HoldableLeafletMap,
  mapPictureExtent: [[number, number], [number, number]] | null,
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
  map.setMaxBounds(bounds);
}

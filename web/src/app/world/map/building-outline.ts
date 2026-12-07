import * as L from 'leaflet';

import { inAnyRing } from './ring-hit';

declare module 'leaflet' {
  interface Polyline {
    _pxBounds?: Bounds;
    _parts: Point[][];
    _containsPoint(point: Point, closed?: boolean): boolean;
  }
}

export class BuildingOutline extends L.Polygon {
  override _containsPoint(point: L.Point): boolean {
    if (!this._pxBounds?.contains(point)) return false;
    return (
      inAnyRing(point, this._parts) || L.Polyline.prototype._containsPoint.call(this, point, true)
    );
  }
}

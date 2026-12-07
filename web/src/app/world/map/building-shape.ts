import * as L from 'leaflet';

import { FootprintDocument } from '../../api/models/footprint-document';
import { Position } from '../../shared/display';
import { BuildingOutline } from './building-outline';
import { footprintShapes, toMapPoint } from './map-model';

export function buildingShape(
  building: { className: string; position: Position; yaw: number },
  footprints: ReadonlyMap<string, FootprintDocument>,
  style: L.PathOptions,
  dot = 4,
): L.Path {
  return footprints.has(building.className)
    ? new BuildingOutline(
        footprintShapes(building, footprints).map((ring) => [ring]),
        { ...style, fillRule: 'nonzero' },
      )
    : L.circleMarker(toMapPoint(building.position), { ...style, radius: dot });
}

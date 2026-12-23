import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { TrackCurvePoint } from '../../api/models/track-curve-point';
import { sampleCurve3d, toScene } from './area-model';
import { curveInCentimetres } from './rails-in-area';

export function curvePoints(
  curve: readonly TrackCurvePoint[],
  middle: { x: number; y: number },
): THREE.Vector3[] {
  return sampleCurve3d(curveInCentimetres(curve)).map(
    (point) => new THREE.Vector3(...toScene(point, middle)),
  );
}

function beside(points: readonly THREE.Vector3[], by: number): THREE.Vector3[] {
  return points.map((point, i) => {
    const along = new THREE.Vector3()
      .subVectors(points[Math.min(i + 1, points.length - 1)], points[Math.max(i - 1, 0)])
      .setY(0)
      .normalize();
    return point.clone().add(new THREE.Vector3(-along.z, 0, along.x).multiplyScalar(by));
  });
}

function stripPositions(
  points: readonly THREE.Vector3[],
  width: number,
  lift: number,
  positions: number[],
): void {
  const [left, right] = [beside(points, width / 2), beside(points, -width / 2)];
  for (let i = 0; i + 1 < points.length; i++)
    for (const corner of [left[i], left[i + 1], right[i], right[i], left[i + 1], right[i + 1]])
      positions.push(corner.x, corner.y + lift, corner.z);
}

function geometryOf(positions: number[]): THREE.BufferGeometry {
  const geometry = new THREE.BufferGeometry();
  geometry.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
  geometry.computeVertexNormals();
  return geometry;
}

export function ribbon(
  points: readonly THREE.Vector3[],
  width: number,
  lift: number,
): THREE.BufferGeometry {
  const positions: number[] = [];
  stripPositions(points, width, lift, positions);
  return geometryOf(positions);
}

const RouteWidth = 1.5;
const RouteLift = 1.2;
const RouteRenderOrder = 11;

export function routeRibbon(
  lines: readonly (readonly THREE.Vector3[])[],
  material: THREE.Material,
): THREE.Mesh {
  const mesh = new THREE.Mesh(
    mergeGeometries(lines.map((points) => ribbon(points, RouteWidth, RouteLift))),
    material,
  );
  mesh.renderOrder = RouteRenderOrder;
  return mesh;
}

export function inLane(
  points: readonly THREE.Vector3[],
  { lane, of }: { lane: number; of: number },
): THREE.Vector3[] {
  return beside(points, (lane - (of - 1) / 2) * RouteWidth);
}

export function dashesAlong(
  points: readonly THREE.Vector3[],
  dash: number,
  gap: number,
): THREE.Vector3[][] {
  const dashes: THREE.Vector3[][] = [];
  let current: THREE.Vector3[] | null = [];
  let left = dash;
  for (let i = 0; i + 1 < points.length; i++) {
    let from = points[i];
    const to = points[i + 1];
    if (current?.length === 0) current.push(from.clone());
    let remaining = from.distanceTo(to);
    while (remaining > left) {
      const at = from.clone().lerp(to, left / remaining);
      if (current) {
        current.push(at);
        dashes.push(current);
        current = null;
        left = gap;
      } else {
        current = [at];
        left = dash;
      }
      remaining -= from.distanceTo(at);
      from = at;
    }
    left -= remaining;
    if (current) current.push(to.clone());
  }
  if (current && current.length > 1) dashes.push(current);
  return dashes;
}

export function dashedRibbon(
  points: readonly THREE.Vector3[],
  width: number,
  lift: number,
  dashes: { dash: number; gap: number },
): THREE.BufferGeometry {
  const positions: number[] = [];
  for (const stretch of dashesAlong(points, dashes.dash, dashes.gap))
    stripPositions(stretch, width, lift, positions);
  return geometryOf(positions);
}

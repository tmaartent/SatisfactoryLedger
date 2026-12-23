import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { ribbon } from './ribbon';

const LitRenderOrder = 10;
const RibbonWidth = 4.5;
const RibbonLift = 0.3;
const RingRadius = 6;
const RingLift = 0.5;

export function litMesh(geometry: THREE.BufferGeometry, material: THREE.Material): THREE.Mesh {
  const mesh = new THREE.Mesh(geometry, material);
  mesh.renderOrder = LitRenderOrder;
  return mesh;
}

export function litRibbon(
  lines: readonly (readonly THREE.Vector3[])[],
  material: THREE.Material,
): THREE.Mesh {
  return litMesh(
    mergeGeometries(lines.map((points) => ribbon(points, RibbonWidth, RibbonLift))),
    material,
  );
}

export function litRing(at: THREE.Vector3, material: THREE.Material): THREE.Mesh {
  const ring = litMesh(
    new THREE.TorusGeometry(RingRadius, 0.4, 8, 32).rotateX(Math.PI / 2),
    material,
  );
  ring.position.copy(at).add(new THREE.Vector3(0, RingLift, 0));
  return ring;
}

import * as THREE from 'three';

const colours = { in: '#4dd0e1', out: '#ffb300' } as const;

const shaft = new THREE.CylinderGeometry(0.22, 0.22, 1.8, 8).translate(0, -0.6, 0);
const head = new THREE.ConeGeometry(0.75, 1.2, 12).translate(0, 0.9, 0);
const materials = {
  in: new THREE.MeshBasicMaterial({ color: colours.in, depthTest: false }),
  out: new THREE.MeshBasicMaterial({ color: colours.out, depthTest: false }),
};
const up = new THREE.Vector3(0, 1, 0);

export interface FlowArrow {
  at: THREE.Vector3;
  along: { x: number; y: number };
  way: 'in' | 'out';
}

export function flowArrow(
  at: THREE.Vector3,
  along: { x: number; y: number },
  way: 'in' | 'out',
): THREE.Group {
  const arrow = new THREE.Group();
  for (const geometry of [shaft, head]) {
    const piece = new THREE.Mesh(geometry, materials[way]);
    piece.renderOrder = 10;
    arrow.add(piece);
  }
  arrow.quaternion.setFromUnitVectors(up, new THREE.Vector3(along.x, 0, along.y).normalize());
  arrow.position.copy(at);
  return arrow;
}

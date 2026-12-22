import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

export function mergedPieces(
  pieces: THREE.BufferGeometry[],
  material: THREE.Material,
  userData: Record<string, unknown>,
): THREE.Mesh {
  const mesh = new THREE.Mesh(mergeGeometries(pieces), material);
  mesh.userData = { ...userData, starts: pieceStarts(pieces.map(trianglesOf)) };
  return mesh;
}

export function mergedPieceHit<T>(
  hit: Pick<THREE.Intersection, 'object' | 'faceIndex'>,
  key: string,
): T | null {
  const pieces: T[] | undefined = hit.object.userData[key];
  return pieces && hit.faceIndex != null
    ? pieces[pieceAt(hit.object.userData['starts'], hit.faceIndex)]
    : null;
}

const trianglesOf = (piece: THREE.BufferGeometry): number =>
  (piece.index ?? piece.getAttribute('position')).count / 3;

function pieceStarts(triangles: readonly number[]): number[] {
  const starts: number[] = [];
  let next = 0;
  for (const count of triangles) {
    starts.push(next);
    next += count;
  }
  return starts;
}

function pieceAt(starts: readonly number[], triangle: number): number {
  let [low, high] = [0, starts.length - 1];
  while (low < high) {
    const middle = Math.ceil((low + high) / 2);
    if (starts[middle] <= triangle) low = middle;
    else high = middle - 1;
  }
  return low;
}

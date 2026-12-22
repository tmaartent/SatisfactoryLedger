import * as THREE from 'three';

import { mergedPieces, mergedPieceHit } from './merged-pieces';

const triangles = (count: number): THREE.BufferGeometry =>
  new THREE.BufferGeometry().setAttribute(
    'position',
    new THREE.Float32BufferAttribute(new Array(count * 9).fill(0), 3),
  );

describe('the pieces of a merged mesh', () => {
  const material = new THREE.MeshBasicMaterial();

  it('give a hit triangle to the piece it lies in', () => {
    const object = mergedPieces([triangles(10), triangles(4), triangles(6)], material, {
      tracks: ['a', 'b', 'c'],
    });

    expect(
      [0, 9, 10, 13, 14, 19].map((faceIndex) => mergedPieceHit({ object, faceIndex }, 'tracks')),
    ).toEqual(['a', 'a', 'b', 'b', 'c', 'c']);
  });

  it('count the triangles of an indexed piece by its index', () => {
    const box = new THREE.BoxGeometry();
    const object = mergedPieces([box, box.clone()], material, { conveyors: ['a', 'b'] });

    expect([11, 12].map((faceIndex) => mergedPieceHit({ object, faceIndex }, 'conveyors'))).toEqual(
      ['a', 'b'],
    );
  });

  it('are none for a mesh that holds no pieces of that kind', () => {
    const object = mergedPieces([triangles(1)], material, { tracks: ['a'] });

    expect(mergedPieceHit({ object, faceIndex: 0 }, 'paths')).toBeNull();
  });
});

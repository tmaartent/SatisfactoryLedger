import * as THREE from 'three';

import { Cuts } from './cuts';

const shaderChunks = {
  vertexShader: '#include <project_vertex>',
  fragmentShader: '#include <clipping_planes_fragment>\n#include <opaque_fragment>',
};

export function rangesDrawnBy(material: THREE.Material): [from: number, to: number][] {
  const uniforms: {
    shownRanges?: { value: THREE.Vector2[] };
    shownRangeCount?: { value: number };
  } = {};
  Reflect.apply(material.onBeforeCompile, material, [{ ...shaderChunks, uniforms }, null]);
  const { shownRanges, shownRangeCount } = uniforms;
  if (!shownRanges || !shownRangeCount) throw new Error('The material is not cut by height');
  return shownRanges.value.slice(0, shownRangeCount.value).map(({ x, y }) => [x, y]);
}

export const twoRanges = [
  { from: 0, to: 200 },
  { from: 500, to: 900 },
];

export const twoRangesInMetres = [
  [0, 2],
  [5, 9],
];

export const oneRange = [{ from: 0, to: 100 }];

export function cutDifferently(cuts: Cuts, which: 'lines' | 'lit'): void {
  if (which === 'lines') cuts.toRanges(twoRanges, oneRange);
  else cuts.toRanges(oneRange, twoRanges);
}

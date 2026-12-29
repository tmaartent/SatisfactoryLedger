import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { layersFromAbove } from '../area/layers-from-above.testing';
import { foundationsInTheScene } from './foundations-in-the-scene';
import { SolidSlab } from './solid-slabs';

const floorAt = (height: number): SolidSlab => ({
  triangles: new Float32Array([-5, height, -5, -5, height, 5, 5, height, -5]),
  edge: new Float32Array([-5, height, -5, -5, height, 5]),
  grid: new Float32Array([-5, height, -5, 5, height, -5]),
});

function shown(...slabs: SolidSlab[]) {
  const held = signal<readonly SolidSlab[]>(slabs);
  const clips = [new THREE.Plane(new THREE.Vector3(0, -1, 0), Infinity)];
  const solidIn = vi.fn(() => held());
  const area = { x0: 0, y0: 0, x1: 1, y1: 1 };
  const { layer } = TestBed.runInInjectionContext(() =>
    foundationsInTheScene({ foundations: { solidIn }, area: () => area, clips }),
  );
  layersFromAbove(layer);
  TestBed.tick();
  const drawn: (THREE.Mesh | THREE.LineSegments)[] = [];
  const collect = () => {
    drawn.length = 0;
    layer.drawing[0].group.traverse((object) => {
      if (object instanceof THREE.Mesh || object instanceof THREE.LineSegments) drawn.push(object);
    });
    return drawn;
  };
  return { held, layer, clips, solidIn, area, drawn: collect };
}

const materialOf = (object: THREE.Mesh | THREE.LineSegments): THREE.Material =>
  [object.material].flat()[0];

describe('The foundations in the 3D view', () => {
  it('are one mesh a slab in one colour, of the area that is shown', () => {
    const { drawn, solidIn, area } = shown(floorAt(0), floorAt(5));

    const meshes = drawn().filter((object) => object instanceof THREE.Mesh);
    expect(meshes).toHaveLength(2);
    expect(new Set(meshes.map(materialOf)).size).toBe(1);
    expect(solidIn).toHaveBeenCalledWith(area);
  });

  it('have an edge, and a grid fainter than it, in few objects however many slabs there are', () => {
    const { drawn } = shown(floorAt(0), floorAt(5), floorAt(9));

    const lines = drawn().filter((object) => object instanceof THREE.LineSegments);
    expect(lines).toHaveLength(2);
    const [edge, grid] = ['edge', 'grid'].map((name) =>
      materialOf(lines.find((line) => line.name === name)!),
    );
    expect(grid.opacity).toBeLessThan(edge.opacity / 2);
  });

  it('are all cut by the height slider and the sides of the area, and then show their inside', () => {
    const { drawn, clips } = shown(floorAt(0));

    const cutsWhenRendered = () =>
      drawn().map((object) => {
        const material = materialOf(object);
        Reflect.apply(object.onBeforeRender, object, [null, null, null, null, material]);
        return material;
      });
    for (const { clippingPlanes } of cutsWhenRendered()) expect(clippingPlanes).toEqual([]);

    clips[0].constant = 3;

    for (const { clippingPlanes, side } of cutsWhenRendered()) {
      expect(clippingPlanes).toEqual(clips);
      expect(side).toBe(THREE.DoubleSide);
    }
  });

  it('block a press and offer nothing to pick or to light', () => {
    const { layer, drawn } = shown(floorAt(0));

    expect(layer.blocks?.()).toEqual(drawn().filter((object) => object instanceof THREE.Mesh));
    expect(layer.pieces).toBeUndefined();
    expect(layer.lit()).toBeNull();
  });

  it('are drawn anew when others arrive, and give back what they held', () => {
    const { held, layer, drawn } = shown(floorAt(0));
    const disposed = vi.fn();
    for (const { geometry } of drawn()) geometry.addEventListener('dispose', disposed);

    held.set([]);
    TestBed.tick();

    expect(drawn()).toEqual([]);
    expect(layer.blocks?.()).toEqual([]);
    expect(disposed).toHaveBeenCalledTimes(3);
  });
});

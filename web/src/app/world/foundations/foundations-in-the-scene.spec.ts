import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { layersFromAbove } from '../area/layers-from-above.testing';
import { foundationsInTheScene } from './foundations-in-the-scene';
import { SolidSlab } from './solid-slabs';

const floorAt = (height: number, slab: number | null = null): SolidSlab => ({
  slab,
  triangles: new Float32Array([-5, height, -5, -5, height, 5, 5, height, -5]),
  edge: new Float32Array([-5, height, -5, -5, height, 5]),
  grid: new Float32Array([-5, height, -5, 5, height, -5]),
});

function shown(...slabs: SolidSlab[]) {
  const held = signal<readonly SolidSlab[]>(slabs);
  const clips = [new THREE.Plane(new THREE.Vector3(0, -1, 0), Infinity)];
  const solidIn = vi.fn(() => held());
  const area = { x0: 0, y0: 0, x1: 1, y1: 1 };
  const colours = signal<ReadonlyMap<number, string>>(new Map());
  const { layer } = TestBed.runInInjectionContext(() =>
    foundationsInTheScene({ foundations: { solidIn }, colours, area: () => area, clips }),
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
  return { held, colours, layer, clips, solidIn, area, drawn: collect };
}

function edgeColours(drawn: readonly (THREE.Mesh | THREE.LineSegments)[]): string[] {
  const colours = drawn.find(({ name }) => name === 'edge')!.geometry.getAttribute('color');
  return Array.from(
    { length: colours.count },
    (_, corner) => `#${new THREE.Color().fromBufferAttribute(colours, corner).getHexString()}`,
  );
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

  it('have the edge of a slab in the colour of its factory, without being drawn anew (BR-W15)', () => {
    const { drawn, colours, solidIn } = shown(floorAt(0, 7), floorAt(5, 3), floorAt(9));
    const [plain] = edgeColours(drawn());
    expect(edgeColours(drawn())).toEqual(Array(6).fill(plain));

    colours.set(new Map([[3, '#ff4081']]));
    TestBed.tick();

    const pink = '#ff4081';
    expect(edgeColours(drawn())).toEqual([plain, plain, pink, pink, plain, plain]);
    expect(solidIn).toHaveBeenCalledOnce();
  });

  it('keep the colours of their edges when the slabs change', () => {
    const { drawn, colours, held } = shown(floorAt(0, 7));
    colours.set(new Map([[3, '#ff4081']]));
    TestBed.tick();

    held.set([floorAt(5, 3)]);
    TestBed.tick();

    expect(edgeColours(drawn())).toEqual(['#ff4081', '#ff4081']);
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

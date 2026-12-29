import { effect, signal } from '@angular/core';
import * as THREE from 'three';

import { Area } from '../area/area-model';
import { LayerDrawing, SceneLayer } from '../area/layers-in-the-scene';
import { emptyGroup } from '../stage/stage';
import { Foundations } from './foundations';
import { SolidSlab } from './solid-slabs';

const Fill = '#aab3bd';
const CutThrough = '#59616a';
const Line = '#1d2329';
const EdgeStrength = 0.9;
const GridStrength = 0.4;

export interface FoundationsView {
  foundations: Pick<Foundations, 'solidIn'>;
  area: () => Area;
  clips: THREE.Plane[];
}

export function foundationsInTheScene({ foundations, area, clips }: FoundationsView): {
  readonly layer: SceneLayer;
} {
  const drawing = new FoundationDrawing(clips);
  effect(() => drawing.place(foundations.solidIn(area())));
  return {
    layer: { drawing: [drawing], blocks: () => drawing.slabs.children, lit: signal(null) },
  };
}

class FoundationDrawing implements LayerDrawing {
  readonly group = Object.assign(new THREE.Group(), { name: 'foundations' });
  readonly slabs = Object.assign(new THREE.Group(), { name: 'slabs' });
  private readonly lines = Object.assign(new THREE.Group(), { name: 'slab-lines' });
  private readonly fill: THREE.MeshLambertMaterial;
  private readonly edge: THREE.LineBasicMaterial;
  private readonly grid: THREE.LineBasicMaterial;

  constructor(private readonly clips: THREE.Plane[]) {
    const behindItsOwnLines = {
      polygonOffset: true,
      polygonOffsetFactor: 1,
      polygonOffsetUnits: 1,
    };
    this.fill = new THREE.MeshLambertMaterial({ color: Fill, ...behindItsOwnLines });
    paintTheInside(this.fill, new THREE.Color(CutThrough));
    const line = (opacity: number) =>
      new THREE.LineBasicMaterial({
        color: Line,
        transparent: true,
        depthWrite: false,
        opacity,
      });
    this.edge = line(EdgeStrength);
    this.grid = line(GridStrength);
    this.group.add(this.slabs, this.lines);
  }

  place(slabs: readonly SolidSlab[]): void {
    this.clear();
    if (slabs.length === 0) return;
    this.slabs.add(
      ...slabs.map(({ triangles }) => {
        const solid = geometryOf([triangles]);
        solid.computeVertexNormals();
        return this.cutWhereAsked(new THREE.Mesh(solid, this.fill));
      }),
    );
    const lines = (name: string, parts: Float32Array[], material: THREE.Material) =>
      this.cutWhereAsked(
        Object.assign(new THREE.LineSegments(geometryOf(parts), material), { name }),
      );
    this.lines.add(
      lines(
        'grid',
        slabs.map((slab) => slab.grid),
        this.grid,
      ),
      lines(
        'edge',
        slabs.map((slab) => slab.edge),
        this.edge,
      ),
    );
  }

  dispose(): void {
    this.clear();
    for (const material of [this.fill, this.edge, this.grid]) material.dispose();
  }

  private cutWhereAsked<T extends THREE.Mesh | THREE.LineSegments>(drawn: T): T {
    drawn.onBeforeRender = (_renderer, _scene, _camera, _geometry, material) => {
      const cuts = this.clips.filter((plane) => plane.constant !== Infinity);
      material.clippingPlanes = cuts;
      material.side = cuts.length > 0 ? THREE.DoubleSide : THREE.FrontSide;
    };
    return drawn;
  }

  private clear(): void {
    emptyGroup(this.slabs);
    emptyGroup(this.lines);
  }
}

function paintTheInside(material: THREE.Material, { r, g, b }: THREE.Color): void {
  const projected = '#include <project_vertex>';
  const inFrontOfTheSlabItRestsOn =
    'if (dot(normalMatrix * objectNormal, mvPosition.xyz) > 0.0) gl_Position.z -= 4e-6 * gl_Position.w;';
  const lit = '#include <opaque_fragment>';
  const inOneColour = `if (!gl_FrontFacing) gl_FragColor.rgb = vec3(${r}, ${g}, ${b});`;
  material.onBeforeCompile = (shader) => {
    shader.vertexShader = shader.vertexShader.replace(
      projected,
      `${projected}\n${inFrontOfTheSlabItRestsOn}`,
    );
    shader.fragmentShader = shader.fragmentShader.replace(lit, `${lit}\n${inOneColour}`);
  };
}

function geometryOf(parts: readonly Float32Array[]): THREE.BufferGeometry {
  const places = new Float32Array(parts.reduce((length, part) => length + part.length, 0));
  let start = 0;
  for (const part of parts) {
    places.set(part, start);
    start += part.length;
  }
  return new THREE.BufferGeometry().setAttribute('position', new THREE.BufferAttribute(places, 3));
}

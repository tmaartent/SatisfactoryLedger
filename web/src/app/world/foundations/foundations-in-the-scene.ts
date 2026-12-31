import { computed, effect, signal } from '@angular/core';
import * as THREE from 'three';

import { Area } from '../area/area-model';
import { LayerDrawing, SceneLayer } from '../area/layers-in-the-scene';
import { Cuts, showWhole } from '../area/cuts';
import { Shown } from '../shown/what-is-shown';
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
  colours: () => ReadonlyMap<number, string>;
  area: () => Area;
  shown: () => Shown;
  cuts: Cuts;
}

export function foundationsInTheScene({
  foundations,
  colours,
  area,
  shown,
  cuts,
}: FoundationsView): {
  readonly layer: SceneLayer;
} {
  const drawing = new FoundationDrawing(cuts);
  const slabs = computed(() => foundations.solidIn(area()));
  effect(() => drawing.place(slabs()));
  effect(() => drawing.colourEdges(slabs(), colours()));
  effect(() => drawing.show(slabs(), shown()));
  return {
    layer: { drawing: [drawing], blocks: () => drawing.shownSlabs(), lit: signal(null) },
  };
}

type Cutting = 'whole' | 'cut';

class FoundationDrawing implements LayerDrawing {
  readonly group = Object.assign(new THREE.Group(), { name: 'foundations' });
  readonly slabs = Object.assign(new THREE.Group(), { name: 'slabs' });
  private readonly lines = Object.assign(new THREE.Group(), { name: 'slab-lines' });
  private edges = geometryOf([]);
  private grids = geometryOf([]);
  private readonly fill: Record<Cutting, THREE.MeshLambertMaterial>;
  private readonly edge: Record<Cutting, THREE.LineBasicMaterial>;
  private readonly grid: Record<Cutting, THREE.LineBasicMaterial>;

  constructor(private readonly cuts: Cuts) {
    const behindItsOwnLines = {
      polygonOffset: true,
      polygonOffsetFactor: 1,
      polygonOffsetUnits: 1,
    };
    const line = { transparent: true, depthWrite: false };
    this.fill = this.wholeAndCut(() => {
      const material = new THREE.MeshLambertMaterial({ color: Fill, ...behindItsOwnLines });
      paintTheInside(material, new THREE.Color(CutThrough));
      return material;
    });
    this.edge = this.wholeAndCut(
      () => new THREE.LineBasicMaterial({ ...line, vertexColors: true, opacity: EdgeStrength }),
    );
    this.grid = this.wholeAndCut(
      () => new THREE.LineBasicMaterial({ ...line, color: Line, opacity: GridStrength }),
    );
    this.group.add(this.slabs, this.lines);
  }

  place(slabs: readonly SolidSlab[]): void {
    this.clear();
    this.edges = geometryOf([]);
    this.grids = geometryOf([]);
    if (slabs.length === 0) return;
    this.slabs.add(
      ...slabs.map(({ triangles }) => {
        const solid = geometryOf([triangles]);
        solid.computeVertexNormals();
        return this.cutWhereAsked(new THREE.Mesh(solid, this.fill.whole));
      }),
    );
    const lines = (
      name: string,
      geometry: THREE.BufferGeometry,
      material: Record<Cutting, THREE.Material>,
    ) =>
      this.cutWhereAsked(
        Object.assign(new THREE.LineSegments(geometry, [material.whole, material.cut]), { name }),
      );
    this.edges = geometryOf(slabs.map((slab) => slab.edge));
    this.grids = geometryOf(slabs.map((slab) => slab.grid));
    this.lines.add(lines('grid', this.grids, this.grid), lines('edge', this.edges, this.edge));
  }

  show(slabs: readonly SolidSlab[], shown: Shown): void {
    const ways = slabs.map((slab) => shown.slab(slab));
    for (const [index, mesh] of this.slabs.children.entries()) {
      const way = ways[index];
      mesh.visible = way !== 'hidden';
      showWhole(mesh, way === 'whole');
      if (mesh instanceof THREE.Mesh && way !== 'hidden') mesh.material = this.fill[way];
    }
    showParts(
      this.edges,
      slabs.map((slab, index) => ({ corners: slab.edge.length / 3, way: ways[index] })),
    );
    showParts(
      this.grids,
      slabs.map((slab, index) => ({ corners: slab.grid.length / 3, way: ways[index] })),
    );
  }

  shownSlabs(): THREE.Object3D[] {
    return this.slabs.children.filter((slab) => slab.visible);
  }

  colourEdges(slabs: readonly SolidSlab[], colours: ReadonlyMap<number, string>): void {
    const ofEachCorner = new Float32Array(this.edges.getAttribute('position').array.length);
    let start = 0;
    for (const { slab, edge } of slabs) {
      const colour = new THREE.Color((slab !== null && colours.get(slab)) || Line);
      for (let corner = 0; corner < edge.length; corner += 3)
        colour.toArray(ofEachCorner, start + corner);
      start += edge.length;
    }
    this.edges.setAttribute('color', new THREE.BufferAttribute(ofEachCorner, 3));
  }

  dispose(): void {
    this.clear();
    for (const { whole, cut } of [this.fill, this.edge, this.grid]) {
      whole.dispose();
      cut.dispose();
    }
  }

  private wholeAndCut<T extends THREE.Material>(make: () => T): Record<Cutting, T> {
    return { whole: make(), cut: this.cuts.lines.applyTo(make()) };
  }

  private cutWhereAsked<T extends THREE.Mesh | THREE.LineSegments>(drawn: T): T {
    drawn.onBeforeRender = (_renderer, _scene, _camera, _geometry, material) => {
      const isCut = [this.fill, this.edge, this.grid].some(({ cut }) => cut === material);
      const cuts = this.cuts.around.filter((plane) => plane.constant !== Infinity);
      material.clippingPlanes = cuts;
      material.side = isCut || cuts.length > 0 ? THREE.DoubleSide : THREE.FrontSide;
    };
    return drawn;
  }

  private clear(): void {
    emptyGroup(this.slabs);
    emptyGroup(this.lines);
  }
}

function showParts(
  lines: THREE.BufferGeometry,
  parts: readonly { corners: number; way: ReturnType<Shown['slab']> }[],
): void {
  lines.clearGroups();
  let start = 0;
  for (const { corners, way } of parts) {
    const materialIndex = way === 'cut' ? 1 : 0;
    const last = lines.groups.at(-1);
    if (way !== 'hidden' && corners > 0) {
      if (last?.materialIndex === materialIndex && last.start + last.count === start)
        last.count += corners;
      else lines.addGroup(start, corners, materialIndex);
    }
    start += corners;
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

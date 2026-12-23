import * as THREE from 'three';

import { disposeGeometry } from '../stage/stage';
import { LayerMaterials } from './layer-materials';
import { LayerDrawing } from './layers-in-the-scene';
import { routeRibbon } from './ribbon';

export interface DrawnRoute {
  readonly of: string;
  readonly colour: string;
  readonly lines: readonly { readonly id: string; readonly points: readonly THREE.Vector3[] }[];
}

export class RouteDrawing implements LayerDrawing {
  readonly group: THREE.Group;
  private readonly materials = new LayerMaterials([]);

  constructor(private readonly name: 'train-route' | 'vehicle-route') {
    this.group = Object.assign(new THREE.Group(), { name });
  }

  place(routes: readonly DrawnRoute[]): void {
    this.clear();
    for (const { of, colour, lines } of routes) {
      if (lines.length === 0) continue;
      const mesh = routeRibbon(
        lines.map(({ points }) => points),
        this.materials.onTopIn(colour),
      );
      const userData = { of, ids: lines.map(({ id }) => id) };
      this.group.add(Object.assign(mesh, { name: this.name, userData }));
    }
  }

  dispose(): void {
    this.clear();
    this.materials.dispose();
  }

  private clear(): void {
    this.group.traverse(disposeGeometry);
    this.group.clear();
  }
}

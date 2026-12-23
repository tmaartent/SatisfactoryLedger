import * as THREE from 'three';

import { UnconnectedToFactoryOpacity } from './area-model';

export class LayerMaterials {
  private readonly shaded = new Map<string, THREE.MeshLambertMaterial>();
  private readonly onTop = new Map<string, THREE.MeshBasicMaterial>();

  constructor(private readonly clips: THREE.Plane[]) {}

  shadedIn(
    colour: string,
    faded: boolean,
    opacity = UnconnectedToFactoryOpacity,
  ): THREE.MeshLambertMaterial {
    return kept(
      this.shaded,
      `${colour}:${faded}:${opacity}`,
      () =>
        new THREE.MeshLambertMaterial({
          color: colour,
          side: THREE.DoubleSide,
          clippingPlanes: this.clips,
          ...(faded && {
            transparent: true,
            opacity,
            depthWrite: false,
          }),
        }),
    );
  }

  onTopIn(colour: string): THREE.MeshBasicMaterial {
    return kept(
      this.onTop,
      colour,
      () =>
        new THREE.MeshBasicMaterial({ color: colour, side: THREE.DoubleSide, depthTest: false }),
    );
  }

  dispose(): void {
    for (const material of [...this.shaded.values(), ...this.onTop.values()]) material.dispose();
  }
}

function kept<T>(materials: Map<string, T>, key: string, made: () => T): T {
  const material = materials.get(key) ?? made();
  materials.set(key, material);
  return material;
}

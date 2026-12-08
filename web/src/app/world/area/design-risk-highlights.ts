import * as THREE from 'three';

import { disposeGeometry } from '../stage/stage';

export interface DesignRiskHighlight {
  colour: string;
  piece: THREE.BufferGeometry | null;
  at: THREE.Vector3;
}

const DrawnLast = 10;

const MarkerAbovePiece = 4;

export class DesignRiskHighlights {
  readonly layer = new THREE.Group();
  private readonly marker = new THREE.SphereGeometry(1.6, 16, 12);
  private readonly materials = new Map<string, THREE.MeshBasicMaterial>();

  show(highlights: DesignRiskHighlight[]): void {
    this.clear();
    for (const { colour, piece, at } of highlights) {
      const material = this.material(colour);
      if (piece) this.layer.add(this.drawnThrough(new THREE.Mesh(piece, material)));
      const marker = this.drawnThrough(new THREE.Mesh(this.marker, material));
      marker.position.copy(at).add(new THREE.Vector3(0, MarkerAbovePiece, 0));
      this.layer.add(marker);
    }
  }

  dispose(): void {
    this.clear();
    this.marker.dispose();
    this.materials.forEach((material) => material.dispose());
  }

  private clear(): void {
    for (const child of this.layer.children)
      if (child instanceof THREE.Mesh && child.geometry !== this.marker) disposeGeometry(child);
    this.layer.clear();
  }

  private drawnThrough(mesh: THREE.Mesh): THREE.Mesh {
    mesh.renderOrder = DrawnLast;
    return mesh;
  }

  private material(colour: string): THREE.MeshBasicMaterial {
    let material = this.materials.get(colour);
    if (!material) {
      material = new THREE.MeshBasicMaterial({
        color: colour,
        side: THREE.DoubleSide,
        depthTest: false,
        depthWrite: false,
      });
      this.materials.set(colour, material);
    }
    return material;
  }
}

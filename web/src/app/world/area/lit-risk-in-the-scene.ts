import { effect, signal } from '@angular/core';
import * as THREE from 'three';

import { TrackCurvePoint } from '../../api/models/track-curve-point';
import { TrackPosition } from '../../api/models/track-position';
import { pickedColour } from '../route-colours';
import { disposeGeometry } from '../stage/stage';
import { Area, inCentimetres, middleOf, toScene } from './area-model';
import { LayerMaterials, notCut } from './layer-materials';
import { LayerDrawing, LitInTheScene, SceneLayer } from './layers-in-the-scene';
import { litRibbon, litRing } from './lit-meshes';
import { curvePoints } from './ribbon';

export interface RiskToLight {
  readonly what: LitInTheScene['what'];
  readonly lines: readonly { readonly id: string; readonly curve: readonly TrackCurvePoint[] }[];
  readonly position: TrackPosition | null;
  readonly pieces?: (materials: LayerMaterials) => readonly THREE.Object3D[];
}

export interface LitRiskView {
  risk: () => RiskToLight | null;
  area: () => Area;
}

export function litRiskInTheScene(view: LitRiskView): Pick<SceneLayer, 'drawing' | 'lit'> {
  const drawing = new LitRiskDrawing();
  const lit = signal<LitInTheScene | null>(null);
  effect(() => lit.set(drawing.light(view.risk(), middleOf(view.area()))));
  return { drawing: [drawing], lit };
}

class LitRiskDrawing implements LayerDrawing {
  readonly group = Object.assign(new THREE.Group(), { name: 'lit-risk' });
  private readonly materials = new LayerMaterials(notCut);

  light(risk: RiskToLight | null, middle: { x: number; y: number }): LitInTheScene | null {
    this.clear();
    if (!risk) return null;
    const { what, lines, position, pieces } = risk;
    const yellow = this.materials.onTopIn(pickedColour);
    if (lines.length > 0) {
      const mesh = litRibbon(
        lines.map(({ curve }) => curvePoints(curve, middle)),
        yellow,
      );
      const userData = { ids: lines.map(({ id }) => id) };
      this.group.add(Object.assign(mesh, { name: 'picked-risk', userData }));
    }
    if (position) {
      const at = new THREE.Vector3(...toScene(inCentimetres(position), middle));
      this.group.add(Object.assign(litRing(at, yellow), { name: 'picked-risk-place' }));
    }
    for (const piece of pieces?.(this.materials) ?? []) this.group.add(piece);
    if (this.group.children.length === 0) return null;
    this.group.updateMatrixWorld(true);
    return {
      what,
      bounds: new THREE.Box3().setFromObject(this.group),
      pointerOver: this.group.children.filter((object) => object instanceof THREE.Mesh),
    };
  }

  dispose(): void {
    this.clear();
    this.materials.dispose();
  }

  private clear(): void {
    this.group.traverse((object) => {
      if (object instanceof THREE.Sprite) {
        object.material.map?.dispose();
        object.material.dispose();
      } else disposeGeometry(object);
    });
    this.group.clear();
  }
}

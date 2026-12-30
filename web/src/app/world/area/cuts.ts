import * as THREE from 'three';

import { HeightRange } from '../shown/what-is-shown';
import { Area, middleOf, toScene } from './area-model';
import { HeightCut } from './height-cut';

export class Cuts {
  readonly around = [
    new THREE.Vector3(1, 0, 0),
    new THREE.Vector3(-1, 0, 0),
    new THREE.Vector3(0, 1, 0),
    new THREE.Vector3(0, -1, 0),
    new THREE.Vector3(0, 0, 1),
    new THREE.Vector3(0, 0, -1),
  ].map((normal) => new THREE.Plane(normal, Infinity));
  readonly lines = new HeightCut(this.around);
  readonly lit = new HeightCut();

  toRanges(drawn: readonly HeightRange[], lit: readonly HeightRange[]): void {
    this.lines.to(drawn);
    this.lit.to(lit);
  }

  toArea(area: Area): void {
    if (area.z0 === undefined || area.z1 === undefined) {
      this.around.forEach((plane) => (plane.constant = Infinity));
      return;
    }
    const middle = middleOf(area);
    const [west, floor, north] = toScene({ x: area.x0, y: area.y0, z: area.z0 }, middle);
    const [east, roof, south] = toScene({ x: area.x1, y: area.y1, z: area.z1 }, middle);
    [-west, east, -floor, roof, -north, south].forEach(
      (constant, i) => (this.around[i].constant = constant),
    );
  }

  keepsVisible({ object, point }: Pick<THREE.Intersection, 'object' | 'point'>): boolean {
    return (
      this.around.every((plane) => plane.distanceToPoint(point) >= 0) &&
      (isWhole(object) || this.lines.keepsVisible(point.y))
    );
  }
}

export function showWhole(object: THREE.Object3D, whole: boolean): void {
  object.userData['whole'] = whole;
}

const isWhole = (object: THREE.Object3D) => object.userData['whole'] === true;

import * as THREE from 'three';

import { HeightRange } from '../shown/what-is-shown';
import { Area, middleOf, toScene } from './area-model';

export class Cuts {
  private readonly drawnRange = betweenTwoHeights();
  readonly around = [
    new THREE.Vector3(1, 0, 0),
    new THREE.Vector3(-1, 0, 0),
    new THREE.Vector3(0, 1, 0),
    new THREE.Vector3(0, -1, 0),
    new THREE.Vector3(0, 0, 1),
    new THREE.Vector3(0, 0, -1),
  ].map((normal) => new THREE.Plane(normal, Infinity));
  readonly lines = [...this.drawnRange, ...this.around];
  readonly lit = betweenTwoHeights();

  toRanges(drawn: readonly HeightRange[], lit: readonly HeightRange[]): void {
    cutBetween(this.drawnRange, drawn);
    cutBetween(this.lit, lit);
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

  leaves({ object, point }: Pick<THREE.Intersection, 'object' | 'point'>): boolean {
    const cutBy = isWhole(object) ? this.around : this.lines;
    return cutBy.every((plane) => plane.distanceToPoint(point) >= 0);
  }
}

export function showWhole(object: THREE.Object3D, whole: boolean): void {
  object.userData['whole'] = whole;
}

const isWhole = (object: THREE.Object3D) => object.userData['whole'] === true;

const betweenTwoHeights = () => [
  new THREE.Plane(new THREE.Vector3(0, -1, 0), Infinity),
  new THREE.Plane(new THREE.Vector3(0, 1, 0), Infinity),
];

function cutBetween([top, bottom]: THREE.Plane[], ranges: readonly HeightRange[]): void {
  top.constant = Math.max(...ranges.map(({ to }) => to)) / 100;
  bottom.constant = -Math.min(...ranges.map(({ from }) => from)) / 100;
}

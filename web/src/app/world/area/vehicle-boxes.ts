import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { VehicleType } from '../../api/models/vehicle-type';
import { pickedColour } from '../route-colours';
import { disposeGeometry } from '../stage/stage';
import { VehicleAtItsSavedPlace } from '../vehicles/vehicle-listing';
import { inCentimetres, toScene } from './area-model';
import { LayerMaterials } from './layer-materials';
import { LayerDrawing } from './layers-in-the-scene';

interface Size {
  long: number;
  wide: number;
  high: number;
}

const SizesInMetres: Record<VehicleType, Size> = {
  truck: { long: 10, wide: 4.5, high: 4.5 },
  fluidTruck: { long: 10, wide: 4.5, high: 4.5 },
  tractor: { long: 6.5, wide: 3.5, high: 3.5 },
  explorer: { long: 5.5, wide: 3.5, high: 2.5 },
  factoryCart: { long: 3, wide: 1.6, high: 1.6 },
};
const CabShareOfLength = 0.3;
const LoadShareOfHeight = 0.65;
const ErrorColour = '#e53935';
const ErrorMarkRadius = 0.8;
const OutlineWidth = 0.3;
const FadedOpacity = 0.4;
const AboveTheRoutes = 12;

export class VehicleBoxes implements LayerDrawing {
  readonly group = Object.assign(new THREE.Group(), { name: 'vehicles' });
  private readonly pieces = new THREE.Group();
  private readonly outlines = new THREE.Group();
  private readonly materials: LayerMaterials;
  private readonly outline: THREE.MeshBasicMaterial;

  constructor(clips: THREE.Plane[]) {
    this.materials = new LayerMaterials(clips);
    this.outline = new THREE.MeshBasicMaterial({
      color: pickedColour,
      side: THREE.BackSide,
      clippingPlanes: clips,
    });
    this.group.add(this.pieces, this.outlines);
  }

  place(
    vehicles: readonly VehicleAtItsSavedPlace[],
    chosen: string | null,
    middle: { x: number; y: number },
  ): void {
    this.empty();
    const oneStandsOut = vehicles.some(({ id }) => id === chosen);
    for (const vehicle of vehicles) {
      const faded = oneStandsOut && vehicle.id !== chosen;
      const size = SizesInMetres[vehicle.type];
      const add = (
        to: THREE.Group,
        name: string,
        geometry: THREE.BufferGeometry,
        material: THREE.Material,
      ) => {
        const mesh = new THREE.Mesh(geometry, material);
        Object.assign(mesh, { name, userData: { vehicle: vehicle.id } });
        mesh.renderOrder = AboveTheRoutes;
        mesh.position.set(...toScene(inCentimetres(vehicle.place), middle));
        mesh.rotation.y = -THREE.MathUtils.degToRad(vehicle.yaw);
        to.add(mesh);
      };
      add(
        this.pieces,
        'vehicle',
        loadAndCab(size, 0),
        this.materials.shadedIn(vehicle.colour, faded, FadedOpacity),
      );
      if (vehicle.error)
        add(
          this.pieces,
          'vehicle-error',
          new THREE.SphereGeometry(ErrorMarkRadius).translate(0, size.high + ErrorMarkRadius, 0),
          this.materials.shadedIn(ErrorColour, faded, FadedOpacity),
        );
      if (vehicle.id === chosen)
        add(this.outlines, 'chosen-vehicle', loadAndCab(size, OutlineWidth), this.outline);
    }
  }

  pressable(): THREE.Object3D[] {
    return this.pieces.children;
  }

  dispose(): void {
    this.empty();
    this.materials.dispose();
    this.outline.dispose();
  }

  private empty(): void {
    for (const group of [this.pieces, this.outlines]) {
      group.traverse(disposeGeometry);
      group.clear();
    }
  }
}

function loadAndCab({ long, wide, high }: Size, around: number): THREE.BufferGeometry {
  const cab = long * CabShareOfLength;
  const box = (length: number, height: number, ahead: number) =>
    new THREE.BoxGeometry(length + 2 * around, height + 2 * around, wide + 2 * around).translate(
      ahead,
      height / 2,
      0,
    );
  return mergeGeometries([
    box(long - cab, high * LoadShareOfHeight, -cab / 2),
    box(cab, high, (long - cab) / 2),
  ]);
}

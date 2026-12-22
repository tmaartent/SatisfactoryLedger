import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { Area } from './area-model';
import { vehiclesInTheScene } from './vehicles-in-the-scene';

const path = (
  id: string,
  from: number,
  to: number,
  marks: Partial<MapVehiclePath> = {},
): MapVehiclePath => ({
  id,
  type: 'universal',
  vehiclePathNetwork: 0,
  unused: false,
  legacy: false,
  intersection: false,
  verdicts: [{ vehicle: 'truck', verdict: 'Valid', virtualLengthMetres: Math.abs(to - from) }],
  curve: [from, to].map((x) => ({
    location: { x, y: 0, z: 10 },
    arriveTangent: { x: to - from, y: 0, z: 0 },
    leaveTangent: { x: to - from, y: 0, z: 0 },
  })),
  ...marks,
});

const aRoad = [
  path('here', 0, 50),
  path('over the edge', 150, 400),
  path('far away', 5000, 5100, { vehiclePathNetwork: 1 }),
];

const anArea: Area = { x0: -1000, y0: -1000, x1: 20000, y1: 1000 };

function inScene(
  options: { paths?: MapVehiclePath[]; factoryView?: boolean; defining?: boolean } = {},
) {
  const clips = [new THREE.Plane(new THREE.Vector3(0, -1, 0), Infinity)];
  const defining = signal(options.defining ?? false);
  const vehicles = TestBed.runInInjectionContext(() =>
    vehiclesInTheScene({
      shapes: signal({ vehiclePaths: options.paths ?? aRoad, truckStations: [] }),
      area: signal(anArea),
      factoryView: signal(options.factoryView ?? false),
      defining,
      clips,
    }),
  );
  const scene = new THREE.Scene();
  vehicles.attach({ scene });
  TestBed.tick();
  return { vehicles, scene, clips, defining };
}

const meshes = (scene: THREE.Object3D, name: string): THREE.Mesh[] => {
  const found: THREE.Mesh[] = [];
  scene.traverse((object) => {
    if (object.name === name && object instanceof THREE.Mesh) found.push(object);
  });
  return found;
};

const colourOf = (mesh: THREE.Mesh): string =>
  `#${(mesh.material instanceof THREE.MeshLambertMaterial ? mesh.material.color : new THREE.Color()).getHexString()}`;

const pathsBy = (scene: THREE.Object3D) =>
  Object.fromEntries(
    meshes(scene, 'vehicle-paths').map((mesh) => [colourOf(mesh), mesh.userData['paths']]),
  );

describe('the vehicle paths in an area', () => {
  it('draws each path with any point in the area whole, in the neutral path colour', () => {
    const { scene } = inScene();
    expect(pathsBy(scene)).toEqual({ '#d7ccc8': ['here', 'over the edge'] });
    const [mesh] = meshes(scene, 'vehicle-paths');
    const box = new THREE.Box3().setFromObject(mesh);
    expect(box.max.x).toBeCloseTo(400 - 95);
    expect(box.min.y).toBeCloseTo(10, 0);
  });
});

const pressFromAbove = (x: number, z = 0) => ({
  hits: (among: readonly THREE.Object3D[]) =>
    new THREE.Raycaster(new THREE.Vector3(x, 100, z), new THREE.Vector3(0, -1, 0)).intersectObjects(
      [...among],
      false,
    ),
});

const marked = [
  path('plain', 0, 50),
  path('crossing', 50, 60, { intersection: true }),
  path('legacy', 60, 100, { legacy: true }),
  path('half built', 100, 140, { unused: true, vehiclePathNetwork: 1 }),
];

const sceneX = (metres: number) => metres - 95;

describe('the marks on the vehicle paths in an area', () => {
  it('draws a legacy path in purple and a path on an unused network muted, as on the map', () => {
    const { scene } = inScene({ paths: marked });
    expect(pathsBy(scene)).toEqual({
      '#d7ccc8': ['plain', 'crossing'],
      '#9575cd': ['legacy'],
      '#6d6560': ['half built'],
    });
  });

  it('draws a legacy path and an unused one dashed, leaving gaps a press goes through', () => {
    const { vehicles } = inScene({ paths: marked });
    expect(vehicles.hitBy(pressFromAbove(sceneX(62)))).not.toBeNull();
    expect(vehicles.hitBy(pressFromAbove(sceneX(65)))).toBeNull();
    expect(vehicles.hitBy(pressFromAbove(sceneX(102)))).not.toBeNull();
    expect(vehicles.hitBy(pressFromAbove(sceneX(105)))).toBeNull();
    expect(vehicles.hitBy(pressFromAbove(sceneX(25)))).not.toBeNull();
  });

  it('hatches the paths of an intersection over their own colour', () => {
    const { scene } = inScene({ paths: marked });
    expect(meshes(scene, 'intersections').map((mesh) => mesh.userData['paths'])).toEqual([
      ['crossing'],
    ]);
  });

  it('keeps every path of one look in one mesh, so a large world stays a few meshes', () => {
    const many = Array.from({ length: 2000 }, (_, i) =>
      path(`p${i}`, i % 190, (i % 190) + 10, {
        legacy: i % 7 === 0,
        intersection: i % 11 === 0,
      }),
    );
    const { scene } = inScene({ paths: many });
    expect(scene.getObjectByName('vehicle-paths')!.children).toHaveLength(3);
  });
});

describe("the vehicle paths in a factory's 3D view", () => {
  const materialsIn = (scene: THREE.Object3D) =>
    meshes(scene, 'vehicle-paths')
      .concat(meshes(scene, 'intersections'))
      .flatMap((mesh) => (mesh.material instanceof THREE.Material ? [mesh.material] : []));

  it('are faded as not connected and clipped at the box', () => {
    const { scene, clips } = inScene({ paths: marked, factoryView: true });
    const materials = materialsIn(scene);
    expect(materials).toHaveLength(4);
    for (const material of materials) {
      expect(material.opacity).toBeCloseTo(0.18);
      expect(material.clippingPlanes).toBe(clips);
    }
  });

  it("aren't faded in an area's view", () => {
    const { scene } = inScene({ paths: marked });
    for (const material of materialsIn(scene)) expect(material.opacity).toBe(1);
  });
});

describe('pressing a vehicle path', () => {
  it('shows the path in the Info panel, as on the map', () => {
    const { vehicles } = inScene({ paths: marked });
    vehicles.hitBy(pressFromAbove(sceneX(70)))!.pick();
    expect(vehicles.picked()).toEqual({
      id: 'legacy',
      type: 'Universal vehicle path',
      network: 'Vehicle path network 1 of 2',
      legacy: true,
      verdicts: [{ vehicle: 'Truck', verdict: 'can drive it', virtualLength: '40.00 m' }],
    });
    vehicles.letGo();
    expect(vehicles.picked()).toBeNull();
  });

  it('says how far the path lies, so the page can tell it from a building in front', () => {
    const { vehicles } = inScene();
    expect(vehicles.hitBy(pressFromAbove(sceneX(25)))!.metresFromCamera).toBeCloseTo(
      100 - 10 - 0.08,
    );
  });

  it('hits nothing beside the paths, or where the clip planes cut them away', () => {
    const { vehicles, clips } = inScene();
    expect(vehicles.hitBy(pressFromAbove(sceneX(25), 30))).toBeNull();
    clips[0].constant = 5;
    expect(vehicles.hitBy(pressFromAbove(sceneX(25)))).toBeNull();
  });

  it('lets a press through to the machines while a factory is being defined', () => {
    const { vehicles, defining } = inScene({ defining: true });
    expect(vehicles.hitBy(pressFromAbove(sceneX(25)))).toBeNull();
    defining.set(false);
    expect(vehicles.hitBy(pressFromAbove(sceneX(25)))).not.toBeNull();
  });
});

describe('the vehicle path key of the legend', () => {
  it('explains the marks of the paths lying in the area', () => {
    const { vehicles } = inScene({
      paths: [...marked, path('far', 5000, 5100, { unused: true })],
    });
    expect(vehicles.key().map((key) => key.key)).toEqual([
      'path',
      'intersection',
      'legacy',
      'unused',
    ]);
  });

  it("names a plain path without the way it runs, which the 3D view doesn't draw", () => {
    const { vehicles } = inScene({ paths: marked });
    expect(vehicles.key().map((key) => key.text)).toEqual([
      'Vehicle path',
      'Intersection (hatched)',
      'Legacy path (made from a route recorded before 1.2)',
      'Path on an unused vehicle path network (no vehicle stops on it)',
    ]);
  });

  it('leaves out the marks of paths outside the area', () => {
    const { vehicles } = inScene({
      paths: [path('plain', 0, 50), path('far', 5000, 5100, { legacy: true })],
    });
    expect(vehicles.key().map((key) => key.key)).toEqual(['path']);
  });

  it('is empty where no path lies in the area', () => {
    const { vehicles } = inScene({ paths: [path('far', 5000, 5100)] });
    expect(vehicles.key()).toEqual([]);
  });
});

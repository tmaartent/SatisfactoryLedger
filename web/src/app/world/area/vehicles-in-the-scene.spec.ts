import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { Api } from '../../api/api';
import { getVehiclePathDesignRisks } from '../../api/fn/world/get-vehicle-path-design-risks';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { MapVehicle } from '../../api/models/map-vehicle';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { MapTruckStation } from '../../api/models/map-truck-station';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehiclePathDesignRisksResponse } from '../../api/models/vehicle-path-design-risks-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { Fleet, Vehicle } from '../vehicles/fleet';
import { answered } from '../vehicles/fleet.testing';
import { Area } from './area-model';
import { everything } from '../shown/what-is-shown';
import { Cuts } from './cuts';
import { cutDifferently, rangesDrawnBy, twoRangesInMetres } from './height-cut.testing';
import { layersFromAbove } from './layers-from-above.testing';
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
  condition: 'connected',
  verdicts: [
    {
      vehicle: 'truck',
      vehicleTypeName: 'Truck',
      verdict: 'Valid',
      virtualLengthMetres: Math.abs(to - from),
    },
  ],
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

const noVehicles: Fleet = {
  holdsVehiclePaths: true,
  vehicleRiskKinds: [],
  vehicleRisksNotCheckedBecause: null,
  flowAnalysisPending: false,
  vehicles: [],
};
const noDesignRisks: VehiclePathDesignRisksResponse = {
  risks: [],
  kinds: [],
  notCheckedBecause: null,
};

function inScene(
  options: {
    paths?: MapVehiclePath[];
    factoryView?: boolean;
    fleet?: Fleet;
    stations?: MapTruckStation[];
    designRisks?: VehiclePathDesignRisksResponse;
    openTab?: string;
    stood?: MapVehicle[];
    holdsSavedPlaces?: boolean;
  } = {},
) {
  const answers = new Map<unknown, unknown>([
    [getVehicles, answered(options.fleet ?? noVehicles)],
    [getVehiclePathDesignRisks, options.designRisks ?? noDesignRisks],
  ]);
  const api = {
    invoke$Response: vi.fn(async (fn: unknown) => ({
      status: 200,
      body: answers.get(fn),
    })),
  };
  const openTab = signal(options.openTab);
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const cuts = new Cuts();
  const shown = signal(everything);
  const pressed = vi.fn();
  const vehicles = TestBed.runInInjectionContext(() =>
    vehiclesInTheScene({
      snapshot: () => ({ id: 'a snapshot' }),
      shapes: signal({
        vehiclePaths: options.paths ?? aRoad,
        truckStations: options.stations ?? [],
        vehicles: options.stood ?? [],
        holdsSavedPlaces: options.holdsSavedPlaces ?? true,
      }),
      area: signal(anArea),
      factoryView: signal(options.factoryView ?? false),
      openTab,
      cuts,
      shown,
      itemName: (item) => `name of ${item}`,
      vehiclePressed: pressed,
    }),
  );
  const { scene, press, hover, framed, card, text } = layersFromAbove(
    vehicles.layer,
    vehicles.riskLayer,
  );
  TestBed.tick();
  const settled = async () => {
    await TestBed.inject(ApplicationRef).whenStable();
    TestBed.tick();
  };
  const pressedPath = () => vehicles.layer.pieces.pressed()?.path ?? null;
  return {
    vehicles,
    scene,
    cuts,
    shown,
    press,
    pressed,
    pressedPath,
    hover,
    framed,
    card,
    text,
    openTab,
    settled,
  };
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
  it('draws each path with any point in the area whole, in the colour of its condition', () => {
    const { scene } = inScene();
    expect(pathsBy(scene)).toEqual({ '#2f9bff': ['here', 'over the edge'] });
    const [mesh] = meshes(scene, 'vehicle-paths');
    const box = new THREE.Box3().setFromObject(mesh);
    expect(box.max.x).toBeCloseTo(400 - 95);
    expect(box.min.y).toBeCloseTo(10, 0);
  });

  it('says how far the drawn paths reach, so an area with nothing else can be framed', () => {
    const { vehicles } = inScene();
    expect(vehicles.bounds().min.x).toBeCloseTo(0 - 95);
    expect(vehicles.bounds().max.x).toBeCloseTo(400 - 95);
  });
});

const marked = [
  path('plain', 0, 50),
  path('crossing', 50, 60, { condition: 'intersecting' }),
  path('legacy', 60, 100, { legacy: true }),
  path('half built', 100, 140, { unused: true, vehiclePathNetwork: 1 }),
];

const sceneX = (metres: number) => metres - 95;

describe('the marks on the vehicle paths in an area', () => {
  it('draws a legacy path in purple and a path on an unused network faded, as on the map', () => {
    const { scene } = inScene({ paths: marked });
    expect(pathsBy(scene)).toEqual({
      '#2f9bff': ['plain'],
      '#4cd964': ['crossing'],
      '#9575cd': ['legacy'],
      '#2b5a85': ['half built'],
    });
  });

  it('draws a legacy path and an unused one dashed, leaving gaps a press goes through', () => {
    const { pressedPath, press } = inScene({ paths: marked });
    const pickedAt = (metres: number) => {
      press(sceneX(metres));
      return pressedPath()?.facts.id;
    };
    expect(pickedAt(62)).toBe('legacy');
    expect(pickedAt(65)).toBeUndefined();
    expect(pickedAt(102)).toBe('half built');
    expect(pickedAt(105)).toBeUndefined();
    expect(pickedAt(25)).toBe('plain');
  });

  it('keeps every path of one look in one mesh, so a large world stays a few meshes', () => {
    const many = Array.from({ length: 2000 }, (_, i) =>
      path(`p${i}`, i % 190, (i % 190) + 10, {
        legacy: i % 7 === 0,
        condition: i % 11 === 0 ? 'intersecting' : 'connected',
      }),
    );
    const { scene } = inScene({ paths: many });
    expect(meshes(scene, 'vehicle-paths')).toHaveLength(3);
  });
});

describe("the vehicle paths in a factory's 3D view", () => {
  const materialsIn = (scene: THREE.Object3D) =>
    meshes(scene, 'vehicle-paths').flatMap((mesh) =>
      mesh.material instanceof THREE.Material ? [mesh.material] : [],
    );

  it('are faded as not connected and clipped at the box', () => {
    const { scene, cuts } = inScene({ paths: marked, factoryView: true });
    const materials = materialsIn(scene);
    expect(materials).toHaveLength(4);
    for (const material of materials) {
      expect(material.opacity).toBeCloseTo(0.18);
      expect(material.clippingPlanes).toBe(cuts.around);
      cutDifferently(cuts, 'lines');
      expect(rangesDrawnBy(material)).toEqual(twoRangesInMetres);
    }
  });

  it("aren't faded in an area's view", () => {
    const { scene } = inScene({ paths: marked });
    for (const material of materialsIn(scene)) expect(material.opacity).toBe(1);
  });
});

describe('pressing a vehicle path', () => {
  it('lights it up only on the floors shown', () => {
    const { scene, cuts, press } = inScene({ paths: marked, factoryView: true });
    press(sceneX(70));
    TestBed.tick();

    const [picked] = meshes(scene, 'picked-vehicle-path');
    cutDifferently(cuts, 'lit');
    expect(rangesDrawnBy([picked.material].flat()[0])).toEqual(twoRangesInMetres);
  });

  it('lets it go once no part of it is on a floor shown', () => {
    const { pressedPath, press, shown } = inScene({ paths: marked, factoryView: true });
    press(sceneX(70));
    expect(pressedPath()).not.toBeNull();

    shown.set({ ...everything, line: () => false });
    TestBed.tick();

    expect(pressedPath()).toBeNull();
  });

  it('names a vehicle path to see what it is, and a vehicle to see its route', () => {
    const { vehicles } = inScene();
    expect(vehicles.layer.pieces.names()).toEqual([
      { inTheHint: ['vehicle path'], inTheInfo: 'a vehicle path', toSee: 'what it is' },
      { inTheHint: ['vehicle'], inTheInfo: 'a vehicle', toSee: 'its route' },
    ]);
  });

  it("names no vehicle in a factory's view, where none is drawn", () => {
    const { vehicles } = inScene({ factoryView: true });
    expect(vehicles.layer.pieces.names()).toEqual([
      { inTheHint: ['vehicle path'], inTheInfo: 'a vehicle path', toSee: 'what it is' },
    ]);
  });

  it('says it is a vehicle path, for the Info tab to lay it out as one', () => {
    const { vehicles, press } = inScene({ paths: marked });
    press(sceneX(70));
    expect(vehicles.layer.pieces.pressed()?.kind).toBe('vehicle path');
  });

  it('shows the path in the Info panel, as on the map', () => {
    const { pressedPath, press } = inScene({ paths: marked });
    press(sceneX(70));
    expect(pressedPath()?.facts).toEqual({
      id: 'legacy',
      type: 'Universal vehicle path',
      lines: [
        "Legacy path: made from a route recorded before 1.2, so it can't be edited",
        'Vehicles that can drive it: Truck',
        'Average length: 40.0 m',
      ],
    });
    press(sceneX(70), 30);
    expect(pressedPath()).toBeNull();
  });

  it('lights the pressed path in yellow on top of the others, as on the map, until let go', () => {
    const { press, scene } = inScene();
    press(sceneX(25));
    TestBed.tick();

    const [lit] = meshes(scene, 'picked-vehicle-path');
    expect(lit.userData['path']).toBe('here');
    expect(lit.renderOrder).toBeGreaterThan(0);
    expect(lit.material).toBeInstanceOf(THREE.MeshBasicMaterial);
    expect(
      lit.material instanceof THREE.MeshBasicMaterial && lit.material.color.getHexString(),
    ).toBe('ffffff');

    press(sceneX(25), 30);
    TestBed.tick();
    expect(meshes(scene, 'picked-vehicle-path')).toHaveLength(0);
  });
});

describe('the vehicle path key of the legend', () => {
  it('explains the marks of the paths lying in the area', () => {
    const { vehicles } = inScene({
      paths: [...marked, path('far', 5000, 5100, { unused: true })],
    });
    expect(vehicles.key().map((key) => key.key)).toEqual([
      'connected',
      'intersecting',
      'legacy',
      'unused',
    ]);
  });

  it('leaves out the marks of paths outside the area', () => {
    const { vehicles } = inScene({
      paths: [path('plain', 0, 50), path('far', 5000, 5100, { legacy: true })],
    });
    expect(vehicles.key().map((key) => key.key)).toEqual(['connected']);
  });

  it('is empty where no path lies in the area', () => {
    const { vehicles } = inScene({ paths: [path('far', 5000, 5100)] });
    expect(vehicles.key()).toEqual([]);
  });
});

const nodeStop = (index: number) => ({
  node: `node ${index}`,
  station: null,
  name: null,
  fluid: null,
});

const vehicle = (name: string, legs: string[][], marks: Partial<Vehicle> = {}) =>
  ({
    id: `id of ${name}`,
    type: 'truck',
    typeName: 'Truck',
    name,
    error: null,
    fuel: 'Desc_Coal_C',
    stops: legs.map((_, index) => nodeStop(index)),
    legs: legs.map((paths, index) => ({
      from: nodeStop(index),
      to: nodeStop((index + 1) % legs.length),
      paths,
      lengthMetres: paths.length > 0 ? 1 : null,
      problem: paths.length > 0 ? null : 'noWay',
      problemText: paths.length > 0 ? null : 'no path',
    })),
    routeLengthMetres: null,
    roundTripSeconds: null,
    refuelsAt: [],
    risks: [],
    ...marks,
  }) satisfies Vehicle;

const aFleet: Fleet = {
  holdsVehiclePaths: true,
  vehicleRiskKinds: [],
  vehicleRisksNotCheckedBecause: null,
  flowAnalysisPending: false,
  vehicles: [
    vehicle('drives here', [['here'], ['far away']]),
    vehicle('drives past the edge', [['far away'], ['over the edge']]),
    vehicle('drives elsewhere', [['far away'], []]),
  ],
};

describe("an area's Vehicles tab", () => {
  it('lists only the vehicles whose route takes a path drawn in the area, in their colours on the map', async () => {
    const { vehicles, settled } = inScene({ fleet: aFleet });
    await settled();
    expect(vehicles.choice.listing()).toEqual({
      state: 'ready',
      riskKinds: [],
      vehicles: [
        {
          id: 'id of drives here',
          colour: '#26c6da',
          kind: 'Truck',
          name: 'drives here',
          error: null,
          riskCount: 0,
        },
        {
          id: 'id of drives past the edge',
          colour: '#ffca28',
          kind: 'Truck',
          name: 'drives past the edge',
          error: null,
          riskCount: 0,
        },
      ],
    });
  });
});

describe("choosing a vehicle in an area's 3D view", () => {
  it('draws its route in its colour, only along the paths drawn in the area', async () => {
    const { vehicles, scene, settled } = inScene({ fleet: aFleet });
    await settled();

    vehicles.choice.chosen.set('id of drives past the edge');
    TestBed.tick();

    const [route] = meshes(scene, 'vehicle-route');
    expect(route.userData['ids']).toEqual(['over the edge']);
    expect(
      route.material instanceof THREE.MeshBasicMaterial && route.material.color.getHexString(),
    ).toBe('ffca28');
    const box = new THREE.Box3().setFromObject(route);
    expect(box.min.x).toBeCloseTo(sceneX(150), 0);
    expect(box.max.x).toBeCloseTo(sceneX(400), 0);
  });

  it('frames the route along the paths drawn in the area', async () => {
    const { vehicles, framed, settled } = inScene({ fleet: aFleet });
    await settled();

    vehicles.choice.chosen.set('id of drives past the edge');
    TestBed.tick();

    expect(framed).toHaveLength(1);
    expect(framed[0].min.x).toBeCloseTo(sceneX(150), 0);
    expect(framed[0].max.x).toBeCloseTo(sceneX(400), 0);
  });

  it('shows the chosen vehicles details, as on the map', async () => {
    const { vehicles, settled } = inScene({ fleet: aFleet });
    await settled();

    vehicles.choice.chosen.set('id of drives here');
    TestBed.tick();

    expect(vehicles.choice.details()).toEqual(
      expect.objectContaining({ name: 'drives here', kind: 'Truck', fuel: 'name of Desc_Coal_C' }),
    );
  });

  it('lets go when cleared: no route is drawn and no details shown', async () => {
    const { vehicles, scene, settled } = inScene({ fleet: aFleet });
    await settled();
    vehicles.choice.chosen.set('id of drives here');
    TestBed.tick();

    vehicles.choice.chosen.set(null);
    TestBed.tick();

    expect(meshes(scene, 'vehicle-route')).toEqual([]);
    expect(vehicles.choice.details()).toBeNull();
  });

  it("can't choose a vehicle whose route doesn't pass through the area", async () => {
    const { vehicles, scene, settled } = inScene({ fleet: aFleet });
    await settled();

    vehicles.choice.chosen.set('id of drives elsewhere');
    TestBed.tick();

    expect(meshes(scene, 'vehicle-route')).toEqual([]);
    expect(vehicles.choice.details()).toBeNull();
  });

  it('leaves the route out of what a press hits, so a press still picks the path under it', async () => {
    const { pressedPath, vehicles, press, settled } = inScene({ fleet: aFleet });
    await settled();
    vehicles.choice.chosen.set('id of drives here');
    TestBed.tick();

    press(sceneX(25));

    expect(pressedPath()?.facts.id).toBe('here');
  });
});

const stood = (name: string, x: number, marks: Partial<MapVehicle> = {}): MapVehicle => ({
  id: `id of ${name}`,
  type: 'truck',
  place: { x, y: 0, z: 10 },
  yaw: 0,
  ...marks,
});

const whereTheFleetStood = [
  stood('drives here', 5000),
  stood('drives past the edge', 100),
  stood('drives elsewhere', 60),
];

const vehiclesDrawn = (scene: THREE.Object3D) =>
  meshes(scene, 'vehicle').map((mesh) => mesh.userData['vehicle']);

const sizeOf = (mesh: THREE.Mesh) =>
  new THREE.Box3().setFromObject(mesh).getSize(new THREE.Vector3());

const isFaded = (mesh: THREE.Mesh) =>
  mesh.material instanceof THREE.MeshLambertMaterial && mesh.material.transparent;

describe('the vehicles of a pressed path in 3D', () => {
  it('are those whose route drives over it, as in the popup of the map', async () => {
    const { pressedPath, press, settled } = inScene({ fleet: aFleet });
    await settled();

    press(sceneX(25));

    expect(pressedPath()?.vehicles).toMatchObject([
      { id: 'id of drives here', name: 'drives here', kind: 'Truck', colour: '#26c6da' },
    ]);
  });

  it("aren't known while their answer is pending, and are listed once it is there", async () => {
    const { pressedPath, press, settled } = inScene({ fleet: aFleet });

    press(sceneX(25));
    expect(pressedPath()?.vehicles).toBeNull();

    await settled();
    expect(pressedPath()?.vehicles).toHaveLength(1);
  });

  it('are none on a path no route drives', async () => {
    const { pressedPath, press, settled } = inScene({ fleet: aFleet, paths: marked });
    await settled();

    press(sceneX(70));

    expect(pressedPath()?.vehicles).toEqual([]);
  });

  it("are left out in a factory's view, which has no list to select them in", async () => {
    const { pressedPath, press, settled } = inScene({ fleet: aFleet, factoryView: true });
    await settled();

    press(sceneX(25));

    expect(pressedPath()?.facts.id).toBe('here');
    expect(pressedPath()?.vehicles).toBeUndefined();
  });

  it('are selected by their name as by pressing them, and the path stays pressed', async () => {
    const { pressedPath, vehicles, press, pressed, settled } = inScene({ fleet: aFleet });
    await settled();
    press(sceneX(25));

    vehicles.select('id of drives here');

    expect(vehicles.choice.details()?.name).toBe('drives here');
    expect(vehicles.choice.asksToShowTheRow()).toBe(true);
    expect(pressed).toHaveBeenCalledOnce();
    expect(pressedPath()?.facts.id).toBe('here');
  });
});

describe("the vehicles in an area's 3D view", () => {
  it('are those that stood in the area, each where it stood and in its colour in the list', async () => {
    const { scene, settled } = inScene({ fleet: aFleet, stood: whereTheFleetStood });
    await settled();

    expect(vehiclesDrawn(scene)).toEqual(['id of drives past the edge', 'id of drives elsewhere']);
    const [vehicle] = meshes(scene, 'vehicle');
    expect(colourOf(vehicle)).toBe('#ffca28');
    const box = new THREE.Box3().setFromObject(vehicle);
    expect((box.min.x + box.max.x) / 2).toBeCloseTo(sceneX(100));
    expect((box.min.z + box.max.z) / 2).toBeCloseTo(0);
    expect(box.min.y).toBeCloseTo(10);
  });

  it('are about the size of their type', async () => {
    const { scene, settled } = inScene({
      fleet: { ...aFleet, vehicles: ['truck', 'cart'].map((name) => vehicle(name, [['here']])) },
      stood: [stood('truck', 50), stood('cart', 100, { type: 'factoryCart' })],
    });
    await settled();

    const [truck, cart] = meshes(scene, 'vehicle').map(sizeOf);
    expect(truck.x).toBeGreaterThan(2 * cart.x);
    expect(truck.y).toBeGreaterThan(cart.y);
  });

  it('face the way they faced, with the cab in front', async () => {
    const { scene, settled } = inScene({
      fleet: { ...aFleet, vehicles: [vehicle('southward', [['here']])] },
      stood: [stood('southward', 100, { yaw: 90 })],
    });
    await settled();

    const [mesh] = meshes(scene, 'vehicle');
    const size = sizeOf(mesh);
    expect(size.z).toBeGreaterThan(size.x);
    const heightAt = (z: number) =>
      new THREE.Raycaster(
        new THREE.Vector3(sceneX(100), 100, z),
        new THREE.Vector3(0, -1, 0),
      ).intersectObject(mesh)[0].point.y;
    expect(heightAt(size.z / 2 - 0.5)).toBeGreaterThan(heightAt(0.5 - size.z / 2));
  });

  it('have a red mark when the save holds an error of theirs', async () => {
    const { scene, settled } = inScene({
      fleet: {
        ...aFleet,
        vehicles: [vehicle('stuck', [['here']], { error: 'Stuck' }), vehicle('fine', [['here']])],
      },
      stood: [stood('stuck', 50), stood('fine', 100)],
    });
    await settled();

    const marks = meshes(scene, 'vehicle-error');
    expect(marks.map((mark) => mark.userData['vehicle'])).toEqual(['id of stuck']);
    expect(colourOf(marks[0])).toBe('#e53935');
  });

  it("aren't drawn in the view of a factory", async () => {
    const { scene, settled } = inScene({
      fleet: aFleet,
      stood: whereTheFleetStood,
      factoryView: true,
    });
    await settled();
    expect(vehiclesDrawn(scene)).toEqual([]);
  });

  it("aren't drawn while their answer is pending", () => {
    const { scene } = inScene({ fleet: aFleet, stood: whereTheFleetStood });
    expect(vehiclesDrawn(scene)).toEqual([]);
  });

  it('are listed when they stood in the area, also without a route there, and can be framed', async () => {
    const { vehicles, settled } = inScene({
      fleet: aFleet,
      stood: whereTheFleetStood,
      paths: [path('far away', 5000, 5100)],
    });
    await settled();

    const listing = vehicles.choice.listing();
    expect(listing.state === 'ready' && listing.vehicles.map(({ name }) => name)).toEqual([
      'drives elsewhere',
      'drives past the edge',
    ]);
    expect(vehicles.offersTab()).toBe(true);
    expect(vehicles.bounds().min.x).toBeCloseTo(sceneX(60));
    expect(vehicles.bounds().max.x).toBeCloseTo(sceneX(100));
  });

  it('show the text of the map under the pointer: name, type, error and that they stood there at the save', async () => {
    const { text, hover, settled } = inScene({
      fleet: { ...aFleet, vehicles: [vehicle('stuck', [['here']], { error: 'Stuck' })] },
      stood: [stood('stuck', 50)],
    });
    await settled();

    hover(sceneX(50));
    expect(text()?.details).toEqual({
      title: 'stuck',
      status: null,
      lines: ['Truck', 'Stuck', 'Stood here when the game was saved'],
    });

    hover(sceneX(20));
    expect(text()).toBeNull();
  });
});

describe('pressing a vehicle in 3D', () => {
  it('selects it, tells the page and the list, and lets go of a pressed path', async () => {
    const { pressedPath, vehicles, press, pressed, settled } = inScene({
      fleet: aFleet,
      stood: whereTheFleetStood,
    });
    await settled();
    press(sceneX(25));
    expect(pressedPath()?.facts.id).toBe('here');
    expect(pressed).not.toHaveBeenCalled();

    press(sceneX(100));

    expect(vehicles.choice.details()?.name).toBe('drives past the edge');
    expect(vehicles.choice.asksToShowTheRow()).toBe(true);
    expect(pressed).toHaveBeenCalledOnce();
    expect(pressedPath()).toBeNull();
  });

  it('keeps it selected when it is pressed again', async () => {
    const { vehicles, press, settled } = inScene({ fleet: aFleet, stood: whereTheFleetStood });
    await settled();
    press(sceneX(100));
    press(sceneX(100));
    expect(vehicles.choice.chosen()).toBe('id of drives past the edge');
  });

  it('fades every vehicle drawn when the chosen one stood outside the area', async () => {
    const { vehicles, scene, settled } = inScene({ fleet: aFleet, stood: whereTheFleetStood });
    await settled();

    vehicles.choice.chosen.set('id of drives here');
    TestBed.tick();

    expect(meshes(scene, 'vehicle').map(isFaded)).toEqual([true, true]);
    expect(meshes(scene, 'chosen-vehicle')).toEqual([]);
  });

  it('outlines it and fades the others, which can still be pressed', async () => {
    const { vehicles, scene, press, settled } = inScene({
      fleet: aFleet,
      stood: whereTheFleetStood,
    });
    await settled();
    expect(meshes(scene, 'vehicle').map(isFaded)).toEqual([false, false]);

    press(sceneX(100));
    TestBed.tick();
    expect(meshes(scene, 'vehicle').map(isFaded)).toEqual([false, true]);
    const outlined = () =>
      meshes(scene, 'chosen-vehicle').map((outline) => outline.userData['vehicle']);
    expect(outlined()).toEqual(['id of drives past the edge']);

    press(sceneX(60));
    TestBed.tick();
    expect(vehicles.choice.chosen()).toBe('id of drives elsewhere');
    expect(meshes(scene, 'vehicle').map(isFaded)).toEqual([true, false]);
    expect(outlined()).toEqual(['id of drives elsewhere']);
  });
});

describe("where a vehicle stood, in its details in an area's list", () => {
  const savedPlaceOf = async (name: string, options: Parameters<typeof inScene>[0] = {}) => {
    const { vehicles, settled } = inScene({ fleet: aFleet, stood: whereTheFleetStood, ...options });
    await settled();
    vehicles.choice.chosen.set(`id of ${name}`);
    return vehicles.choice.details()!.savedPlace;
  };

  it('is said to be outside the area, or in it', async () => {
    expect(await savedPlaceOf('drives here')).toBe(
      'Stood outside this area when the game was saved',
    );
    TestBed.resetTestingModule();
    expect(await savedPlaceOf('drives past the edge')).toBe(
      'Stood in this area when the game was saved',
    );
  });

  it("isn't mentioned in a snapshot without saved places", async () => {
    expect(await savedPlaceOf('drives here', { stood: [], holdsSavedPlaces: false })).toBeNull();
  });
});

describe("the Vehicles tab of a factory's 3D view", () => {
  it('is not offered, and draws no route', async () => {
    const { vehicles, scene, settled } = inScene({ fleet: aFleet, factoryView: true });
    await settled();

    vehicles.choice.chosen.set('id of drives here');
    TestBed.tick();

    expect(vehicles.offersTab()).toBe(false);
    expect(meshes(scene, 'vehicle-route')).toEqual([]);
  });

  it("is offered in an area's view with a path, and not in one without", () => {
    expect(inScene().vehicles.offersTab()).toBe(true);
    TestBed.resetTestingModule();
    expect(inScene({ paths: [path('far', 5000, 5100)] }).vehicles.offersTab()).toBe(false);
  });
});

const designRisk = (
  marks: Partial<VehiclePathDesignRiskResponse>,
): VehiclePathDesignRiskResponse => ({
  kind: 'deadEnd',
  sitsAt: 'a node',
  paths: [],
  position: null,
  numbers: [],
  unused: false,
  station: null,
  way: null,
  nearestStation: null,
  ...marks,
});

const roadEnd = designRisk({
  sitsAt: 'the end',
  paths: ['here'],
  position: { x: 50, y: 0, z: 10 },
  way: 'onlyArrive',
});
const loneStation = designRisk({
  kind: 'stationOffThePaths',
  sitsAt: 'lone',
  position: { x: 100, y: 5, z: 10 },
  station: 'Lone',
});
const abandonedEnd = designRisk({
  sitsAt: 'half-built end',
  paths: ['half built'],
  position: { x: 140, y: 0, z: 10 },
  unused: true,
});
const elsewhere = designRisk({ sitsAt: 'elsewhere', position: { x: 5000, y: 0, z: 10 } });
const nowhere = designRisk({ sitsAt: 'nowhere' });

const kindRow = {
  source: 'Truck Test World',
  sourceUrl: 'https://example.test',
  order: 'stopsVehicles',
  count: 1,
  notCheckedBecause: null,
} as const;
const aReport: VehiclePathDesignRisksResponse = {
  risks: [roadEnd, loneStation, abandonedEnd, elsewhere, nowhere],
  kinds: [
    {
      ...kindRow,
      kind: 'stationOffThePaths',
      title: 'Station off the paths',
      summary: 'No path passes here.',
    },
    { ...kindRow, kind: 'deadEnd', title: 'Dead end', summary: 'Paths end here.' },
  ],
  notCheckedBecause: null,
};

const aStation: MapTruckStation = {
  id: 'lone',
  name: 'Lone',
  place: { x: 100, y: 5, z: 10 },
  cargo: [],
  fluid: false,
  fuel: null,
  fuelInSlot: null,
  fuelPerMinute: null,
  holds: null,
  refuelling: 'known',
  unloads: false,
  unused: false,
  vehiclePathNetwork: 0,
  vehicles: [],
};

describe("the Path design tab of an area's 3D view", () => {
  const withRisks = async (options: Parameters<typeof inScene>[0] = {}) => {
    const shown = inScene({ designRisks: aReport, openTab: 'path-design', ...options });
    await shown.settled();
    return shown;
  };

  it('lists the risks whose place lies in the area', async () => {
    const { vehicles } = await withRisks();
    expect(vehicles.design.report()?.risks).toEqual([roadEnd, loneStation, abandonedEnd]);
  });

  it('is offered where a path or a truck station lies in the area', () => {
    const offered = (paths: MapVehiclePath[], stations: MapTruckStation[]) => {
      TestBed.resetTestingModule();
      return inScene({ paths, stations }).vehicles.offersDesignTab();
    };
    const farPath = path('far', 5000, 5100);
    expect(offered([path('here', 0, 50)], [])).toBe(true);
    expect(offered([farPath], [aStation])).toBe(true);
    expect(offered([farPath], [{ ...aStation, place: { x: 5000, y: 0, z: 0 } }])).toBe(false);
  });

  it("isn't offered in a factory's view, and lights nothing there", async () => {
    const { vehicles, scene } = await withRisks({ factoryView: true });
    vehicles.design.picked.set(roadEnd);
    TestBed.tick();

    expect(vehicles.offersDesignTab()).toBe(false);
    expect(meshes(scene, 'picked-risk-place')).toEqual([]);
  });

  it('lights the chosen risk in yellow, its paths and a ring at its place, while the tab is open', async () => {
    const { vehicles, scene, openTab } = await withRisks();
    vehicles.design.picked.set(roadEnd);
    TestBed.tick();

    const [lit] = meshes(scene, 'picked-risk');
    const [ring] = meshes(scene, 'picked-risk-place');
    expect(lit.userData['ids']).toEqual(['here']);
    expect(ring.position.x).toBeCloseTo(sceneX(50));
    for (const mesh of [lit, ring])
      expect(
        mesh.material instanceof THREE.MeshBasicMaterial && mesh.material.color.getHexString(),
      ).toBe('ffeb3b');

    openTab.set('info');
    TestBed.tick();
    expect(meshes(scene, 'picked-risk')).toEqual([]);
    expect(meshes(scene, 'picked-risk-place')).toEqual([]);
  });

  it('rings a station off the paths, with no path to light', async () => {
    const { vehicles, scene } = await withRisks();
    vehicles.design.picked.set(loneStation);
    TestBed.tick();

    expect(meshes(scene, 'picked-risk')).toEqual([]);
    expect(meshes(scene, 'picked-risk-place')).toHaveLength(1);
  });

  it('chooses and frames the risk a See in 3D link names, also on an unused network', async () => {
    const { vehicles, framed, settled } = inScene({
      designRisks: aReport,
      openTab: 'path-design',
      paths: marked,
    });
    vehicles.choose({ tab: 'path-design', kind: 'deadEnd', sitsAt: 'half-built end' });
    await settled();
    TestBed.tick();

    expect(vehicles.design.picked()).toEqual(abandonedEnd);
    expect(vehicles.design.showUnused()).toBe(true);
    expect(framed).toHaveLength(1);
    expect(framed[0].containsPoint(new THREE.Vector3(sceneX(140), 10.5, 0))).toBe(true);
  });

  const aDeadEnd = {
    order: 'Stops vehicles',
    title: 'Dead end',
    summary: 'Paths end here.',
    place: 'Path node at 50, 0: paths only arrive',
  };

  it('gives the card of the lit risk where the pointer is over it', async () => {
    const { vehicles, hover, card } = await withRisks();
    vehicles.design.picked.set(roadEnd);
    TestBed.tick();

    hover(sceneX(25));
    expect(card()?.details).toEqual(aDeadEnd);

    hover(sceneX(25), 30);
    expect(card()).toBeNull();
  });

  it('gives the card of the lit risk when it is tapped', async () => {
    const { pressedPath, vehicles, press, card } = await withRisks();
    vehicles.design.picked.set(roadEnd);
    TestBed.tick();

    press(sceneX(25), 0, 'touch');
    expect(card()?.details).toEqual(aDeadEnd);
    expect(pressedPath()).toBeNull();
  });

  it("doesn't frame a chosen vehicle's route again when the risk is let go of", async () => {
    const { vehicles, framed } = await withRisks({ fleet: aFleet });
    vehicles.choice.chosen.set('id of drives here');
    TestBed.tick();
    vehicles.design.picked.set(roadEnd);
    TestBed.tick();
    expect(framed).toHaveLength(2);

    vehicles.design.picked.set(null);
    TestBed.tick();
    expect(framed).toHaveLength(2);
  });
});

const vehicleRisk = (marks: Partial<VehicleRiskResponse>): VehicleRiskResponse => ({
  kind: 'waitCycleAtIntersections',
  vehicles: [],
  sitsAt: 'a crossing',
  from: null,
  stop: { node: 'crossing', station: null, name: null, fluid: null },
  routeStops: [],
  position: { x: 25, y: 0, z: 10 },
  numbers: [],
  fluidStation: null,
  waits: [],
  docking: [],
  heldUp: [],
  fuelStop: null,
  ...marks,
});

const theyWait = vehicleRisk({ vehicles: ['id of first', 'id of second'] });
const farRisk = vehicleRisk({
  vehicles: ['id of first', 'id of second'],
  sitsAt: 'far crossing',
  position: { x: 5050, y: 0, z: 10 },
});
const itStands = vehicleRisk({
  kind: 'incompatibleStation',
  vehicles: ['id of without a way'],
  sitsAt: 'lone',
  position: { x: 100, y: 5, z: 10 },
});

const vehicleKind = {
  source: 'Truck Test World',
  sourceUrl: 'https://example.test',
  order: 'stopsLaterOrCanLock',
  count: 1,
  notCheckedBecause: null,
} as const;
const fleetAtRisk: Fleet = {
  holdsVehiclePaths: true,
  vehicleRisksNotCheckedBecause: null,
  flowAnalysisPending: false,
  vehicleRiskKinds: [
    {
      ...vehicleKind,
      kind: 'waitCycleAtIntersections',
      title: 'Wait cycle at intersections',
      summary: 'They wait for each other.',
    },
  ],
  vehicles: [
    vehicle('first', [['here', 'far away']], { risks: [theyWait, farRisk] }),
    vehicle('second', [['here'], ['over the edge']], { risks: [theyWait] }),
    vehicle('without a way', [], { risks: [itStands] }),
    vehicle('at risk elsewhere', [['far away']], { risks: [farRisk] }),
  ],
};

describe("the vehicle risks in an area's 3D view", () => {
  const withRisks = async (options: Parameters<typeof inScene>[0] = {}) => {
    const shown = inScene({ fleet: fleetAtRisk, openTab: 'vehicles', ...options });
    await shown.settled();
    const choose = (name: string, risk: VehicleRiskResponse | null) => {
      shown.vehicles.choice.chosen.set(`id of ${name}`);
      shown.vehicles.choice.pickedRisk.set(risk);
      TestBed.tick();
    };
    const routes = () =>
      Object.fromEntries(
        meshes(shown.scene, 'vehicle-route').map((mesh) => [
          mesh.userData['of'],
          mesh.userData['ids'],
        ]),
      );
    return { ...shown, choose, routes };
  };

  it('lists a vehicle with a risk in the area, also when its route takes no path there', async () => {
    const { vehicles } = await withRisks();
    const listing = vehicles.choice.listing();
    expect(listing.state === 'ready' && listing.vehicles.map(({ name }) => name)).toEqual([
      'first',
      'second',
      'without a way',
    ]);
  });

  it('offers the tab where only such a risk lies in the area', async () => {
    const { vehicles } = await withRisks({ paths: [path('far away', 5000, 5100)] });
    expect(vehicles.offersTab()).toBe(true);
  });

  it('rings the place of the chosen risk in yellow and frames it, while the tab is open', async () => {
    const { scene, framed, choose, openTab } = await withRisks();
    choose('without a way', itStands);

    const [ring] = meshes(scene, 'picked-risk-place');
    expect(ring.position.x).toBeCloseTo(sceneX(100));
    expect(framed).toHaveLength(1);
    expect(framed[0].containsPoint(new THREE.Vector3(sceneX(100), 10.5, 5))).toBe(true);

    openTab.set('path-design');
    TestBed.tick();
    expect(meshes(scene, 'picked-risk-place')).toEqual([]);
  });

  it('draws the route of each vehicle the chosen risk concerns, cut at the area', async () => {
    const { choose, routes } = await withRisks();
    choose('first', null);
    expect(routes()).toEqual({ first: ['here'] });

    choose('first', theyWait);
    expect(routes()).toEqual({ first: ['here'], second: ['here', 'over the edge'] });

    choose('first', null);
    expect(routes()).toEqual({ first: ['here'] });
  });

  it('draws the routes in their own colours, side by side where they share a path', async () => {
    const { scene, choose } = await withRisks({ paths: [path('here', 0, 50)] });
    choose('first', theyWait);

    const drawn = meshes(scene, 'vehicle-route');
    const colours = drawn.map(
      (mesh) =>
        mesh.material instanceof THREE.MeshBasicMaterial && mesh.material.color.getHexString(),
    );
    expect(new Set(colours).size).toBe(2);
    const [first, second] = drawn.map((mesh) => new THREE.Box3().setFromObject(mesh));
    const [left, right] = first.min.z < second.min.z ? [first, second] : [second, first];
    expect(left.max.z).toBeLessThanOrEqual(right.min.z + 0.01);
  });

  it('draws the routes for a risk outside the area, and rings and frames nothing for it', async () => {
    const { scene, framed, choose, routes } = await withRisks();
    choose('first', null);
    choose('first', farRisk);

    expect(Object.keys(routes())).toEqual(['first', 'second']);
    expect(meshes(scene, 'picked-risk-place')).toEqual([]);
    expect(framed).toHaveLength(1);
  });

  it("doesn't frame the vehicle's route again when its risk is let go of", async () => {
    const { framed, choose } = await withRisks();
    choose('first', null);
    choose('first', theyWait);
    expect(framed).toHaveLength(2);

    choose('first', null);
    expect(framed).toHaveLength(2);
  });

  it('chooses the vehicle and the risk a See in 3D link names, and frames the risk', async () => {
    const { vehicles, framed, settled } = inScene({ fleet: fleetAtRisk, openTab: 'vehicles' });
    vehicles.choose({ ...theyWait, tab: 'vehicles', chosen: 'id of second' });
    await settled();
    TestBed.tick();

    expect(vehicles.choice.chosen()).toBe('id of second');
    expect(vehicles.choice.pickedRisk()).toEqual(theyWait);
    const around = framed.at(-1)!;
    expect(around.containsPoint(new THREE.Vector3(sceneX(25), 10.5, 0))).toBe(true);
    expect(around.max.x).toBeLessThan(sceneX(50));
  });

  it("rings a fuel stop that can't keep up and draws the routes of the vehicles that refuel there", async () => {
    const tooLittle = vehicleRisk({
      kind: 'fuelStopCantKeepUp',
      vehicles: ['id of first', 'id of second'],
      sitsAt: 'Ore in',
      fuelStop: { fuel: 'Coal', shares: [] },
    });
    const refuelling = { risks: [tooLittle] };
    const fleet = {
      ...fleetAtRisk,
      vehicles: [
        vehicle('first', [['here']], refuelling),
        vehicle('second', [['over the edge']], refuelling),
      ],
    };
    const { scene, choose, routes } = await withRisks({ fleet });
    choose('first', tooLittle);

    expect(meshes(scene, 'picked-risk-place')).toHaveLength(1);
    expect(routes()).toEqual({ first: ['here'], second: ['over the edge'] });
  });

  const pointers = [
    ['the pointer is over it', 'mouse'],
    ['it is tapped', 'touch'],
  ] as const;
  it.each(pointers)('gives the card of the lit risk where %s', async (_, pointer) => {
    const { scene, choose, hover, press, card } = await withRisks();
    choose('first', theyWait);
    const ring = new THREE.Box3().setFromObject(meshes(scene, 'picked-risk-place')[0]);
    const onTheRing = ring.max.x - 0.2;

    if (pointer === 'mouse') hover(onTheRing);
    else press(onTheRing, 0, 'touch');

    expect(card()?.details).toMatchObject({
      title: 'Wait cycle at intersections',
      summary: 'They wait for each other.',
      place: 'Path node at 25, 0',
      vehicles: [{ name: 'first' }, { name: 'second' }],
    });
  });

  it("lights nothing in a factory's view", async () => {
    const { vehicles, scene, choose, routes } = await withRisks({ factoryView: true });
    choose('first', theyWait);

    expect(vehicles.offersTab()).toBe(false);
    expect(routes()).toEqual({});
    expect(meshes(scene, 'picked-risk-place')).toEqual([]);
  });
});

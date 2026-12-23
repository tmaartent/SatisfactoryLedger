import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { Api } from '../../api/api';
import { getVehiclePathDesignRisks } from '../../api/fn/world/get-vehicle-path-design-risks';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { MapTruckStation } from '../../api/models/map-truck-station';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehiclePathDesignRisksResponse } from '../../api/models/vehicle-path-design-risks-response';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { Area } from './area-model';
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

const noVehicles: VehiclesResponse = {
  holdsVehiclePaths: true,
  vehicleRiskKinds: [],
  vehicleRisksNotCheckedBecause: null,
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
    fleet?: VehiclesResponse;
    stations?: MapTruckStation[];
    designRisks?: VehiclePathDesignRisksResponse;
    openTab?: string;
  } = {},
) {
  const answers = new Map<unknown, unknown>([
    [getVehicles, options.fleet ?? noVehicles],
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
  const clips = [new THREE.Plane(new THREE.Vector3(0, -1, 0), Infinity)];
  const vehicles = TestBed.runInInjectionContext(() =>
    vehiclesInTheScene({
      snapshot: () => ({ id: 'a snapshot' }),
      shapes: signal({
        vehiclePaths: options.paths ?? aRoad,
        truckStations: options.stations ?? [],
      }),
      area: signal(anArea),
      factoryView: signal(options.factoryView ?? false),
      openTab,
      clips,
      itemName: (item) => `name of ${item}`,
    }),
  );
  const { scene, press, hover, framed, card } = layersFromAbove(vehicles.layer, vehicles.riskLayer);
  TestBed.tick();
  const settled = async () => {
    await TestBed.inject(ApplicationRef).whenStable();
    TestBed.tick();
  };
  return { vehicles, scene, clips, press, hover, framed, card, openTab, settled };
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
    const { vehicles, press } = inScene({ paths: marked });
    const pickedAt = (metres: number) => {
      press(sceneX(metres));
      return vehicles.picked()?.id;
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
    const { vehicles, press } = inScene({ paths: marked });
    press(sceneX(70));
    expect(vehicles.picked()).toEqual({
      id: 'legacy',
      type: 'Universal vehicle path',
      lines: [
        "Legacy path: made from a route recorded before 1.2, so it can't be edited",
        'Vehicles that can drive it: Truck',
        'Average length: 40.0 m',
      ],
    });
    press(sceneX(70), 30);
    expect(vehicles.picked()).toBeNull();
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

const vehicle = (name: string, legs: string[][], marks: Partial<VehicleResponse> = {}) =>
  ({
    id: `id of ${name}`,
    type: 'truck',
    name,
    error: null,
    fuel: 'Desc_Coal_C',
    stops: legs.map((_, index) => ({ node: `node ${index}`, station: null })),
    legs: legs.map((paths) => ({
      paths,
      lengthMetres: paths.length > 0 ? 1 : null,
      problem: paths.length > 0 ? null : 'noWay',
    })),
    routeLengthMetres: null,
    roundTripSeconds: null,
    refuelsAt: [],
    risks: [],
    riskCount: 0,
    ...marks,
  }) satisfies VehicleResponse;

const aFleet: VehiclesResponse = {
  holdsVehiclePaths: true,
  vehicleRiskKinds: [],
  vehicleRisksNotCheckedBecause: null,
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
    expect(vehicles.listing()).toEqual({
      state: 'ready',
      kindsNotChecked: [],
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

    vehicles.chosen.set('id of drives past the edge');
    TestBed.tick();

    const [route] = meshes(scene, 'vehicle-route');
    expect(route.userData['paths']).toEqual(['over the edge']);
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

    vehicles.chosen.set('id of drives past the edge');
    TestBed.tick();

    expect(framed).toHaveLength(1);
    expect(framed[0].min.x).toBeCloseTo(sceneX(150), 0);
    expect(framed[0].max.x).toBeCloseTo(sceneX(400), 0);
  });

  it('shows the chosen vehicles details, as on the map', async () => {
    const { vehicles, settled } = inScene({ fleet: aFleet });
    await settled();

    vehicles.chosen.set('id of drives here');
    TestBed.tick();

    expect(vehicles.details()).toEqual(
      expect.objectContaining({ name: 'drives here', kind: 'Truck', fuel: 'name of Desc_Coal_C' }),
    );
  });

  it('lets go when cleared: no route is drawn and no details shown', async () => {
    const { vehicles, scene, settled } = inScene({ fleet: aFleet });
    await settled();
    vehicles.chosen.set('id of drives here');
    TestBed.tick();

    vehicles.chosen.set(null);
    TestBed.tick();

    expect(meshes(scene, 'vehicle-route')).toEqual([]);
    expect(vehicles.details()).toBeNull();
  });

  it("can't choose a vehicle whose route doesn't pass through the area", async () => {
    const { vehicles, scene, settled } = inScene({ fleet: aFleet });
    await settled();

    vehicles.chosen.set('id of drives elsewhere');
    TestBed.tick();

    expect(meshes(scene, 'vehicle-route')).toEqual([]);
    expect(vehicles.details()).toBeNull();
  });

  it('leaves the route out of what a press hits, so a press still picks the path under it', async () => {
    const { vehicles, press, settled } = inScene({ fleet: aFleet });
    await settled();
    vehicles.chosen.set('id of drives here');
    TestBed.tick();

    press(sceneX(25));

    expect(vehicles.picked()?.id).toBe('here');
  });
});

describe("the Vehicles tab of a factory's 3D view", () => {
  it('is not offered, and draws no route', async () => {
    const { vehicles, scene, settled } = inScene({ fleet: aFleet, factoryView: true });
    await settled();

    vehicles.chosen.set('id of drives here');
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
    expect(lit.userData['paths']).toEqual(['here']);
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
    vehicles.design.choose({ kind: 'deadEnd', sitsAt: 'half-built end' });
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
    const { vehicles, press, card } = await withRisks();
    vehicles.design.picked.set(roadEnd);
    TestBed.tick();

    press(sceneX(25), 0, 'touch');
    expect(card()?.details).toEqual(aDeadEnd);
    expect(vehicles.picked()).toBeNull();
  });

  it("doesn't frame a chosen vehicle's route again when the risk is let go of", async () => {
    const { vehicles, framed } = await withRisks({ fleet: aFleet });
    vehicles.chosen.set('id of drives here');
    TestBed.tick();
    vehicles.design.picked.set(roadEnd);
    TestBed.tick();
    expect(framed).toHaveLength(2);

    vehicles.design.picked.set(null);
    TestBed.tick();
    expect(framed).toHaveLength(2);
  });
});

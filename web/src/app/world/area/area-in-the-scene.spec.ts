import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { FactoryPreview } from '../../api/models/factory-preview';
import { MapConveyor } from '../../api/models/map-conveyor';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { everything, Shown } from '../shown/what-is-shown';
import { conveyorColours, statusColours } from '../piece-colour';
import { AnalysisOfTheArea, AreaBuilding, areaInTheScene } from './area-in-the-scene';
import { Area, UnconnectedToFactoryOpacity } from './area-model';
import { oneRange, rangesDrawnBy, twoRanges, twoRangesInMetres } from './height-cut.testing';
import { outlineColours, TracedFactory } from './factory-outlines';

const smelter: AreaBuilding = {
  id: 'smelter',
  className: 'Build_SmelterMk1_C',
  kind: 'machine',
  position: { x: 0, y: 0, z: 0 },
  yaw: 0,
};
const constructor: AreaBuilding = {
  id: 'constructor',
  className: 'Build_ConstructorMk1_C',
  kind: 'machine',
  position: { x: 1000, y: 0, z: 0 },
  yaw: 0,
};
const container: AreaBuilding = {
  id: 'container',
  className: 'Build_StorageContainerMk1_C',
  kind: 'logistics',
  position: { x: -1000, y: 0, z: 2000 },
  yaw: 0,
};

const belt: MapConveyor = {
  id: 'belt',
  className: 'Build_ConveyorBeltMk1_C',
  kind: 'belt',
  contents: null,
  looseEnds: 0,
  curve: [0, 1000].map((x) => ({
    location: { x, y: 500, z: 100 },
    arriveTangent: { x: 1000, y: 0, z: 0 },
    leaveTangent: { x: 1000, y: 0, z: 0 },
  })),
};

const world: WorldMapResponse = {
  machines: [],
  providers: [],
  consumers: [],
  logistics: [],
  footprints: [],
  rails: { tracks: [], signals: [], stations: [], bufferStops: [] },
  vehiclePaths: [],
  truckStations: [],
  vehicles: [],
  holdsSavedPlaces: true,
  conveyors: [belt],
};

const upToTwoMetres: Shown = {
  ...everything,
  ranges: [{ from: -Infinity, to: 200 }],
  building: ({ position }) => position.z <= 0,
  line: ({ lowest }) => lowest <= 0,
};

const anArea: Area = { x0: -5000, y0: -5000, x1: 5000, y1: 5000 };

function inTheScene(buildings = [smelter, constructor, container]) {
  const loadedWorld = signal<WorldMapResponse | undefined>(undefined);
  const analysis = signal<AnalysisOfTheArea | undefined>({
    machines: [{ id: 'smelter', limit: 'starved' }],
    generators: [],
    bottlenecks: [],
  });
  const factories = signal<readonly TracedFactory[] | undefined>(undefined);
  const connected = signal<ReadonlySet<string> | null>(null);
  const defining = signal(false);
  const shown = signal(everything);
  const lit = signal(everything);
  const besideBuildingsAndBelts = vi.fn<() => THREE.Box3[]>(() => []);
  const chosen = signal<ReadonlySet<string>>(new Set());
  const preview = signal<FactoryPreview | undefined>(undefined);
  const frame = vi.fn<(box: THREE.Box3, minimumAcross: number) => void>();
  const area = TestBed.runInInjectionContext(() =>
    areaInTheScene({
      world: loadedWorld,
      area: () => anArea,
      buildings: () => buildings,
      shown,
      lit,
      analysis,
      factories,
      connected,
      defining,
      chosen,
      preview,
      frame,
      besideBuildingsAndBelts,
    }),
  );
  const press = (x: number, z: number) => area.hitBy(pressFromAbove(x, z))?.pick();
  const scene = new THREE.Scene();
  area.attach({
    scene,
    onScreen: (point) => ({ x: Math.round(point.x), y: Math.round(point.z) }),
  });
  const settled = () => TestBed.tick();
  const drawn = (name: string) => {
    const found = scene
      .getObjectByName('area')!
      .children.find((object) => object.userData['building']?.id === name);
    if (!(found instanceof THREE.Mesh) || !(found.material instanceof THREE.MeshLambertMaterial))
      throw new Error(`${name} is not drawn`);
    return { visible: found.visible, material: found.material };
  };
  const tubes = () =>
    scene.getObjectByName('area')!.children.filter((object) => object.userData['conveyors']);
  return {
    area,
    scene,
    loadedWorld,
    analysis,
    factories,
    connected,
    defining,
    shown,
    lit,
    press,
    besideBuildingsAndBelts,
    chosen,
    preview,
    frame,
    settled,
    drawn,
    tubes,
  };
}

const pressFromAbove = (x: number, z: number) => ({
  hits: (among: readonly THREE.Object3D[]) =>
    new THREE.Raycaster(new THREE.Vector3(x, 100, z), new THREE.Vector3(0, -1, 0)).intersectObjects(
      [...among],
      false,
    ),
});

function previewOwning(logistics: string[]): FactoryPreview {
  return {
    arriving: [],
    leaving: [],
    connected: [],
    inputs: [],
    outputs: [],
    supplies: [],
    logistics,
  };
}

function shapesIn(scene: THREE.Scene, layer: string) {
  const shapes: THREE.BufferGeometry[] = [];
  scene.getObjectByName(layer)!.traverse((object) => {
    if (object instanceof THREE.Mesh || object instanceof THREE.LineSegments)
      shapes.push(object.geometry);
  });
  const letGo = new Set<THREE.BufferGeometry>();
  for (const shape of shapes) shape.addEventListener('dispose', () => letGo.add(shape));
  return { shapes, kept: () => shapes.filter((shape) => !letGo.has(shape)) };
}

function drawnInTheScene() {
  const placed = inTheScene();
  placed.loadedWorld.set(world);
  placed.settled();
  return placed;
}

describe('the area in the 3D view', () => {
  it("draws each building in its finding's colour, and the belts as tubes", () => {
    const { drawn, tubes } = drawnInTheScene();

    expect(drawn('smelter').material.color.getHexString()).toBe(statusColours.starved.slice(1));
    expect(drawn('constructor').material.color.getHexString()).toBe(statusColours.unknown.slice(1));
    expect(tubes()).toHaveLength(1);
  });

  it('colours a belt the analysis names a bottleneck in the bottleneck colour', () => {
    const { analysis, tubes, settled } = drawnInTheScene();
    const colour = () => {
      const [tube] = tubes();
      if (!(tube instanceof THREE.Mesh) || !(tube.material instanceof THREE.MeshLambertMaterial))
        throw new Error('the belt is not drawn');
      return tube.material.color.getHexString();
    };
    expect(colour()).not.toBe(conveyorColours.trouble.slice(1));

    analysis.set({ machines: [], generators: [], bottlenecks: [{ id: 'belt' }] });
    settled();

    expect(colour()).toBe(conveyorColours.trouble.slice(1));
  });

  it('outlines a machine in the colour of the factory that owns it', () => {
    const { factories, scene, settled } = drawnInTheScene();
    const outline = () => {
      const edges = scene
        .getObjectByName('area')!
        .children.find((object) => object.userData['building']?.id === 'smelter')
        ?.children.find((child) => child instanceof THREE.LineSegments);
      return edges instanceof THREE.LineSegments &&
        edges.material instanceof THREE.LineBasicMaterial
        ? edges.material.color.getHexString()
        : null;
    };
    expect(outline()).toBeNull();

    factories.set([{ factoryId: 'f1', name: 'Iron', machines: [{ id: 'smelter', owner: 'f1' }] }]);
    settled();

    expect(outline()).toBe(outlineColours[0].slice(1));
  });

  it('draws a truck station once, from its footprint, and nothing for the marker /map carries for it', () => {
    const { scene, loadedWorld, settled } = drawnInTheScene();
    const drawnCount = () => scene.getObjectByName('area')!.children.length;
    const withoutMarkers = drawnCount();

    loadedWorld.set({
      ...world,
      truckStations: [
        {
          id: 'container',
          name: 'Ore in',
          place: { x: -10, y: 0, z: 20 },
          unloads: false,
          fluid: false,
          vehiclePathNetwork: 0,
          unused: false,
          refuelling: 'noVehicleRefuels',
          fuelPerMinute: null,
          fuel: null,
          cargo: [],
          fuelInSlot: null,
          holds: null,
          vehicles: [],
        },
      ],
    });
    settled();

    expect(drawnCount()).toBe(withoutMarkers);
    expect(
      scene
        .getObjectByName('area')!
        .children.filter((object) => object.userData['building']?.id === 'container'),
    ).toHaveLength(1);
  });

  it('fades what is not connected to the factory being viewed', () => {
    const { connected, settled, drawn } = drawnInTheScene();

    connected.set(new Set(['smelter']));
    settled();

    expect(drawn('smelter').material.transparent).toBe(false);
    expect(drawn('container').material.opacity).toBe(UnconnectedToFactoryOpacity);
  });

  it('hides the buildings and belts that are not shown, and cuts at the height it is told', () => {
    const { area, shown, settled, drawn, tubes } = drawnInTheScene();

    shown.set(upToTwoMetres);
    settled();

    expect(drawn('container').visible).toBe(false);
    expect(drawn('smelter').visible).toBe(true);
    expect(tubes()[0].visible).toBe(false);
    expect(area.cuts.lines.keepsVisible(2)).toBe(true);
    expect(area.cuts.lines.keepsVisible(2.01)).toBe(false);

    shown.set(everything);
    settled();
    expect(drawn('container').visible).toBe(true);
    expect(area.cuts.lines.keepsVisible(5000)).toBe(true);
  });

  it('lets go of the selected building once a floor hides it, and keeps it under the height slider', () => {
    const { area, press, shown, lit, settled } = drawnInTheScene();
    press(-10, 0);

    shown.set(upToTwoMetres);
    settled();
    expect(area.selected()?.id).toBe('container');

    lit.set(upToTwoMetres);
    settled();
    expect(area.selected()).toBeNull();
  });

  it('cuts belts at both edges of a floor, for a press too', () => {
    const { area, shown, settled } = drawnInTheScene();
    const between = (from: number, to: number) => {
      shown.set({ ...everything, building: () => false, ranges: [{ from, to }] });
      settled();
      return area.hitBy(pressFromAbove(5, 5));
    };

    expect(between(0, 300)).not.toBeNull();
    expect(between(300, 600)).toBeNull();
    expect(between(-600, 0)).toBeNull();
  });

  it('draws and presses a belt in each range, and not between them', () => {
    const { area, shown, settled, tubes } = drawnInTheScene();
    const at = (ranges: Shown['ranges']) => {
      shown.set({ ...everything, building: () => false, ranges });
      settled();
      return area.hitBy(pressFromAbove(5, 5)) !== null;
    };
    const [{ material }] = tubes().filter((object) => object instanceof THREE.Mesh);

    expect(at([{ from: -900, to: -600 }, ...oneRange, { from: 100, to: 300 }])).toBe(true);
    expect(rangesDrawnBy([material].flat()[0])).toEqual([
      [-9, -6],
      [0, 1],
      [1, 3],
    ]);
    expect(
      at([
        { from: -900, to: 0 },
        { from: 300, to: 900 },
      ]),
    ).toBe(false);
  });

  it('lets go of the selected belt once no part of it is shown', () => {
    const { area, press, lit, settled } = drawnInTheScene();
    press(5, 5);

    lit.set({ ...everything, line: ({ highest }) => highest >= 100 });
    settled();
    expect(area.selectedConveyor()?.id).toBe('belt');

    lit.set({ ...everything, line: ({ lowest }) => lowest > 100 });
    settled();
    expect(area.selectedConveyor()).toBeNull();
  });

  it('does not frame the area again when a floor is chosen', () => {
    const { frame, shown, lit, settled } = drawnInTheScene();
    expect(frame).toHaveBeenCalledTimes(1);

    shown.set(upToTwoMetres);
    lit.set(upToTwoMetres);
    settled();

    expect(frame).toHaveBeenCalledTimes(1);
  });

  it('lights up the glowing building, the chosen machines and what the factory preview owns', () => {
    const { press, chosen, preview, settled, drawn } = drawnInTheScene();
    const plain = drawn('constructor').material;

    press(0, 0);
    chosen.set(new Set(['constructor']));
    preview.set(previewOwning(['container']));
    settled();

    const emissive = (name: string) => drawn(name).material.emissive.getHexString();
    expect(emissive('smelter')).toBe('ffd54f');
    expect(emissive('constructor')).toBe('1565c0');
    expect(emissive('container')).toBe('00695c');

    chosen.set(new Set());
    settled();
    expect(drawn('constructor').material).toBe(plain);
  });

  it('draws a building the factory preview owns whole, also where a floor is cut', () => {
    const { preview, scene, shown, settled, drawn } = drawnInTheScene();
    preview.set(previewOwning(['container', 'belt']));
    shown.set({ ...everything, ranges: twoRanges });
    settled();

    const { material } = drawn('container');
    expect(material.emissive.getHexString()).toBe('00695c');
    expect(() => rangesDrawnBy(material)).toThrow('not cut by height');
    expect(material.clippingPlanes ?? []).toEqual([]);
    const [ownBelts] = scene.getObjectByName('factory-preview')!.children;
    if (!(ownBelts instanceof THREE.Mesh)) throw new Error('The preview draws no belts');
    expect(rangesDrawnBy(ownBelts.material)).toEqual(twoRangesInMetres);
  });

  it("draws the factory preview's belts beside the area", () => {
    const { preview, scene, settled } = drawnInTheScene();

    preview.set(previewOwning(['belt']));
    settled();

    expect(scene.getObjectByName('factory-preview')!.children).toHaveLength(1);
  });

  it('lets go of the shapes of the drawing before when the area is drawn again', () => {
    const { factories, analysis, scene, settled } = drawnInTheScene();
    factories.set([{ factoryId: 'f1', name: 'Iron', machines: [{ id: 'smelter', owner: 'f1' }] }]);
    settled();
    const before = shapesIn(scene, 'area');
    expect(before.kept()).toHaveLength(5);

    analysis.set({ machines: [], generators: [], bottlenecks: [] });
    settled();

    expect(before.kept()).toEqual([]);
    expect(shapesIn(scene, 'area').shapes).toHaveLength(5);
  });

  it('lets go of the preview before, and keeps the ball its handovers share', () => {
    const { preview, scene, settled } = drawnInTheScene();
    const inside = { id: 'smelter', className: smelter.className };
    preview.set({ ...previewOwning(['belt']), outputs: [{ inside, items: [], outside: null }] });
    settled();
    const before = shapesIn(scene, 'factory-preview');
    const [, ball] = before.shapes;
    expect(before.kept()).toHaveLength(2);

    preview.set(undefined);
    settled();

    expect(before.kept()).toEqual([ball]);
  });

  it('lets go of everything drawn once the view is closed', () => {
    const { area, preview, press, scene, settled } = drawnInTheScene();
    const inside = { id: 'smelter', className: smelter.className };
    preview.set({ ...previewOwning(['belt']), outputs: [{ inside, items: [], outside: null }] });
    press(5, 5);
    settled();
    const drawn = ['area', 'factory-preview', 'selected-conveyor'].map((layer) =>
      shapesIn(scene, layer),
    );
    expect(drawn.map(({ shapes }) => shapes.length)).toEqual([4, 2, 1]);

    area.dispose();

    expect(drawn.flatMap(({ kept }) => kept())).toEqual([]);
  });

  it('places on screen the machines that can be chosen and are shown', () => {
    const { area, shown, settled } = drawnInTheScene();

    expect(area.machinesOnScreen().map((machine) => machine.id)).toEqual([
      'smelter',
      'constructor',
    ]);
    expect(area.machinesOnScreen()[1]).toEqual({ id: 'constructor', x: 10, y: 0 });

    shown.set({ ...upToTwoMetres, building: () => false });
    settled();
    expect(area.machinesOnScreen()).toEqual([]);
  });

  it('hits neither a building nor a belt that is not shown', () => {
    const { area, shown, settled } = drawnInTheScene();

    shown.set(upToTwoMetres);
    settled();

    expect(area.hitBy(pressFromAbove(-10, 0))).toBeNull();
    expect(area.hitBy(pressFromAbove(5, 5))).toBeNull();
  });

  it('frames the area once the world is drawn, and only once', () => {
    const { area, frame, loadedWorld, chosen, settled } = inTheScene();
    settled();
    expect(frame).not.toHaveBeenCalled();
    expect(area.framed()).toBe(false);

    loadedWorld.set(world);
    settled();
    chosen.set(new Set(['smelter']));
    loadedWorld.set({ ...world });
    settled();

    expect(frame).toHaveBeenCalledTimes(1);
    expect(frame.mock.calls[0][1]).toBe(20);
    expect(area.framed()).toBe(true);
  });

  it('frames the first thing drawn beside the buildings and belts in an area without either', () => {
    const { area, frame, besideBuildingsAndBelts, loadedWorld, settled } = inTheScene([]);
    const paths = new THREE.Box3(new THREE.Vector3(1, 0, 1), new THREE.Vector3(30, 5, 3));
    besideBuildingsAndBelts.mockReturnValue([new THREE.Box3(), paths]);

    loadedWorld.set({ ...world, conveyors: [] });
    settled();

    expect(frame).toHaveBeenCalledTimes(1);
    expect(frame.mock.calls[0][0]).toEqual(paths);
    expect(area.framed()).toBe(true);
  });

  it('selects the building a press hits', () => {
    const { area, press } = drawnInTheScene();

    press(0, 0);

    expect(area.selected()?.id).toBe('smelter');
    expect(area.selectedConveyor()).toBeNull();
  });

  it('selects the belt a press hits instead of a selected building, and lights it up', () => {
    const { area, press, scene, settled } = drawnInTheScene();
    press(0, 0);

    press(5, 5);
    settled();

    expect(area.selected()).toBeNull();
    expect(area.selectedConveyor()?.id).toBe('belt');
    expect(scene.getObjectByName('selected-conveyor')!.children).toHaveLength(1);
  });

  it('says how far the building lies, so a layer can lie in front of it', () => {
    const { area } = drawnInTheScene();
    const highest = area.hitBy(pressFromAbove(-10, 0))!.metresFromCamera;
    expect(highest).toBeLessThan(area.hitBy(pressFromAbove(0, 0))!.metresFromCamera - 15);
  });

  it('lets go of the selected building, and of the selected belt', () => {
    const { area, press } = drawnInTheScene();
    press(0, 0);
    area.letGo();
    expect(area.selected()).toBeNull();

    press(5, 5);
    area.letGo();
    expect(area.selectedConveyor()).toBeNull();
  });

  it('neither glows the selected building nor lights up the selected belt while a factory is defined', () => {
    const { press, defining, scene, settled, drawn } = drawnInTheScene();
    press(0, 0);
    defining.set(true);
    settled();
    expect(drawn('smelter').material.emissive.getHexString()).not.toBe('ffd54f');

    press(5, 5);
    settled();
    expect(scene.getObjectByName('selected-conveyor')!.children).toHaveLength(0);
  });

  it('selects the belt a link names, and frames it once the area is framed', () => {
    const { area, frame, loadedWorld, settled } = inTheScene();

    area.select('belt');
    loadedWorld.set(world);
    settled();

    expect(area.selectedConveyor()?.id).toBe('belt');
    expect(frame).toHaveBeenCalledTimes(2);
    expect(frame.mock.calls[1][1]).toBe(45);
  });
});

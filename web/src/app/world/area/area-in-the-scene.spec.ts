import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { FactoryPreview } from '../../api/models/factory-preview';
import { MapConveyor } from '../../api/models/map-conveyor';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { MachineStatus, statusColours } from '../map/map-model';
import { AreaBuilding, areaInTheScene } from './area-in-the-scene';
import { RailsInTheScene } from './rails-in-the-scene';
import { VehiclesInTheScene } from './vehicles-in-the-scene';
import { Area, UnconnectedToFactoryOpacity } from './area-model';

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
  conveyors: [belt],
};

const anArea: Area = { x0: -5000, y0: -5000, x1: 5000, y1: 5000 };

function inTheScene(buildings = [smelter, constructor, container]) {
  const loadedWorld = signal<WorldMapResponse | undefined>(undefined);
  const connected = signal<ReadonlySet<string> | null>(null);
  const defining = signal(false);
  const rails = {
    bounds: () => new THREE.Box3(),
    hitBy: vi.fn<RailsInTheScene['hitBy']>(() => null),
    letGo: vi.fn(),
    pointAt: vi.fn<RailsInTheScene['pointAt']>(() => false),
  };
  const vehicles = {
    hitBy: vi.fn<VehiclesInTheScene['hitBy']>(() => null),
    letGo: vi.fn(),
    bounds: vi.fn(() => new THREE.Box3()),
  };
  const chosen = signal<ReadonlySet<string>>(new Set());
  const preview = signal<FactoryPreview | undefined>(undefined);
  const frame = vi.fn<(box: THREE.Box3, minimumAcross: number) => void>();
  const area = TestBed.runInInjectionContext(() =>
    areaInTheScene({
      world: loadedWorld,
      area: () => anArea,
      buildings: () => buildings,
      findings: () =>
        new Map<string, { limit: MachineStatus }>([['smelter', { limit: 'starved' }]]),
      owners: () => new Map(),
      connected,
      bottlenecks: () => new Set(),
      defining,
      chosen,
      preview,
      frame,
      rails: () => rails,
      vehicles: () => vehicles,
    }),
  );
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
    connected,
    defining,
    rails,
    vehicles,
    chosen,
    preview,
    frame,
    settled,
    drawn,
    tubes,
  };
}

const pressFromAbove = (x: number, z: number, pointerType = 'mouse') => ({
  x: 0,
  y: 0,
  pointerType,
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

  it('hides what stands above the cut-off, and brings the roof down to the highest building left', () => {
    const { area, settled, drawn, tubes } = drawnInTheScene();
    expect(area.heights()).toEqual({ low: 0, high: 20 });

    area.cutOff.set(0);
    settled();

    expect(drawn('container').visible).toBe(false);
    expect(drawn('smelter').visible).toBe(true);
    expect(tubes()[0].visible).toBe(false);
    expect(area.clips[0].constant).toBe(2);

    area.cutOff.set(null);
    settled();
    expect(drawn('container').visible).toBe(true);
    expect(area.clips[0].constant).toBe(Infinity);
  });

  it('lights up the glowing building, the chosen machines and what the factory preview owns', () => {
    const { area, chosen, preview, settled, drawn } = drawnInTheScene();
    const plain = drawn('constructor').material;

    area.press(pressFromAbove(0, 0));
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

  it("draws the factory preview's belts beside the area", () => {
    const { preview, scene, settled } = drawnInTheScene();

    preview.set(previewOwning(['belt']));
    settled();

    expect(scene.getObjectByName('factory-preview')!.children).toHaveLength(1);
  });

  it('places on screen the machines that can be chosen and are shown', () => {
    const { area, settled } = drawnInTheScene();

    expect(area.machinesOnScreen().map((machine) => machine.id)).toEqual([
      'smelter',
      'constructor',
    ]);
    expect(area.machinesOnScreen()[1]).toEqual({ id: 'constructor', x: 10, y: 0 });

    area.cutOff.set(-1);
    settled();
    expect(area.machinesOnScreen()).toEqual([]);
  });

  it('hits neither what stands above the cut-off nor a belt the roof cuts away', () => {
    const { area, settled } = drawnInTheScene();

    area.cutOff.set(0);
    settled();

    expect(area.press(pressFromAbove(-10, 0))).toBe(false);
    expect(area.press(pressFromAbove(5, 5))).toBe(false);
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

  it('frames the vehicle paths of an area that holds nothing else', () => {
    const { area, frame, vehicles, loadedWorld, settled } = inTheScene([]);
    const paths = new THREE.Box3(new THREE.Vector3(1, 0, 1), new THREE.Vector3(30, 5, 3));
    vehicles.bounds.mockReturnValue(paths);

    loadedWorld.set({ ...world, conveyors: [] });
    settled();

    expect(frame).toHaveBeenCalledTimes(1);
    expect(frame.mock.calls[0][0]).toEqual(paths);
    expect(area.framed()).toBe(true);
  });

  it('selects the building a press hits, and lets go of a picked rail piece', () => {
    const { area, rails } = drawnInTheScene();

    expect(area.press(pressFromAbove(0, 0))).toBe(true);

    expect(area.selected()?.id).toBe('smelter');
    expect(area.selectedConveyor()).toBeNull();
    expect(rails.letGo).toHaveBeenCalled();
  });

  it('selects the belt a press hits, and lights it up', () => {
    const { area, scene, settled } = drawnInTheScene();

    area.press(pressFromAbove(5, 5));
    settled();

    expect(area.selected()).toBeNull();
    expect(area.selectedConveyor()?.id).toBe('belt');
    expect(scene.getObjectByName('selected-conveyor')!.children).toHaveLength(1);
  });

  it('picks a rail piece instead when it lies nearer the camera than the building', () => {
    const { area, rails } = drawnInTheScene();
    const pick = vi.fn();
    rails.hitBy.mockReturnValue({ metresFromCamera: 10, pick });

    expect(area.press(pressFromAbove(0, 0))).toBe(true);
    expect(pick).toHaveBeenCalled();
    expect(area.selected()).toBeNull();

    rails.hitBy.mockReturnValue({ metresFromCamera: 200, pick });
    area.press(pressFromAbove(0, 0));
    expect(area.selected()?.id).toBe('smelter');
  });

  it('picks a vehicle path when it lies nearest the camera, and never selects a machine with it', () => {
    const { area, rails, vehicles } = drawnInTheScene();
    const pickPath = vi.fn();
    const pickRail = vi.fn();
    vehicles.hitBy.mockReturnValue({ metresFromCamera: 5, pick: pickPath });
    rails.hitBy.mockReturnValue({ metresFromCamera: 10, pick: pickRail });

    expect(area.press(pressFromAbove(0, 0))).toBe(true);
    expect(pickPath).toHaveBeenCalled();
    expect(pickRail).not.toHaveBeenCalled();
    expect(rails.letGo).toHaveBeenCalled();
    expect(area.selected()).toBeNull();

    vehicles.hitBy.mockReturnValue({ metresFromCamera: 20, pick: pickPath });
    area.press(pressFromAbove(0, 0));
    expect(pickRail).toHaveBeenCalled();
    expect(vehicles.letGo).toHaveBeenCalled();
  });

  it('lets go of a picked vehicle path when a press selects a building', () => {
    const { area, vehicles } = drawnInTheScene();

    area.press(pressFromAbove(0, 0));

    expect(area.selected()?.id).toBe('smelter');
    expect(vehicles.letGo).toHaveBeenCalled();
  });

  it('lets go of the selection when a press hits nothing', () => {
    const { area } = drawnInTheScene();
    area.press(pressFromAbove(0, 0));

    expect(area.press(pressFromAbove(30, 30))).toBe(false);

    expect(area.selected()).toBeNull();
  });

  it('takes a tap on a lit rail risk as asking for its card, and selects nothing', () => {
    const { area, rails } = drawnInTheScene();
    rails.pointAt.mockReturnValue(true);

    expect(area.press(pressFromAbove(0, 0, 'touch'))).toBe(false);
    expect(area.selected()).toBeNull();
    expect(rails.hitBy).not.toHaveBeenCalled();
  });

  it('neither glows the selected building nor lights up the selected belt while a factory is defined', () => {
    const { area, defining, scene, settled, drawn } = drawnInTheScene();
    area.press(pressFromAbove(0, 0));
    defining.set(true);
    settled();
    expect(drawn('smelter').material.emissive.getHexString()).not.toBe('ffd54f');

    area.press(pressFromAbove(5, 5));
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

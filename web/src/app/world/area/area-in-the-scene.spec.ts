import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { FactoryPreview } from '../../api/models/factory-preview';
import { MapConveyor } from '../../api/models/map-conveyor';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { MachineStatus, statusColours } from '../map/map-model';
import { AreaBuilding, areaInTheScene } from './area-in-the-scene';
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
  conveyors: [belt],
};

const anArea: Area = { x0: -5000, y0: -5000, x1: 5000, y1: 5000 };

function inTheScene() {
  const loadedWorld = signal<WorldMapResponse | undefined>(undefined);
  const connected = signal<ReadonlySet<string> | null>(null);
  const glowing = signal<string | null>(null);
  const chosen = signal<ReadonlySet<string>>(new Set());
  const preview = signal<FactoryPreview | undefined>(undefined);
  const frame = vi.fn<(box: THREE.Box3, minimumAcross: number) => void>();
  const area = TestBed.runInInjectionContext(() =>
    areaInTheScene({
      world: loadedWorld,
      area: () => anArea,
      buildings: () => [smelter, constructor, container],
      findings: () =>
        new Map<string, { limit: MachineStatus }>([['smelter', { limit: 'starved' }]]),
      owners: () => new Map(),
      connected,
      bottlenecks: () => new Set(),
      glowing,
      chosen,
      preview,
      frame,
      railBounds: () => new THREE.Box3(),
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
    glowing,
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
    const { glowing, chosen, preview, settled, drawn } = drawnInTheScene();
    const plain = drawn('constructor').material;

    glowing.set('smelter');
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

  it('answers which building or belt a press hits, and how far from the camera', () => {
    const { area } = drawnInTheScene();

    const onTheSmelter = area.hitBy(pressFromAbove(0, 0))!;
    expect(onTheSmelter.building?.id).toBe('smelter');
    expect(onTheSmelter.conveyor).toBeNull();
    expect(onTheSmelter.metresFromCamera).toBeCloseTo(98);

    expect(area.hitBy(pressFromAbove(5, 5))!.conveyor?.id).toBe('belt');
    expect(area.hitBy(pressFromAbove(30, 30))).toBeNull();
  });

  it('hits neither what stands above the cut-off nor a belt the roof cuts away', () => {
    const { area, settled } = drawnInTheScene();

    area.cutOff.set(0);
    settled();

    expect(area.hitBy(pressFromAbove(-10, 0))).toBeNull();
    expect(area.hitBy(pressFromAbove(5, 5))).toBeNull();
  });

  it('frames the area once the world is drawn, and only once', () => {
    const { area, frame, loadedWorld, glowing, settled } = inTheScene();
    settled();
    expect(frame).not.toHaveBeenCalled();
    expect(area.framed()).toBe(false);

    loadedWorld.set(world);
    settled();
    glowing.set('smelter');
    loadedWorld.set({ ...world });
    settled();

    expect(frame).toHaveBeenCalledTimes(1);
    expect(frame.mock.calls[0][1]).toBe(20);
    expect(area.framed()).toBe(true);
  });
});

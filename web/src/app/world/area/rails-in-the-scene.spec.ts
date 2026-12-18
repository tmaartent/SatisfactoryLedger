import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { Api } from '../../api/api';
import { getRailDesignRisks } from '../../api/fn/world/get-rail-design-risks';
import { getRails } from '../../api/fn/world/get-rails';
import { FootprintDocument } from '../../api/models/footprint-document';
import { MapRails } from '../../api/models/map-rails';
import { MapTrack } from '../../api/models/map-track';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailsResponse } from '../../api/models/rails-response';
import { TrackPosition } from '../../api/models/track-position';
import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { Area } from './area-model';
import { railsInTheScene } from './rails-in-the-scene';

const track = (id: string, from: number, to: number, unused = false): MapTrack => ({
  id,
  railNetwork: unused ? 1 : 0,
  unused,
  lengthMetres: Math.abs(to - from),
  curve: [from, to].map((x) => ({
    location: { x, y: 0, z: 10 },
    arriveTangent: { x: to - from, y: 0, z: 0 },
    leaveTangent: { x: to - from, y: 0, z: 0 },
  })),
});

const at = (x: number): TrackPosition => ({ x, y: 0, z: 10 });

const aLine: MapRails = {
  tracks: [track('main', 0, 50), track('side', 50, 120), track('far away', 5000, 5100)],
  signals: [
    { id: 'entry', kind: 'block', at: at(50), towards: { x: 1, y: 0, z: 0 }, twoWay: false },
  ],
  bufferStops: [{ id: 'end', track: 'side', at: at(120), towards: { x: 1, y: 0, z: 0 } }],
  stations: [
    {
      id: 'station',
      name: 'Goes',
      from: at(0),
      to: at(16),
      building: {
        className: 'Build_TrainStation_C',
        position: { x: 800, y: 0, z: 1000 },
        yaw: 180,
      },
      platforms: [
        {
          id: 'freight',
          kind: 'freight',
          from: at(16),
          to: at(32),
          turnedRound: false,
          building: {
            className: 'Build_TrainDockingStation_C',
            position: { x: 2400, y: 0, z: 1000 },
            yaw: 180,
          },
        },
        {
          id: 'empty',
          kind: 'empty',
          from: at(32),
          to: at(48),
          turnedRound: false,
          building: {
            className: 'Build_TrainPlatformEmpty_C',
            position: { x: 4000, y: 0, z: 1000 },
            yaw: 180,
          },
        },
      ],
    },
  ],
};

const trainStationFootprint: FootprintDocument = {
  id: 'Build_TrainStation_C',
  minX: -800,
  minY: -1700,
  maxX: 800,
  maxY: 1700,
  volumes: [
    {
      minX: -800,
      minY: -1700,
      minZ: -1050,
      maxX: 800,
      maxY: 1700,
      maxZ: 1050,
      rotationX: 0,
      rotationY: 0,
      rotationZ: 0,
      rotationW: 1,
      offsetX: 0,
      offsetY: 0,
      offsetZ: 1050,
    },
  ],
};

const blocksOf: RailsResponse = {
  holdsRails: true,
  tracks: [
    { id: 'main', block: 0, blockColour: 0, pathBlock: false },
    { id: 'side', block: 1, blockColour: 1, pathBlock: true },
  ],
  switches: [],
  trains: [],
  trainRiskKinds: [],
  trainRisksNotCheckedBecause: null,
};

const noRisks: RailDesignRisksResponse = { risks: [], kinds: [], notCheckedBecause: null };

const stillWorkingOut = () => new Promise<RailsResponse>(() => undefined);

const anArea: Area = { x0: -1000, y0: -1000, x1: 20000, y1: 1000 };

function inScene(
  options: {
    rails?: RailsResponse | Promise<RailsResponse>;
    designRisks?: RailDesignRisksResponse;
    shapes?: MapRails;
    footprints?: FootprintDocument[];
    factoryView?: boolean;
    openTab?: string;
    areaFramed?: boolean;
    defining?: boolean;
  } = {},
) {
  const answers = new Map<unknown, unknown>([
    [getRails, options.rails ?? blocksOf],
    [getRailDesignRisks, options.designRisks ?? noRisks],
  ]);
  const api = {
    invoke$Response: vi.fn(async (fn: unknown) => ({ status: 200, body: await answers.get(fn) })),
  };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const clips = [new THREE.Plane(new THREE.Vector3(0, -1, 0), Infinity)];
  const openTab = signal<string | undefined>(options.openTab);
  const frame = vi.fn<(box: THREE.Box3) => void>();
  const areaFramed = signal(options.areaFramed ?? true);
  const defining = signal(options.defining ?? false);
  const rails = TestBed.runInInjectionContext(() =>
    railsInTheScene({
      snapshot: signal({ id: 's1' }),
      shapes: signal(options.shapes ?? aLine),
      footprints: signal(options.footprints ?? [trainStationFootprint]),
      area: signal(anArea),
      factoryView: signal(options.factoryView ?? false),
      openTab: () => openTab(),
      frame,
      areaFramed,
      defining,
      clips,
    }),
  );
  const scene = new THREE.Scene();
  rails.attach({ scene });
  const settled = () => TestBed.inject(ApplicationRef).whenStable();
  return { rails, scene, clips, settled, openTab, frame, areaFramed, defining };
}

const named = (scene: THREE.Object3D, name: string): THREE.Mesh[] => {
  const found: THREE.Mesh[] = [];
  scene.traverse((object) => {
    if (object.name === name && object instanceof THREE.Mesh) found.push(object);
  });
  return found;
};

const colourOf = (mesh: THREE.Mesh): string =>
  `#${(mesh.material instanceof THREE.MeshLambertMaterial ? mesh.material.color : new THREE.Color()).getHexString()}`;

const tracksBy = (scene: THREE.Object3D) =>
  Object.fromEntries(
    named(scene, 'tracks').map((mesh) => [colourOf(mesh), mesh.userData['tracks']]),
  );

describe('the tracks in the scene before their blocks are worked out', () => {
  it('draws the tracks lying in the area in the neutral rail colour, and says the blocks are being worked out', async () => {
    const { rails, scene } = inScene({ rails: stillWorkingOut() });
    TestBed.tick();
    expect(tracksBy(scene)).toEqual({ '#9e9e9e': ['main', 'side'] });
    expect(rails.key()?.tracks).toEqual({ colour: '#9e9e9e', text: 'Blocks: being worked out' });
  });

  it('colours the tracks by block once the blocks are in, keeping the rest of the rails as drawn', async () => {
    let answer: (rails: RailsResponse) => void = () => undefined;
    const { rails, scene, settled } = inScene({
      rails: new Promise<RailsResponse>((resolve) => (answer = resolve)),
    });
    TestBed.tick();
    const signalBefore = named(scene, 'signal-post')[0];
    answer(blocksOf);
    await settled();
    expect(tracksBy(scene)).toEqual({ '#42a5f5': ['main'], '#66bb6a': ['side'] });
    expect(named(scene, 'signal-post')[0]).toBe(signalBefore);
    expect(rails.key()?.tracks).toEqual({ colour: '#42a5f5', text: 'Tracks by block' });
  });

  it('marks the tracks of a path block', async () => {
    const { scene, settled } = inScene();
    await settled();
    expect(named(scene, 'path-blocks').map((mesh) => mesh.userData['tracks'])).toEqual([['side']]);
  });

  it('draws an unused rail network muted, before and after the blocks are in', async () => {
    const shapes = { ...aLine, tracks: [track('main', 0, 50), track('abandoned', 50, 120, true)] };
    const pending = inScene({ shapes, rails: stillWorkingOut() });
    TestBed.tick();
    expect(tracksBy(pending.scene)['#555b60']).toEqual(['abandoned']);
    TestBed.resetTestingModule();
    const ready = inScene({ shapes });
    await ready.settled();
    expect(tracksBy(ready.scene)['#555b60']).toEqual(['abandoned']);
  });

  it('keeps the tracks neutral with the reason when working out the rails failed', async () => {
    const failed = Promise.reject(new Error('the rails could not be read'));
    failed.catch(() => undefined);
    const { rails, scene, settled } = inScene({ rails: failed });
    await settled();
    expect(tracksBy(scene)).toEqual({ '#9e9e9e': ['main', 'side'] });
    expect(rails.key()?.tracks.text).toBe('Blocks: not worked out, the rails could not be read');
  });
});

const signalIn = (scene: THREE.Object3D, id: string) => {
  let found: THREE.Object3D | undefined;
  scene.traverse((object) => {
    if (object.name === 'signal' && object.userData['signal'].id === id) found = object;
  });
  const marker = found?.children.find((child) => child.name === 'signal-marker');
  return marker instanceof THREE.Mesh ? marker : undefined;
};

const inError = (signals: string[], unused: boolean): RailDesignRisksResponse => ({
  risks: [
    {
      kind: 'noExitSignal',
      site: 'signal',
      sitsAt: signals[0],
      tracks: [],
      signalsInError: signals,
      position: at(50),
      numbers: [],
      unused,
      trains: [],
      signals,
    },
  ],
  kinds: [
    {
      kind: 'noExitSignal',
      title: 'No exit signal',
      summary: '',
      source: '',
      sourceUrl: '',
      order: 'stopsTrains',
      count: 1,
    },
  ],
  notCheckedBecause: null,
});

describe('the signals in the scene', () => {
  const twoSignals: MapRails = {
    ...aLine,
    signals: [
      { id: 'block', kind: 'block', at: at(50), towards: { x: 0, y: 1, z: 0 }, twoWay: false },
      { id: 'path', kind: 'path', at: at(60), towards: { x: 1, y: 0, z: 0 }, twoWay: false },
    ],
  };

  it('draws a signal as a post beside its track with a marker pointing the way it faces', async () => {
    const { scene, settled } = inScene({ shapes: twoSignals });
    await settled();
    const marker = signalIn(scene, 'block')!;
    marker.geometry.computeBoundingBox();
    expect(marker.geometry.boundingBox!.max.z).toBeCloseTo(0.8);
    expect(marker.parent!.position.y).toBeCloseTo(10);
    expect(Math.abs(marker.parent!.position.x - -45)).toBeCloseTo(2.5);
  });

  it('tells block and path signals apart', async () => {
    const { scene, settled } = inScene({ shapes: twoSignals });
    await settled();
    expect(colourOf(signalIn(scene, 'block')!)).toBe('#fafafa');
    expect(colourOf(signalIn(scene, 'path')!)).toBe('#ffb300');
  });

  it('draws a signal in error red', async () => {
    const { scene, settled } = inScene({
      shapes: twoSignals,
      designRisks: inError(['path'], false),
    });
    await settled();
    expect(colourOf(signalIn(scene, 'path')!)).toBe('#e53935');
    expect(colourOf(signalIn(scene, 'block')!)).toBe('#fafafa');
  });

  it("doesn't draw a signal red while its unused network's risks are hidden (BR-A26)", async () => {
    const { scene, settled } = inScene({
      shapes: twoSignals,
      designRisks: inError(['path'], true),
    });
    await settled();
    expect(colourOf(signalIn(scene, 'path')!)).toBe('#ffb300');
  });
});

describe('the buffer stops and train stations in the scene', () => {
  it('draws the buffer stops', async () => {
    const { scene, settled } = inScene();
    await settled();
    expect(named(scene, 'buffer-stop').map((mesh) => mesh.userData['bufferStop'].id)).toEqual([
      'end',
    ]);
  });

  it('draws a train station and its empty platforms, and leaves its freight and fluid platforms to the buildings', async () => {
    const { scene, settled } = inScene();
    await settled();
    expect(named(scene, 'station').map((mesh) => mesh.userData['station'].name)).toEqual(['Goes']);
    expect(named(scene, 'platform').map((mesh) => mesh.userData['platform'].id)).toEqual(['empty']);
  });

  it('draws a train station as the box of its class, standing and turned where the save has it', async () => {
    const { scene, settled } = inScene();
    await settled();
    const [station] = named(scene, 'station');
    const box = new THREE.Box3().setFromObject(station);
    expect([box.min.x, box.max.x, box.min.z, box.max.z]).toEqual([-95, -79, -17, 17]);
    expect([box.min.y, box.max.y]).toEqual([10, 31]);
  });

  it('draws an empty platform whose class has no footprint as a slab along its track', async () => {
    const { scene, settled } = inScene();
    await settled();
    const [platform] = named(scene, 'platform');
    const box = new THREE.Box3().setFromObject(platform);
    expect([box.min.x, box.max.x]).toEqual([-63, -47]);
    expect(box.max.y).toBeCloseTo(10 + 0.3 + 2);
  });
});

describe("the rails in a factory's 3D view", () => {
  const materialsIn = (scene: THREE.Object3D) => {
    const materials: THREE.Material[] = [];
    scene.traverse((object) => {
      if (object instanceof THREE.Mesh && object.material instanceof THREE.Material)
        materials.push(object.material);
    });
    return materials;
  };

  it('are faded as not connected and clipped at the box', async () => {
    const { scene, clips, settled } = inScene({ factoryView: true });
    await settled();
    const materials = materialsIn(scene);
    expect(materials.length).toBeGreaterThan(0);
    for (const material of materials) {
      expect(material.opacity).toBeCloseTo(0.18);
      expect(material.clippingPlanes).toBe(clips);
    }
  });

  it("aren't faded in an area's view", async () => {
    const { scene, settled } = inScene();
    await settled();
    for (const material of materialsIn(scene)) expect(material.opacity).toBe(1);
  });
});

describe('the rail key of the legend', () => {
  it('explains the unused rail network and the signal in error', async () => {
    const { rails, settled } = inScene();
    await settled();
    expect(rails.key()).toEqual({
      tracks: { colour: '#42a5f5', text: 'Tracks by block' },
      unused: '#555b60',
      signalInError: '#e53935',
    });
  });

  it('is left out where no track lies in the area', async () => {
    const { rails, settled } = inScene({ shapes: { ...aLine, tracks: [track('far', 500, 600)] } });
    await settled();
    expect(rails.key()).toBeNull();
  });
});

describe('framing the rails', () => {
  it('gives the box around the tracks lying in the area, in the scene', () => {
    const { rails } = inScene({ rails: stillWorkingOut() });
    const box = rails.bounds();
    expect(box.min.x).toBeCloseTo(-95);
    expect(box.max.x).toBeCloseTo(25);
    expect(box.min.y).toBeCloseTo(10);
  });
});

const pressFromAbove = (x: number, z = 0) => ({
  hits: (among: readonly THREE.Object3D[]) =>
    new THREE.Raycaster(new THREE.Vector3(x, 100, z), new THREE.Vector3(0, -1, 0)).intersectObjects(
      [...among],
      false,
    ),
});

const pointerAbove = (x: number, z = 0, on = { x: 0, y: 0 }) => ({
  ...pressFromAbove(x, z),
  ...on,
});

describe('pressing a rail piece', () => {
  it("shows a track's rail network, that its block is being worked out, and its length", () => {
    const { rails } = inScene({ rails: stillWorkingOut() });
    TestBed.tick();
    rails.hitBy(pressFromAbove(-70))!.pick();
    expect(rails.picked()).toEqual({
      title: 'Track',
      status: null,
      lines: ['50 m long', 'Blocks: being worked out', 'Rail network 1 of 1'],
      buildable: null,
    });
  });

  it("shows a picked track's block once the blocks arrive", async () => {
    let answer: (rails: RailsResponse) => void = () => undefined;
    const { rails, settled } = inScene({
      rails: new Promise<RailsResponse>((resolve) => (answer = resolve)),
    });
    TestBed.tick();
    rails.hitBy(pressFromAbove(0))!.pick();
    answer(blocksOf);
    await settled();
    expect(rails.picked()?.lines).toEqual(['70 m long', 'Path block 2', 'Rail network 1 of 1']);
  });

  it('says a track lies on an unused rail network', async () => {
    const shapes = { ...aLine, tracks: [track('main', 0, 50), track('abandoned', 50, 120, true)] };
    const { rails, settled } = inScene({ shapes });
    await settled();
    rails.hitBy(pressFromAbove(0))!.pick();
    expect(rails.picked()?.lines[2]).toBe('Rail network 2 of 2, unused: no train stops on it');
  });

  it("shows a signal's kind, and nothing more when it has no signal error", async () => {
    const { rails, settled } = inScene();
    await settled();
    rails.hitBy(pressFromAbove(-45, 2.5))!.pick();
    expect(rails.picked()).toEqual({
      title: 'Block signal',
      status: null,
      lines: [],
      buildable: null,
    });
  });

  it('names the signal error of a signal in error as its status', async () => {
    const { rails, settled } = inScene({ designRisks: inError(['entry'], false) });
    await settled();
    rails.hitBy(pressFromAbove(-45, 2.5))!.pick();
    expect(rails.picked()).toEqual({
      title: 'Block signal',
      status: 'No exit signal: see Rail design',
      lines: [],
      buildable: null,
    });
  });

  it('shows which track end a buffer stop closes: the end of its track, its block and rail network', async () => {
    const { rails, settled } = inScene();
    await settled();
    rails.hitBy(pressFromAbove(25))!.pick();
    expect(rails.picked()).toEqual({
      title: 'Buffer stop',
      status: null,
      lines: ['Closes the end of a 70 m track', 'Path block 2', 'Rail network 1 of 1'],
      buildable: null,
    });
  });

  it("says a buffer stop's track block is being worked out until the blocks arrive", () => {
    const { rails } = inScene({ rails: stillWorkingOut() });
    TestBed.tick();
    rails.hitBy(pressFromAbove(25))!.pick();
    expect(rails.picked()?.lines).toEqual([
      'Closes the end of a 70 m track',
      'Blocks: being worked out',
      'Rail network 1 of 1',
    ]);
  });

  it("shows a train station's name and platforms, and an empty platform's place in their row, each with its own class and id for the icon and the map", async () => {
    const { rails, settled } = inScene();
    await settled();
    rails.hitBy(pressFromAbove(-90))!.pick();
    expect(rails.picked()).toEqual({
      title: 'Train station',
      status: null,
      lines: ['Goes', 'Platforms in their row: freight, empty'],
      buildable: { id: 'station', className: 'Build_TrainStation_C' },
    });
    rails.letGo();
    expect(rails.picked()).toBeNull();
    rails.hitBy(pressFromAbove(-55))!.pick();
    expect(rails.picked()).toEqual({
      title: 'Empty platform 2 of 2 of Goes',
      status: null,
      lines: ['Platforms in their row: freight, empty'],
      buildable: { id: 'empty', className: 'Build_TrainPlatformEmpty_C' },
    });
  });

  it('gives a station from an older snapshot no class name, but still its id for the map', async () => {
    const station = { ...aLine.stations[0], building: null, platforms: [] };
    const { rails, settled } = inScene({ shapes: { ...aLine, stations: [station] } });
    await settled();
    rails.hitBy(pressFromAbove(-90))!.pick();
    expect(rails.picked()?.buildable).toEqual({ id: 'station', className: null });
  });

  it('says how far the piece lies, so the page can tell it from a building in front', async () => {
    const { rails, settled } = inScene();
    await settled();
    expect(rails.hitBy(pressFromAbove(-70))!.metresFromCamera).toBeCloseTo(100 - 10.05);
  });

  it('hits nothing beside the rails, or where the clip planes cut them away', async () => {
    const { rails, clips, settled } = inScene();
    await settled();
    expect(rails.hitBy(pressFromAbove(-70, 30))).toBeNull();
    clips[0].constant = 5;
    expect(rails.hitBy(pressFromAbove(-70))).toBeNull();
  });

  it('lets a press through to the machines while a factory is being defined', async () => {
    const { rails, settled, defining } = inScene({ defining: true });
    await settled();
    expect(rails.hitBy(pressFromAbove(-70))).toBeNull();
    defining.set(false);
    expect(rails.hitBy(pressFromAbove(-70))).not.toBeNull();
  });
});

describe('the rail design risks of an area', () => {
  const risk = (
    kind: RailDesignRiskResponse['kind'],
    x: number | null,
    unused = false,
  ): RailDesignRiskResponse => ({
    kind,
    site: 'block',
    sitsAt: `${kind} at ${x}`,
    tracks: ['main'],
    signalsInError: [],
    position: x === null ? null : at(x),
    numbers: [],
    unused,
    trains: [],
    signals: ['entry'],
  });
  const junction = risk('junctionGuardedByBlockSignals', 40);
  const unusedDeadEnd = risk('deadEnd', 60, true);
  const farAway = risk('deadEnd', 5050);
  const nowhere = risk('signalOnNoTrack', null);
  const report: RailDesignRisksResponse = {
    risks: [junction, unusedDeadEnd, farAway, nowhere],
    kinds: [
      {
        kind: 'junctionGuardedByBlockSignals',
        title: 'Junction guarded by block signals',
        summary: 'Trains can lock up in the junction.',
        source: 'Wiki',
        sourceUrl: 'https://example.org',
        order: 'canLockOrCollide',
        count: 1,
      },
    ],
    notCheckedBecause: null,
  };
  const chosen = (scene: THREE.Object3D, name: string) =>
    named(scene, name).filter((mesh) => mesh.visible && mesh.parent?.visible);

  it('lists the risks whose place lies in the area, with the kinds of the whole report', async () => {
    const { rails, settled } = inScene({ designRisks: report });
    await settled();
    expect(rails.designReport()?.risks).toEqual([junction, unusedDeadEnd]);
    expect(rails.designReport()?.kinds).toEqual(report.kinds);
  });

  it("lets go of a chosen risk on an unused network when its network's risks are hidden again (BR-A26)", async () => {
    const { rails, settled } = inScene({ designRisks: report });
    await settled();
    rails.choice.showUnusedDesignRisks.set(true);
    rails.choice.pickedDesignRisk.set(unusedDeadEnd);
    TestBed.tick();
    expect(rails.choice.pickedDesignRisk()).toBe(unusedDeadEnd);
    rails.choice.showUnusedDesignRisks.set(false);
    expect(rails.choice.pickedDesignRisk()).toBeNull();
  });

  it('lights the chosen risk in yellow, its tracks, its signals and a ring at its place, while the Rail design tab is open', async () => {
    const { rails, scene, settled } = inScene({ designRisks: report, openTab: 'rail-design' });
    await settled();
    expect(chosen(scene, 'picked-risk')).toEqual([]);
    rails.choice.pickedDesignRisk.set(junction);
    TestBed.tick();
    const [tracks] = chosen(scene, 'picked-risk');
    expect(tracks.userData['tracks']).toEqual(['main']);
    expect(chosen(scene, 'picked-signal')).toHaveLength(1);
    const [ring] = chosen(scene, 'picked-risk-place');
    expect(ring.position.x).toBeCloseTo(40 - 95);
    expect(ring.position.y).toBeGreaterThan(10);
    for (const mesh of [tracks, ring])
      expect(
        mesh.material instanceof THREE.MeshBasicMaterial && mesh.material.color.getHexString(),
      ).toBe('ffeb3b');
  });

  it('lights nothing while another tab is open', async () => {
    const { rails, scene, settled, openTab } = inScene({ designRisks: report, openTab: 'info' });
    await settled();
    rails.choice.pickedDesignRisk.set(junction);
    TestBed.tick();
    expect(chosen(scene, 'picked-risk-place')).toEqual([]);
    openTab.set('rail-design');
    TestBed.tick();
    expect(chosen(scene, 'picked-risk-place')).toHaveLength(1);
  });

  it('frames the chosen risk once, around its place', async () => {
    const { rails, settled, frame } = inScene({ designRisks: report, openTab: 'rail-design' });
    await settled();
    rails.choice.pickedDesignRisk.set(junction);
    TestBed.tick();
    TestBed.tick();
    expect(frame).toHaveBeenCalledTimes(1);
    const box: THREE.Box3 = frame.mock.calls[0][0];
    expect(box.containsPoint(new THREE.Vector3(40 - 95, 10.5, 0))).toBe(true);
    rails.choice.pickedDesignRisk.set(null);
    TestBed.tick();
    expect(frame).toHaveBeenCalledTimes(1);
  });

  it('chooses the risk a See in 3D link names once the risks are in, and frames it', async () => {
    const { rails, settled, frame } = inScene({ designRisks: report, openTab: 'rail-design' });
    rails.choice.choose({ tab: 'rail-design', kind: junction.kind, sitsAt: junction.sitsAt });
    await settled();
    TestBed.tick();
    expect(rails.choice.pickedDesignRisk()).toBe(junction);
    expect(frame).toHaveBeenCalledTimes(1);
  });

  it("chooses a named risk on an unused network with its network's risks shown", async () => {
    const { rails, settled } = inScene({ designRisks: report, openTab: 'rail-design' });
    rails.choice.choose({ tab: 'rail-design', kind: 'deadEnd', sitsAt: unusedDeadEnd.sitsAt });
    await settled();
    TestBed.tick();
    expect(rails.choice.showUnusedDesignRisks()).toBe(true);
    expect(rails.choice.pickedDesignRisk()).toBe(unusedDeadEnd);
  });

  it('frames a named risk only once the page has framed the area', async () => {
    const { rails, settled, frame, areaFramed } = inScene({
      designRisks: report,
      openTab: 'rail-design',
      areaFramed: false,
    });
    rails.choice.choose({ tab: 'rail-design', kind: junction.kind, sitsAt: junction.sitsAt });
    await settled();
    TestBed.tick();
    expect(frame).not.toHaveBeenCalled();
    areaFramed.set(true);
    TestBed.tick();
    expect(frame).toHaveBeenCalledTimes(1);
  });

  it("says the chosen risk's order, title, summary and place, and nothing once let go", async () => {
    const { rails, settled } = inScene({ designRisks: report });
    await settled();
    expect(rails.chosenDesignRisk()).toBeNull();
    rails.choice.pickedDesignRisk.set(junction);
    expect(rails.chosenDesignRisk()).toEqual({
      order: 'Can lock or collide',
      title: 'Junction guarded by block signals',
      summary: 'Trains can lock up in the junction.',
      place: 'Block at 40, 0',
    });
    rails.choice.pickedDesignRisk.set(null);
    expect(rails.chosenDesignRisk()).toBeNull();
  });

  it("shows the lit-up risk's card at a pointer over it, and closes it at a pointer elsewhere", async () => {
    const { rails, settled } = inScene({ designRisks: report, openTab: 'rail-design' });
    await settled();
    rails.choice.pickedDesignRisk.set(junction);
    TestBed.tick();

    expect(rails.pointAt(pointerAbove(-70, 0, { x: 120, y: 80 }))).toBe(true);
    expect(rails.card()).toEqual({
      order: 'Can lock or collide',
      title: 'Junction guarded by block signals',
      summary: 'Trains can lock up in the junction.',
      place: 'Block at 40, 0',
      sticksOut: null,
      trains: [],
      x: 120,
      y: 80,
    });
    expect(rails.pointAt(pointerAbove(0))).toBe(false);
    expect(rails.card()).toBeNull();
  });

  it('shows no card while a factory is being defined, so a tap on the risk reaches the machines', async () => {
    const { rails, settled } = inScene({
      designRisks: report,
      openTab: 'rail-design',
      defining: true,
    });
    await settled();
    rails.choice.pickedDesignRisk.set(junction);
    TestBed.tick();

    expect(rails.pointAt(pointerAbove(-70, 0, { x: 120, y: 80 }))).toBe(false);
    expect(rails.card()).toBeNull();
  });

  it('shows no card while nothing is lit, and closes it when the risk is let go', async () => {
    const { rails, settled, openTab } = inScene({ designRisks: report, openTab: 'info' });
    await settled();
    rails.choice.pickedDesignRisk.set(junction);
    TestBed.tick();
    expect(rails.pointAt(pointerAbove(-70))).toBe(false);
    expect(rails.card()).toBeNull();

    openTab.set('rail-design');
    TestBed.tick();
    rails.pointAt(pointerAbove(-70));
    expect(rails.card()).not.toBeNull();
    rails.choice.pickedDesignRisk.set(null);
    TestBed.tick();
    expect(rails.card()).toBeNull();
  });

  it('closes the card when the pointer leaves the view', async () => {
    const { rails, settled } = inScene({ designRisks: report, openTab: 'rail-design' });
    await settled();
    rails.choice.pickedDesignRisk.set(junction);
    TestBed.tick();
    rails.pointAt(pointerAbove(-70));
    rails.pointAt(null);
    expect(rails.card()).toBeNull();
  });
});

describe('the train risks of an area', () => {
  const vehicle = (id: string, kind: 'locomotive' | 'freightWagon') => ({
    id,
    kind,
    facesBackwards: false,
  });
  const trainRisk = (
    kind: TrainRiskResponse['kind'],
    x: number | null,
    trains: string[],
    more: Partial<TrainRiskResponse> = {},
  ): TrainRiskResponse => ({
    kind,
    site: 'blocks',
    sitsAt: `${kind} at ${x}`,
    trains,
    tracks: ['main'],
    position: x === null ? null : at(x),
    numbers: [],
    heldUp: [],
    from: null,
    to: null,
    standing: null,
    ...more,
  });
  const waitCycle = trainRisk('waitCycle', 60, ['coal', 'ore'], { tracks: ['main', 'side'] });
  const doesNotFit = trainRisk('doesNotFitAfterPathSignal', 50, ['coal'], {
    site: 'signal',
    sitsAt: 'entry',
    standing: {
      signal: 'entry',
      room: 32,
      stands: [{ track: 'main', from: 18, to: 50 }],
      tail: [{ track: 'main', from: 2, to: 18 }],
      vehicles: [
        vehicle('l1', 'locomotive'),
        vehicle('w1', 'freightWagon'),
        vehicle('w2', 'freightWagon'),
      ],
    },
  });
  const throughLine = trainRisk('trainStationOnAThroughLine', 40, ['ore'], { heldUp: ['held'] });
  const noPath = trainRisk('noPath', null, ['sand']);
  const farAway = trainRisk('waitCycle', 5050, ['sand', 'ore']);
  const train = (
    id: string,
    name: string,
    route: string[],
    risks: TrainRiskResponse[],
  ): TrainResponse => ({
    id,
    name,
    length: 48,
    twoHeaded: false,
    vehicles: [],
    stops: [],
    legs: [
      {
        from: { station: 'a', name: 'A' },
        to: { station: 'b', name: 'B' },
        tracks: route,
        blocks: [],
      },
    ],
    unpredictableLegs: [],
    risks,
    riskCount: risks.length,
  });
  const kinds = (
    [
      ['waitCycle', 'Wait cycle', 'canLock'],
      ['doesNotFitAfterPathSignal', "Train doesn't fit after a path signal", 'canLock'],
      ['trainStationOnAThroughLine', 'Train station on a through line', 'minor'],
    ] as const
  ).map(([kind, title, order]) => ({
    kind,
    title,
    summary: `${title}, in short.`,
    source: 'Wiki',
    sourceUrl: 'https://example.org',
    order,
    count: 1,
  }));
  const withTrains: RailsResponse = {
    ...blocksOf,
    trains: [
      train('coal', 'Coal Express', ['main', 'side', 'far away'], [waitCycle, doesNotFit]),
      train('ore', 'Ore Line', ['side', 'far away'], [waitCycle, throughLine, farAway]),
      train('sand', 'Sand Run', ['far away'], [noPath, farAway]),
      train('held', '', ['main'], []),
    ],
    trainRiskKinds: kinds,
  };
  const shown = (scene: THREE.Object3D, name: string) =>
    named(scene, name).filter((mesh) => mesh.visible && mesh.parent?.visible);
  const basicColour = (mesh: THREE.Mesh) =>
    mesh.material instanceof THREE.MeshBasicMaterial && `#${mesh.material.color.getHexString()}`;

  it('lists the trains with a risk of their own whose place lies in the area, each with only those risks, a risk of several trains under each', async () => {
    const { rails, settled } = inScene({ rails: withTrains });
    await settled();
    const report = rails.trainReport();
    expect(report?.trains.map((train) => [train.id, train.risks, train.riskCount])).toEqual([
      ['coal', [waitCycle, doesNotFit], 2],
      ['ore', [waitCycle, throughLine], 2],
    ]);
    expect(report?.riskKinds).toEqual(kinds);
    expect(report?.notChecked).toBeNull();
  });

  it('lets go of the picked train risk when another train is chosen', async () => {
    const { rails, settled } = inScene({ rails: withTrains });
    await settled();
    rails.choice.chosenTrain.set('coal');
    rails.choice.pickedTrainRisk.set(waitCycle);
    rails.choice.chosenTrain.set('ore');
    expect(rails.choice.pickedTrainRisk()).toBeNull();
  });

  it("lights the chosen train risk's place and draws the routes of its trains and those held up, each in its train's colour on the map, cut at the area's edge", async () => {
    const { rails, scene, settled } = inScene({ rails: withTrains, openTab: 'trains' });
    await settled();
    rails.choice.pickedTrainRisk.set(throughLine);
    TestBed.tick();
    expect(shown(scene, 'picked-risk-place')).toHaveLength(1);
    expect(
      shown(scene, 'train-route').map((mesh) => [mesh.userData['tracks'], basicColour(mesh)]),
    ).toEqual([
      [['side'], '#ffca28'],
      [['main'], '#f06292'],
    ]);
  });

  it('draws the routes of every train in a wait cycle', async () => {
    const { rails, scene, settled } = inScene({ rails: withTrains, openTab: 'trains' });
    await settled();
    rails.choice.pickedTrainRisk.set(waitCycle);
    TestBed.tick();
    expect(shown(scene, 'train-route').map((mesh) => mesh.userData['train'])).toEqual([
      'coal',
      'ore',
    ]);
  });

  it("draws a doesn't-fit risk's train where it stops, car by car, the part past the room red and labelled", async () => {
    const { rails, scene, settled } = inScene({ rails: withTrains, openTab: 'trains' });
    await settled();
    rails.choice.pickedTrainRisk.set(doesNotFit);
    TestBed.tick();
    expect(
      shown(scene, 'standing-car').map((mesh) => [mesh.userData['car'], basicColour(mesh)]),
    ).toEqual([
      [0, '#455a64'],
      [1, '#cfd8dc'],
      [2, '#e53935'],
    ]);
    const [front] = shown(scene, 'standing-car');
    front.geometry.computeBoundingBox();
    expect(front.geometry.boundingBox!.max.x).toBeCloseTo(50 - 0.5 - 95, 0);
    expect(front.geometry.boundingBox!.min.x).toBeCloseTo(50 - 15.5 - 95, 0);
    const labels: THREE.Object3D[] = [];
    scene.traverse((object) => {
      if (object.name === 'standing-train-label') labels.push(object);
    });
    expect(labels.map((label) => label.userData['text'])).toEqual(['16 m of the train sticks out']);
  });

  it('lights nothing of a train risk while another tab is open', async () => {
    const { rails, scene, settled } = inScene({ rails: withTrains, openTab: 'rail-design' });
    await settled();
    rails.choice.pickedTrainRisk.set(doesNotFit);
    TestBed.tick();
    expect(shown(scene, 'standing-car')).toEqual([]);
    expect(shown(scene, 'train-route')).toEqual([]);
  });

  it('chooses the train risk a See in 3D link names under the train it names', async () => {
    const { rails, settled } = inScene({ rails: withTrains, openTab: 'trains' });
    rails.choice.choose({
      tab: 'trains',
      kind: 'waitCycle',
      sitsAt: waitCycle.sitsAt,
      train: 'ore',
    });
    await settled();
    TestBed.tick();
    expect(rails.choice.chosenTrain()).toBe('ore');
    expect(rails.choice.pickedTrainRisk()).toBe(waitCycle);
  });

  it('chooses a named train risk under one of its trains when the train it names is only held up', async () => {
    const { rails, settled } = inScene({ rails: withTrains, openTab: 'trains' });
    rails.choice.choose({
      tab: 'trains',
      kind: 'trainStationOnAThroughLine',
      sitsAt: throughLine.sitsAt,
      train: 'held',
    });
    await settled();
    TestBed.tick();
    expect(rails.choice.chosenTrain()).toBe('ore');
    expect(rails.choice.pickedTrainRisk()).toBe(throughLine);
  });

  it('frames the chosen train risk once', async () => {
    const { rails, settled, frame } = inScene({ rails: withTrains, openTab: 'trains' });
    await settled();
    rails.choice.pickedTrainRisk.set(throughLine);
    TestBed.tick();
    TestBed.tick();
    expect(frame).toHaveBeenCalledTimes(1);
  });

  it("says the chosen train risk's order, title, summary, place and its trains with their colours", async () => {
    const { rails, settled } = inScene({ rails: withTrains });
    await settled();
    expect(rails.chosenTrainRisk()).toBeNull();
    rails.choice.pickedTrainRisk.set(throughLine);
    expect(rails.chosenTrainRisk()).toEqual({
      order: 'Minor',
      title: 'Train station on a through line',
      summary: 'Train station on a through line, in short.',
      place: 'Blocks at 40, 0',
      sticksOut: null,
      trains: [
        { name: 'Ore Line', colour: '#ffca28', heldUp: false },
        { name: 'Unnamed train', colour: '#f06292', heldUp: true },
      ],
    });
    rails.choice.pickedTrainRisk.set(doesNotFit);
    expect(rails.chosenTrainRisk()?.sticksOut).toBe('16 m of the train sticks out');
  });

  it("shows the lit-up train risk's card with its trains, over its place but not over a train's route", async () => {
    const { rails, settled } = inScene({ rails: withTrains, openTab: 'trains' });
    await settled();
    rails.choice.pickedTrainRisk.set(throughLine);
    TestBed.tick();

    expect(rails.pointAt(pointerAbove(0))).toBe(false);
    expect(rails.pointAt(pointerAbove(-70, 0, { x: 5, y: 6 }))).toBe(true);
    expect(rails.card()).toMatchObject({
      title: 'Train station on a through line',
      trains: [
        { name: 'Ore Line', colour: '#ffca28', heldUp: false },
        { name: 'Unnamed train', colour: '#f06292', heldUp: true },
      ],
      x: 5,
      y: 6,
    });
  });

  it("says in a doesn't-fit risk's card how much of the train sticks out", async () => {
    const { rails, settled } = inScene({ rails: withTrains, openTab: 'trains' });
    await settled();
    rails.choice.pickedTrainRisk.set(doesNotFit);
    TestBed.tick();

    expect(rails.pointAt(pointerAbove(50 - 8 - 95))).toBe(true);
    expect(rails.card()?.sticksOut).toBe('16 m of the train sticks out');
  });
});

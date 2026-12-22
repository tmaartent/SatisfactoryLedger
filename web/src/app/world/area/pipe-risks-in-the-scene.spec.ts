import { ApplicationRef, resource, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { Api } from '../../api/api';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { Area } from './area-model';
import { pipeRisksInTheScene } from './pipe-risks-in-the-scene';

const risk = (
  overrides: Partial<DesignRiskResponse> & Pick<DesignRiskResponse, 'kind' | 'piece'>,
): DesignRiskResponse => ({
  position: { x: 0, y: 0, z: 0 },
  machines: [],
  unconnected: false,
  numbers: [],
  placement: null,
  ...overrides,
});

const designRisks: DesignRisksResponse = {
  risks: [
    risk({ kind: 'pumpWithoutPower', piece: 'pump-1', position: { x: 0, y: 20, z: 0 } }),
    risk({
      kind: 'pumpWithoutPower',
      piece: 'pump-2',
      position: { x: 0, y: 30, z: 0 },
      unconnected: true,
    }),
    risk({ kind: 'pumpThatLiftsNothing', piece: 'pump-3', position: { x: 30, y: 0, z: 0 } }),
    risk({ kind: 'pumpThatLiftsNothing', piece: 'far away', position: { x: 5000, y: 0, z: 0 } }),
  ],
  kinds: [],
};

const world: WorldMapResponse = {
  machines: [],
  providers: [],
  consumers: [],
  footprints: [],
  rails: { tracks: [], signals: [], stations: [], bufferStops: [] },
  vehiclePaths: [],
  truckStations: [],
  conveyors: [],
  logistics: [],
};

const aroundTheMiddle: Area = { x0: -10000, y0: -10000, x1: 10000, y1: 10000 };

type Answer = { status: 200; body: DesignRisksResponse } | { status: 202; body: undefined };

function inTheScene(answer: Promise<Answer> = Promise.resolve({ status: 200, body: designRisks })) {
  const api = { invoke$Response: vi.fn(() => answer) };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const openTab = signal<string | undefined>(undefined);
  const defining = signal(false);
  const areaFramed = signal(false);
  const frame = vi.fn<(box: THREE.Box3) => void>();
  const risks = TestBed.runInInjectionContext(() =>
    pipeRisksInTheScene({
      snapshot: () => ({ id: 's1' }),
      world: resource({ loader: () => Promise.resolve(world) }),
      buildingName: (className) => `named ${className}`,
      area: () => aroundTheMiddle,
      buildings: () => [],
      openTab,
      defining,
      areaFramed,
      frame,
    }),
  );
  const scene = new THREE.Scene();
  risks.attach({ scene });
  const settled = () => TestBed.inject(ApplicationRef).whenStable();
  const lit = () => {
    const meshes: THREE.Mesh[] = [];
    scene.traverse((object) => {
      if (object instanceof THREE.Mesh) meshes.push(object);
    });
    return meshes.length;
  };
  return { risks, openTab, defining, areaFramed, frame, settled, lit };
}

async function settledInTheScene() {
  const placed = inTheScene();
  await placed.settled();
  return placed;
}

describe('the pipe risks in the 3D view of an area', () => {
  it('lists the risks standing in the area, the unconnected ones only once shown', async () => {
    const { risks, settled } = await settledInTheScene();

    expect(risks.listing().listed.map((listed) => listed.piece)).toEqual(['pump-1', 'pump-3']);
    expect(risks.count()).toBe(2);

    risks.showUnconnected.set(true);
    await settled();

    expect(risks.listing().listed.map((listed) => listed.piece)).toEqual([
      'pump-1',
      'pump-2',
      'pump-3',
    ]);
  });

  it('lights up the listed risks only while the Pipe design tab is open', async () => {
    const { openTab, settled, lit } = await settledInTheScene();
    expect(lit()).toBe(0);

    openTab.set('pipe-design');
    await settled();
    expect(lit()).toBe(2);

    openTab.set('info');
    await settled();
    expect(lit()).toBe(0);
  });

  it('lights up nothing while a factory is being defined, nor a kind that is unticked', async () => {
    const { risks, openTab, defining, settled, lit } = await settledInTheScene();
    openTab.set('pipe-design');

    risks.unticked.set(new Set(['pumpThatLiftsNothing']));
    await settled();
    expect(lit()).toBe(1);

    defining.set(true);
    await settled();
    expect(lit()).toBe(0);
  });

  it('lets go of the focused risk once it is no longer listed', async () => {
    const { risks, settled } = await settledInTheScene();
    risks.showUnconnected.set(true);
    await settled();
    const unconnected = risks.listing().listed.find((listed) => listed.piece === 'pump-2')!;

    risks.focused.set(unconnected);
    await settled();
    expect(risks.focused()).toBe(unconnected);

    risks.showUnconnected.set(false);
    await settled();
    expect(risks.focused()).toBeNull();
  });

  it('frames a lit focused risk once, after the area is framed', async () => {
    const { risks, openTab, areaFramed, frame, settled } = await settledInTheScene();
    openTab.set('pipe-design');
    const [first, second] = risks.listing().listed;

    risks.focused.set(first);
    await settled();
    expect(frame).not.toHaveBeenCalled();

    areaFramed.set(true);
    await settled();
    expect(frame).toHaveBeenCalledTimes(1);

    risks.showUnconnected.set(true);
    await settled();
    expect(frame).toHaveBeenCalledTimes(1);

    risks.focused.set(second);
    await settled();
    expect(frame).toHaveBeenCalledTimes(2);
  });

  it('focuses the risk a link names once the risks are worked out, showing the unconnected ones for it', async () => {
    let answer: (answered: Answer) => void = () => undefined;
    const { risks, settled } = inTheScene(new Promise((resolve) => (answer = resolve)));

    risks.choose({ kind: 'pumpWithoutPower', piece: 'pump-2' });
    answer({ status: 200, body: designRisks });
    await settled();

    expect(risks.focused()?.piece).toBe('pump-2');
    expect(risks.showUnconnected()).toBe(true);
  });

  it('chooses only once, so a later listing leaves the focus as the player set it', async () => {
    const { risks, settled } = await settledInTheScene();

    risks.choose({ kind: 'pumpThatLiftsNothing', piece: 'pump-3' });
    await settled();
    risks.focused.set(null);
    risks.showUnconnected.set(true);
    await settled();

    expect(risks.focused()).toBeNull();
  });

  it('counts the risks as pending while the analysis service works them out', () => {
    const { risks } = inTheScene(new Promise(() => undefined));

    expect(risks.count()).toBe('pending');
  });

  it('counts the risks as failed when they could not be worked out', async () => {
    const failure = Promise.reject<Answer>(new Error('Server error'));
    failure.catch(() => undefined);
    const { risks, settled } = inTheScene(failure);
    await settled();

    expect(risks.count()).toBe('failed');
  });
});

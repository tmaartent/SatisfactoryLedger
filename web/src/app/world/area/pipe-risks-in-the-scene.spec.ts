import { ApplicationRef, resource, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { Api } from '../../api/api';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { MapConveyor } from '../../api/models/map-conveyor';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { everything } from '../shown/what-is-shown';
import { Area } from './area-model';
import { Cuts } from './cuts';
import { cutDifferently, rangesDrawnBy, twoRangesInMetres } from './height-cut.testing';
import { layersFromAbove } from './layers-from-above.testing';
import { pipeRisksInTheScene } from './pipe-risks-in-the-scene';

const risk = (
  overrides: Partial<DesignRiskResponse> & Pick<DesignRiskResponse, 'kind' | 'piece'>,
): DesignRiskResponse => ({
  pieceClassName: 'Build_PipelinePump_C',
  position: { x: 0, y: 0, z: 0 },
  machines: [],
  unused: false,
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
      unused: true,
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
  vehicles: [],
  holdsSavedPlaces: true,
  conveyors: [],
  logistics: [],
};

const pump = {
  id: 'pump-on-a-floor',
  className: 'Build_PipelinePump_C',
  position: { x: 0, y: 0, z: 1000 },
  yaw: 0,
};

const pipe: MapConveyor = {
  id: 'pipe',
  className: 'Build_Pipeline_C',
  kind: 'pipe',
  contents: null,
  looseEnds: 0,
  curve: [0, 1000].map((x) => ({
    location: { x, y: 500, z: 100 },
    arriveTangent: { x: 1000, y: 0, z: 0 },
    leaveTangent: { x: 1000, y: 0, z: 0 },
  })),
};

const aroundTheMiddle: Area = { x0: -10000, y0: -10000, x1: 10000, y1: 10000 };

type Answer = { status: 200; body: DesignRisksResponse } | { status: 202; body: undefined };

function inTheScene(answer: Promise<Answer> = Promise.resolve({ status: 200, body: designRisks })) {
  const api = { invoke$Response: vi.fn(() => answer) };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const openTab = signal<string | undefined>(undefined);
  const defining = signal(false);
  const shown = signal(everything);
  const cuts = new Cuts();
  const risks = TestBed.runInInjectionContext(() =>
    pipeRisksInTheScene({
      snapshot: () => ({ id: 's1' }),
      world: resource({ loader: () => Promise.resolve({ ...world, conveyors: [pipe] }) }),
      buildingName: (className) => `named ${className}`,
      area: () => aroundTheMiddle,
      buildings: () => [pump],
      shown,
      cuts,
      openTab,
      defining,
    }),
  );
  const { scene, framed } = layersFromAbove(risks.layer);
  const settled = () => TestBed.inject(ApplicationRef).whenStable();
  const meshesLit = () => {
    const meshes: THREE.Mesh[] = [];
    scene.traverse((object) => {
      if (object instanceof THREE.Mesh) meshes.push(object);
    });
    return meshes;
  };
  const lit = () => meshesLit().length;
  return { risks, openTab, defining, shown, cuts, framed, settled, lit, meshesLit };
}

async function settledInTheScene() {
  const placed = inTheScene();
  await placed.settled();
  return placed;
}

describe('the pipe risks in the 3D view of an area', () => {
  it('lists the risks standing in the area, the unconnected ones only once shown', async () => {
    const { risks, settled } = await settledInTheScene();

    expect(risks.choice.shown().map((listed) => listed.piece)).toEqual(['pump-1', 'pump-3']);
    expect(risks.count()).toBe(2);

    risks.choice.showUnused.set(true);
    await settled();

    expect(risks.choice.shown().map((listed) => listed.piece)).toEqual([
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

    risks.choice.unticked.set(new Set(['pumpThatLiftsNothing']));
    await settled();
    expect(lit()).toBe(1);

    defining.set(true);
    await settled();
    expect(lit()).toBe(0);
  });

  it('lights up a risk only on the floors shown: a building and its mark whole or not at all, a pipe up to the edge', async () => {
    const { openTab, shown, cuts, settled, meshesLit } = inTheScene(
      Promise.resolve({
        status: 200,
        body: {
          risks: [
            risk({ kind: 'pumpWithoutPower', piece: pump.id, position: { x: 0, y: 0, z: 10 } }),
            risk({ kind: 'pumpThatLiftsNothing', piece: 'pipe', position: { x: 0, y: 5, z: 1 } }),
          ],
          kinds: [],
        },
      }),
    );
    openTab.set('pipe-design');
    await settled();
    const visible = () => meshesLit().map((mesh) => mesh.visible);
    expect(visible()).toEqual([true, true, true, true]);
    const [, , , line] = meshesLit();
    cutDifferently(cuts, 'lit');
    expect(rangesDrawnBy([line.material].flat()[0])).toEqual(twoRangesInMetres);

    shown.set({ ...everything, building: () => false, at: (height) => height < 500 });
    await settled();
    expect(visible()).toEqual([false, false, true, true]);
  });

  it('frames the picked risk around its place, only while it is lit', async () => {
    const { risks, openTab, framed, settled } = await settledInTheScene();
    risks.choice.picked.set(risks.choice.shown()[1]);
    await settled();
    expect(framed).toEqual([]);

    openTab.set('pipe-design');
    await settled();
    expect(framed).toHaveLength(1);
    expect(framed[0].getCenter(new THREE.Vector3()).x).toBeCloseTo(30);
  });

  it('picks the risk a See in 3D link names by its piece once the risks are worked out', async () => {
    let answer: (answered: Answer) => void = () => undefined;
    const { risks, settled } = inTheScene(new Promise((resolve) => (answer = resolve)));

    risks.choose({ kind: 'pumpWithoutPower', piece: 'pump-2' });
    answer({ status: 200, body: designRisks });
    await settled();

    expect(risks.choice.picked()?.piece).toBe('pump-2');
    expect(risks.choice.showUnused()).toBe(true);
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

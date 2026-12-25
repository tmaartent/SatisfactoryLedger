import { ApplicationRef, resource, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { Api } from '../../api/api';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { designRiskNames } from './design-risk-list';
import { pipeRiskChoice } from './pipe-risk-choice';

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
    risk({
      kind: 'pumpWithoutPower',
      piece: 'pump-1',
      position: { x: 0, y: 70, z: 0 },
      machines: [
        { id: 'blender-1', className: 'Build_Blender_C', recipe: null },
        { id: 'blender-2', className: 'Build_Blender_C', recipe: null },
        { id: 'extractor-1', className: 'Build_WaterPump_C', recipe: null },
      ],
      numbers: [{ name: 'pipes only unpowered pumps lift', value: 3, unit: null }],
    }),
    risk({
      kind: 'pumpWithoutPower',
      piece: 'pump-2',
      position: { x: 0, y: 80, z: 0 },
      unconnected: true,
    }),
    risk({ kind: 'pumpThatLiftsNothing', piece: 'pump-3', position: { x: 30, y: 0, z: 0 } }),
    risk({ kind: 'feedPipeBelowTheInput', piece: 'pipe-1', position: { x: 45, y: 0, z: 0 } }),
  ],
  kinds: [
    {
      kind: 'pumpWithoutPower',
      title: 'A pump without power',
      summary: '',
      pages: 'p. 5',
      count: 2,
      checked: true,
      notCheckedBecause: null,
    },
  ],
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
  logistics: [
    {
      id: 'pump-1',
      className: 'Build_PipelinePump_C',
      contents: null,
      isGenerator: false,
      position: { x: 0, y: 70, z: 0 },
      yaw: 0,
    },
  ],
};

type Answer = { status: 200; body: DesignRisksResponse } | { status: 202; body: undefined };

function aChoice(answer: Promise<Answer> = Promise.resolve({ status: 200, body: designRisks })) {
  const api = { invoke$Response: vi.fn(() => answer) };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const openTab = signal<string | undefined>(undefined);
  const choice = TestBed.runInInjectionContext(() =>
    pipeRiskChoice({
      snapshot: () => ({ id: 's1' }),
      openTab,
      world: resource({ loader: () => Promise.resolve(world) }),
      buildingName: (className) => `named ${className}`,
    }),
  );
  const settled = () => TestBed.inject(ApplicationRef).whenStable();
  return { choice, settled, openTab };
}

async function aSettledChoice() {
  const made = aChoice();
  await made.settled();
  return made;
}

const pieces = (risks: readonly DesignRiskResponse[]) => risks.map((listed) => listed.piece);

describe('the choice of a pipe design risk, one for the map and the 3D view (BR-A24)', () => {
  it("lists the risks of connected networks in the answer's own order, and counts the unconnected ones", async () => {
    const { choice } = await aSettledChoice();

    expect(pieces(choice.listing().listed)).toEqual(['pump-1', 'pump-3', 'pipe-1']);
    expect(choice.listing().unconnected).toBe(1);
  });

  it('lists the unconnected risks too once they are shown', async () => {
    const { choice, settled } = await aSettledChoice();

    choice.showUnused.set(true);
    await settled();

    expect(pieces(choice.listing().listed)).toEqual(['pump-1', 'pump-2', 'pump-3', 'pipe-1']);
  });

  it('shows the listed risks of the kinds left ticked', async () => {
    const { choice, settled } = await aSettledChoice();

    choice.unticked.set(new Set(['pumpThatLiftsNothing']));
    await settled();

    expect(pieces(choice.shown())).toEqual(['pump-1', 'pipe-1']);
    expect(pieces(choice.listing().listed)).toEqual(['pump-1', 'pump-3', 'pipe-1']);
  });

  it('lists only the risks the view keeps, such as those standing in an area', async () => {
    const api = {
      invoke$Response: vi.fn(() => Promise.resolve({ status: 200, body: designRisks })),
    };
    TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
    const choice = TestBed.runInInjectionContext(() =>
      pipeRiskChoice({
        snapshot: () => ({ id: 's1' }),
        openTab: () => undefined,
        world: resource({ loader: () => Promise.resolve(world) }),
        buildingName: (className) => className,
        kept: (risks) => risks.filter((kept) => kept.kind === 'pumpWithoutPower'),
      }),
    );
    await TestBed.inject(ApplicationRef).whenStable();

    expect(pieces(choice.listing().listed)).toEqual(['pump-1']);
  });

  it('names a piece by the building the world map says it is, and any other building by the given name', async () => {
    const { choice } = await aSettledChoice();

    expect(choice.names().piece('pump-1')).toBe('named Build_PipelinePump_C');
    expect(choice.names().piece('unknown')).toBe('unknown');
    expect(choice.names().building('Build_Blender_C')).toBe('named Build_Blender_C');
  });

  it('names a piece by the class in its id while the world map is still loading', () => {
    const names = designRiskNames(undefined, (className) => `named ${className}`);

    expect(names.piece('Persistent_Level:PersistentLevel.Build_IndustrialTank_C_2146813668')).toBe(
      'named Build_IndustrialTank_C',
    );
  });

  describe('the picked risk', () => {
    it('says what it is, where and with which machines, and opens the area around it in 3D with it chosen', async () => {
      const { choice, settled } = await aSettledChoice();

      choice.picked.set(choice.listing().listed[0]);
      await settled();

      expect(choice.details()).toEqual({
        order: '',
        title: 'A pump without power',
        summary: '',
        place: 'named Build_PipelinePump_C',
        about: 'named Build_Blender_C ×2, named Build_WaterPump_C',
        numbers: ['3 pipes only unpowered pumps lift'],
      });
      expect(choice.in3d()).toEqual({
        route: ['/snapshots', 's1', 'area'],
        query: {
          x0: '-3000',
          y0: '4000',
          x1: '3000',
          y1: '10000',
          pipeDesign: 'pumpWithoutPower',
          piece: 'pump-1',
        },
      });
    });

    it('is lit while the Pipe design tab is open', async () => {
      const { choice, settled, openTab } = await aSettledChoice();
      const risk = choice.listing().listed[0];
      choice.picked.set(risk);
      await settled();
      expect(choice.lit()).toBeNull();

      openTab.set('pipe-design');
      expect(choice.lit()).toEqual({ tab: 'pipe-design', risk, place: risk });
    });

    it('is nothing until a risk is picked', async () => {
      const { choice } = await aSettledChoice();

      expect(choice.picked()).toBeNull();
      expect(choice.details()).toBeNull();
    });

    it('is let go of once the list no longer holds it', async () => {
      const { choice, settled } = await aSettledChoice();
      choice.showUnused.set(true);
      await settled();
      choice.picked.set(choice.listing().listed.find((listed) => listed.unconnected)!);
      await settled();

      choice.showUnused.set(false);
      await settled();

      expect(choice.picked()).toBeNull();
      expect(choice.details()).toBeNull();
    });

    it('is the risk a link names once the risks are worked out, showing the unconnected ones for it', async () => {
      let answer: (answered: Answer) => void = () => undefined;
      const { choice, settled } = aChoice(new Promise((resolve) => (answer = resolve)));

      choice.choose({ kind: 'pumpWithoutPower', sitsAt: 'pump-2' });
      answer({ status: 200, body: designRisks });
      await settled();

      expect(choice.picked()?.piece).toBe('pump-2');
      expect(choice.showUnused()).toBe(true);
    });

    it('is chosen by a link only once, so a later listing leaves the pick as the player set it', async () => {
      const { choice, settled } = await aSettledChoice();

      choice.choose({ kind: 'pumpThatLiftsNothing', sitsAt: 'pump-3' });
      await settled();
      choice.picked.set(null);
      choice.showUnused.set(true);
      await settled();

      expect(choice.picked()).toBeNull();
    });
  });
});

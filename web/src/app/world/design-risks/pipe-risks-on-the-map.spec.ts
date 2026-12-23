import { ApplicationRef, resource, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { Api } from '../../api/api';
import { getDesignRisks } from '../../api/fn/world/get-design-risks';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { removeMapWorkingAroundLeafletZoomTimer } from '../map/leaflet-zoom-timer-workaround';
import { pipeRisksOnTheMap } from './pipe-risks-on-the-map';

const maps: L.Map[] = [];

afterEach(() => {
  vi.useRealTimers();
  for (const map of maps.splice(0)) {
    const container = map.getContainer();
    removeMapWorkingAroundLeafletZoomTimer(map);
    container.remove();
  }
});

function mapOnPage(): L.Map {
  const container = document.createElement('div');
  document.body.append(container);
  const map = L.map(container, { crs: L.CRS.Simple }).setView([0, 0], 0);
  maps.push(map);
  return map;
}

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
    risk({
      kind: 'secondaryOutputNotAtTheBottom',
      piece: 'pipe-1',
      position: { x: 45, y: 0, z: 0 },
      placement: 'comesLast',
    }),
    risk({ kind: 'pumpThatLiftsNothing', piece: 'pump-3', position: { x: 30, y: 0, z: 0 } }),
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
    {
      kind: 'secondaryOutputNotAtTheBottom',
      title: 'A secondary output not at the bottom',
      summary: '',
      pages: 'p. 16',
      count: 1,
      checked: true,
      notCheckedBecause: null,
    },
    {
      kind: 'pumpThatLiftsNothing',
      title: 'A pump that lifts nothing',
      summary: '',
      pages: 'p. 7',
      count: 1,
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

function placedOnAMap(answers: Answer[] = [{ status: 200, body: designRisks }]) {
  const api = {
    invoke$Response: vi.fn(() =>
      Promise.resolve(answers.length > 1 ? answers.shift() : answers[0]),
    ),
  };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const params = signal<{ id: string } | undefined>({ id: 's1' });
  const openTab = signal<string | undefined>(undefined);
  const worldMapLoader = vi.fn(() => Promise.resolve<WorldMapResponse>(world));
  const onTheMap = TestBed.runInInjectionContext(() => {
    const worldMap = resource({ loader: worldMapLoader });
    return pipeRisksOnTheMap(params, openTab, worldMap, (className) => `named ${className}`);
  });
  const map = mapOnPage();
  onTheMap.attach(map);
  const settled = () => TestBed.inject(ApplicationRef).whenStable();
  const element = map.getContainer();
  const markers = () => [
    ...element.querySelectorAll<HTMLElement>('.leaflet-marker-pane .design-risk'),
  ];
  return { onTheMap, map, element, markers, params, openTab, api, settled, worldMapLoader };
}

async function onAMap() {
  const placed = placedOnAMap();
  await placed.settled();
  return placed;
}

describe('the pipe risks on the map (BR-A24)', () => {
  it('asks for the design risks of the snapshot, and again for another snapshot', async () => {
    const { api, params, settled } = await onAMap();

    expect(api.invoke$Response).toHaveBeenCalledWith(getDesignRisks, { id: 's1' });
    params.set({ id: 's2' });
    await settled();

    expect(api.invoke$Response).toHaveBeenCalledWith(getDesignRisks, { id: 's2' });
  });

  it('loads the world map again once the risks are worked out, so the map gains the head lifts', async () => {
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    const { onTheMap, settled, worldMapLoader } = placedOnAMap([
      { status: 202, body: undefined },
      { status: 200, body: designRisks },
    ]);
    await vi.advanceTimersByTimeAsync(0);
    expect(worldMapLoader).toHaveBeenCalledTimes(1);

    await vi.advanceTimersByTimeAsync(2000);
    await settled();

    expect(onTheMap.listing().listed).toHaveLength(3);
    expect(worldMapLoader).toHaveBeenCalledTimes(2);
  });

  it('leaves the world map as loaded when the risks were already worked out', async () => {
    const { worldMapLoader } = await onAMap();

    expect(worldMapLoader).toHaveBeenCalledTimes(1);
  });

  it('lists the risks of connected networks, and counts the unconnected ones', async () => {
    const { onTheMap } = await onAMap();

    expect(onTheMap.listing().listed.map((listed) => listed.piece)).toEqual([
      'pump-1',
      'pipe-1',
      'pump-3',
    ]);
    expect(onTheMap.listing().unconnected).toBe(1);
  });

  it('lists the unconnected risks too once they are shown', async () => {
    const { onTheMap, settled } = await onAMap();

    onTheMap.showUnconnected.set(true);
    await settled();

    expect(onTheMap.listing().listed).toHaveLength(4);
  });

  it('names a piece by the building the world map says it is, and any other building by the given name', async () => {
    const { onTheMap } = await onAMap();

    expect(onTheMap.names().piece('pump-1')).toBe('named Build_PipelinePump_C');
    expect(onTheMap.names().piece('unknown')).toBe('unknown');
    expect(onTheMap.names().building('Build_Blender_C')).toBe('named Build_Blender_C');
  });

  it('puts one marker per listed risk on the map only while the Pipe design tab is open', async () => {
    const { markers, openTab, settled } = await onAMap();
    expect(markers()).toEqual([]);

    openTab.set('pipe-design');
    await settled();
    expect(markers()).toHaveLength(3);

    openTab.set('info');
    await settled();
    expect(markers()).toEqual([]);
  });

  it("colours each marker in its kind's colour", async () => {
    const { markers, openTab, settled } = await onAMap();

    openTab.set('pipe-design');
    await settled();

    const colours = markers().map(
      (marker) => marker.querySelector<HTMLElement>('span')?.style.backgroundColor,
    );
    expect(colours[0]).not.toBe('');
    expect(colours[0]).not.toBe(colours[1]);
    expect(colours[2]).toBe('rgb(144, 164, 174)');
  });

  it("nudges each marker by its kind's own offset, so two risks on one pipe sit side by side", async () => {
    const { markers, openTab, settled } = await onAMap();

    openTab.set('pipe-design');
    await settled();

    const [pump, output] = markers().map(
      (marker) => `${marker.style.marginLeft} ${marker.style.marginTop}`,
    );
    expect(pump).not.toBe(output);
  });

  it("puts an unconnected network's risks on the map once they are shown", async () => {
    const { onTheMap, markers, openTab, settled } = await onAMap();
    openTab.set('pipe-design');

    onTheMap.showUnconnected.set(true);
    await settled();

    expect(markers()).toHaveLength(4);
  });

  it('takes a kind off the map when it is unticked, and brings it back when ticked', async () => {
    const { onTheMap, markers, openTab, settled } = await onAMap();
    openTab.set('pipe-design');

    onTheMap.unticked.set(new Set(['pumpThatLiftsNothing']));
    await settled();
    expect(markers()).toHaveLength(2);

    onTheMap.unticked.set(new Set());
    await settled();
    expect(markers()).toHaveLength(3);
  });

  it('opens a popup with the kind, the piece, the machines and the numbers with their units', async () => {
    const { element, markers, openTab, settled } = await onAMap();
    openTab.set('pipe-design');
    await settled();

    markers()[0].click();
    await settled();

    const popup = element.querySelector('.leaflet-popup-content')?.textContent;
    expect(popup).toContain('A pump without power');
    expect(popup).toContain('named Build_PipelinePump_C');
    expect(popup).toContain('named Build_Blender_C ×2, named Build_WaterPump_C');
    expect(popup).toContain('3 pipes only unpowered pumps lift');
  });
  describe('the chosen risk', () => {
    it('says what it is, where and with which machines, and opens the area around it in 3D with it chosen', async () => {
      const { onTheMap, settled } = await onAMap();

      onTheMap.chosen.set(onTheMap.listing().listed[0]);
      await settled();

      expect(onTheMap.chosenRisk()).toEqual({
        title: 'A pump without power',
        piece: 'named Build_PipelinePump_C',
        machines: 'named Build_Blender_C ×2, named Build_WaterPump_C',
        numbers: ['3 pipes only unpowered pumps lift'],
        seeIn3d: {
          route: ['/snapshots', 's1', 'area'],
          query: {
            x0: '-3000',
            y0: '4000',
            x1: '3000',
            y1: '10000',
            pipeDesign: 'pumpWithoutPower',
            piece: 'pump-1',
          },
        },
      });
    });

    it('is nothing until a risk is chosen', async () => {
      const { onTheMap } = await onAMap();

      expect(onTheMap.chosenRisk()).toBeNull();
    });

    it('is let go of once the list no longer holds it', async () => {
      const { onTheMap, settled } = await onAMap();
      onTheMap.showUnconnected.set(true);
      await settled();
      onTheMap.chosen.set(onTheMap.listing().listed.find((listed) => listed.unconnected)!);
      await settled();

      onTheMap.showUnconnected.set(false);
      await settled();

      expect(onTheMap.chosen()).toBeNull();
      expect(onTheMap.chosenRisk()).toBeNull();
    });
  });
});

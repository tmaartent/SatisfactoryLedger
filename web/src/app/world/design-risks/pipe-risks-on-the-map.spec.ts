import { HttpErrorResponse } from '@angular/common/http';
import { ApplicationRef, resource, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { Api } from '../../api/api';
import { getDesignRisks } from '../../api/fn/world/get-design-risks';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { removeMapWorkingAroundLeafletAnimations } from '../map/leaflet-animations-workaround';
import { everythingFromAbove } from '../shown/what-is-shown';
import { pipeRisksOnTheMap } from './pipe-risks-on-the-map';

const maps: L.Map[] = [];

afterEach(() => {
  vi.useRealTimers();
  for (const map of maps.splice(0)) {
    const container = map.getContainer();
    removeMapWorkingAroundLeafletAnimations(map);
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
      unused: true,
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
      source: 'Pipeline Manual, p. 5',
      sourceUrl: 'https://example.test/Pipeline_Manual.pdf',
      order: 'stopsTheFlow',
      count: 2,
      notCheckedBecause: null,
    },
    {
      kind: 'secondaryOutputNotAtTheBottom',
      title: 'A secondary output not at the bottom',
      summary: '',
      source: 'Pipeline Manual, p. 16',
      sourceUrl: 'https://example.test/Pipeline_Manual.pdf',
      order: 'canStopAMachineLater',
      count: 1,
      notCheckedBecause: null,
    },
    {
      kind: 'pumpThatLiftsNothing',
      title: 'A pump that lifts nothing',
      summary: '',
      source: 'Pipeline Manual, p. 7',
      sourceUrl: 'https://example.test/Pipeline_Manual.pdf',
      order: 'needless',
      count: 1,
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
  logistics: [],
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
  const shown = signal(everythingFromAbove);
  const worldMapLoader = vi.fn(() => Promise.resolve<WorldMapResponse>(world));
  const onTheMap = TestBed.runInInjectionContext(() => {
    const worldMap = resource({ loader: worldMapLoader });
    return pipeRisksOnTheMap(params, openTab, worldMap, (className) => `named ${className}`, shown);
  });
  const map = mapOnPage();
  onTheMap.attach(map);
  const settled = () => TestBed.inject(ApplicationRef).whenStable();
  const element = map.getContainer();
  const markers = () => [
    ...element.querySelectorAll<HTMLElement>('.leaflet-marker-pane .design-risk'),
  ];
  return { onTheMap, map, element, markers, params, openTab, api, settled, worldMapLoader, shown };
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

    expect(onTheMap.choice.shown()).toHaveLength(3);
    expect(worldMapLoader).toHaveBeenCalledTimes(2);
  });

  it('loads the world map again too when the first request for the risks failed', async () => {
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    const { onTheMap, api, settled, worldMapLoader } = placedOnAMap();
    api.invoke$Response.mockRejectedValueOnce(new HttpErrorResponse({ status: 503 }));
    await vi.advanceTimersByTimeAsync(0);
    expect(onTheMap.choice.failed()).toContain('503');

    await vi.advanceTimersByTimeAsync(2000);
    await settled();

    expect(onTheMap.choice.shown()).toHaveLength(3);
    expect(worldMapLoader).toHaveBeenCalledTimes(2);
  });

  it('leaves the world map as loaded when the risks were already worked out', async () => {
    const { worldMapLoader } = await onAMap();

    expect(worldMapLoader).toHaveBeenCalledTimes(1);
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

  it('marks no risk on a hidden floor of a factory, by the piece and its height (BR-W16)', async () => {
    const { markers, openTab, settled, shown } = await onAMap();
    openTab.set('pipe-design');

    shown.set({
      ...everythingFromAbove,
      building: ({ id, position }) => id !== 'pump-1' || position.y !== 7000,
    });
    await settled();

    expect(markers()).toHaveLength(2);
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

    onTheMap.choice.showUnused.set(true);
    await settled();

    expect(markers()).toHaveLength(4);
  });

  it('takes a kind off the map when it is unticked, and brings it back when ticked', async () => {
    const { onTheMap, markers, openTab, settled } = await onAMap();
    openTab.set('pipe-design');

    onTheMap.choice.unticked.set(new Set(['pumpThatLiftsNothing']));
    await settled();
    expect(markers()).toHaveLength(2);

    onTheMap.choice.unticked.set(new Set());
    await settled();
    expect(markers()).toHaveLength(3);
  });

  it('says where the piece of a risk lies on the map, and nothing of another piece', async () => {
    const { onTheMap } = await onAMap();

    expect(onTheMap.placeOf('pipe-1')).toEqual([-0, 45]);
    expect(onTheMap.placeOf('smelter-1')).toBeNull();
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

  it("says in the popup how a secondary output comes in behind the piece's name, as the card does", async () => {
    const { onTheMap, element, markers, openTab, settled } = await onAMap();
    openTab.set('pipe-design');
    await settled();
    const { family, drawn } = onTheMap.choice;
    const output = drawn().find(({ placement }) => placement !== null)!;

    markers()
      .find(({ title }) => title === 'A secondary output not at the bottom')!
      .click();
    await settled();

    const popup = element.querySelector('.leaflet-popup-content')?.textContent;
    expect(family.placeOf(output)).toMatch(/: comes last$/);
    expect(popup).toContain(family.placeOf(output));
  });
});

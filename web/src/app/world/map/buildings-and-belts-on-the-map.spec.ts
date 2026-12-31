import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import * as L from 'leaflet';

import { MapConveyor } from '../../api/models/map-conveyor';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { CatalogNames } from '../../shared/catalog-names';
import { BuildableFacts, buildableText } from '../buildable-text';
import { HeldBackMachine } from '../explain/explainer';
import { TracedFactory, outlineColours } from '../area/factory-outlines';
import { Highlight, buildingsAndBeltsOnTheMap } from './buildings-and-belts-on-the-map';
import { Layer, Strength } from './layers-by-tab';
import { removeMapWorkingAroundLeafletAnimations } from './leaflet-animations-workaround';
import { everythingFromAbove } from '../shown/what-is-shown';
import { purityColours, statusColours } from '../piece-colour';

const maps: L.Map[] = [];

afterEach(() => {
  vi.unstubAllGlobals();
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

const names = {
  icon: () => null,
  item: (item: string) => item,
  building: (className: string) => className,
  recipe: (recipe: string) => recipe,
};

const building = (id: string, x: number) => ({
  id,
  className: id,
  position: { x: x * 100, y: 0, z: 0 },
  yaw: 0,
});
const other = (id: string, x: number, isGenerator = false) => ({
  ...building(id, x),
  contents: null,
  isGenerator,
});
const conveyor = (id: string, x: number, facts: Partial<MapConveyor> = {}): MapConveyor => ({
  id,
  className: id,
  kind: 'belt',
  contents: null,
  looseEnds: 0,
  headLift: null,
  curve: [x, x + 10].map((at) => ({
    location: { x: at * 100, y: 0, z: 0 },
    arriveTangent: { x: 1000, y: 0, z: 0 },
    leaveTangent: { x: 1000, y: 0, z: 0 },
  })),
  ...facts,
});
const platform = { ...other('platform', 90), className: 'Build_TrainDockingStation_C' };
const fluidPlatform = {
  ...other('fluid platform', 100),
  className: 'Build_TrainDockingStationLiquid_C',
};

const world: WorldMapResponse = {
  machines: [
    { ...building('smelter', 0), recipe: 'Iron Ingot', inputContents: null, outputContents: null },
    {
      ...building('constructor', 10),
      recipe: 'Iron Plate',
      inputContents: null,
      outputContents: null,
    },
  ],
  providers: [
    { ...building('miner', 20), node: 'a node', resource: 'Iron Ore', purity: 'pure' },
    { ...building('drone port', 30), node: null, resource: null, purity: null },
  ],
  logistics: [other('splitter', 40), other('shared splitter', 70)],
  consumers: [other('sink', 50), other('generator', 60, true), platform, fluidPlatform],
  footprints: [],
  rails: { tracks: [], signals: [], stations: [], bufferStops: [] },
  vehiclePaths: [],
  truckStations: [],
  vehicles: [],
  holdsSavedPlaces: true,
  conveyors: [
    conveyor('loose belt', 200, { looseEnds: 1 }),
    conveyor('full belt', 220),
    conveyor('belt', 240),
    conveyor('pipe', 260, { kind: 'pipe' }),
    conveyor('short pipe', 280, {
      kind: 'pipe',
      headLift: { status: 'shortOfHeadLift', metres: 4.3 },
    }),
  ],
};

const found = {
  recipe: null,
  limitingItem: null,
  utilisation: 0.5,
  starvedOf: {},
  blockedOn: {},
  position: null,
  approximate: false,
};
const analysis: NonNullable<BuildableFacts['analysis']> = {
  machines: [{ ...found, id: 'smelter', className: 'smelter', limit: 'starved' }],
  generators: [
    {
      ...found,
      id: 'generator',
      className: 'generator',
      fuel: 'Coal',
      limit: 'starved',
      limitingItem: 'Coal',
    },
  ],
  bottlenecks: [
    {
      id: 'full belt',
      className: 'full belt',
      flow: 60,
      capacity: 60,
      offeredMore: 15,
      position: null,
      approximate: false,
    },
  ],
  pipeFlows: [],
  dronePorts: [],
  truckStations: [],
};

const ironHub: TracedFactory = {
  factoryId: 'iron',
  name: 'Iron Hub',
  machines: [
    { id: 'smelter', owner: 'iron' },
    { id: 'sink', owner: 'iron' },
  ],
};
const highlightedIronHub = {
  of: 'factory',
  factoryId: 'iron',
  pieces: new Set(['smelter', 'sink']),
  own: new Set(['smelter', 'sink', 'splitter']),
} satisfies Highlight;

const onScreen = (touch: boolean) =>
  vi.stubGlobal(
    'matchMedia',
    vi.fn((query: string) => ({
      matches: touch && query === '(hover: none)',
      media: query,
      addListener: () => undefined,
      removeListener: () => undefined,
    })),
  );

function onAMap(factories: readonly TracedFactory[] = []) {
  TestBed.configureTestingModule({
    providers: [provideRouter([]), { provide: CatalogNames, useValue: names }],
  });
  const loadedWorld = signal<WorldMapResponse | undefined>(world);
  const found = signal<BuildableFacts['analysis']>(analysis);
  const highlight = signal<Highlight | null>(null);
  const shown = signal(everythingFromAbove);
  const platformsAreOnTheRailLayer = signal(false);
  const strengths = signal<Partial<Record<Layer, Strength>>>({});
  const keepsTheLogisticsOfTheFactory = signal(false);
  const explained: HeldBackMachine[] = [];
  const opened: string[] = [];
  const buildings = TestBed.runInInjectionContext(() =>
    buildingsAndBeltsOnTheMap({
      snapshot: () => ({ id: 's1' }),
      world: loadedWorld,
      says: computed(() =>
        buildableText({ analysis: found(), truckStations: [], factories }, names),
      ),
      highlight,
      shown,
      strength: (of) => strengths()[of] ?? 'shown',
      keepsTheLogisticsOfTheFactory,
      platformsAreOnTheRailLayer,
      explainable: ({ limit }) => limit === 'starved',
      explain: (machine) => explained.push(machine),
      highlightFactory: (factoryId) => highlight.set({ ...highlightedIronHub, factoryId }),
      openFactory: (factoryId) => opened.push(factoryId),
    }),
  );
  const map = mapOnPage();
  buildings.attach(map);
  TestBed.tick();
  const container = map.getContainer();

  const shapeOf = (id: string): L.Path => {
    const place = buildings.placeOf(id);
    const shapes: L.Path[] = [];
    map.eachLayer((layer) => {
      const isThere =
        layer instanceof L.CircleMarker
          ? layer.options.interactive !== false && layer.getLatLng().equals(place ?? [NaN, NaN])
          : layer instanceof L.Polyline && layer.getBounds().contains(place ?? [NaN, NaN]);
      if (isThere && layer instanceof L.Path) shapes.push(layer);
    });
    if (shapes.length !== 1) throw new Error(`${id} is drawn ${shapes.length} times`);
    return shapes[0];
  };
  const pathOf = (className: string) => {
    const paths: string[] = [];
    map.eachLayer((layer) => {
      if (layer instanceof L.Polyline && `${layer.getTooltip()?.getContent()}`.includes(className))
        paths.push(JSON.stringify(layer.getLatLngs()));
    });
    return paths;
  };
  const look = (id: string) => {
    const drawn = shapeOf(id).getElement();
    const attribute = (name: string) => drawn?.getAttribute(name);
    return {
      outline: attribute('stroke'),
      weight: Number(attribute('stroke-width')),
      opacity: Number(attribute('stroke-opacity')),
      fill: attribute('fill'),
      fillOpacity: Number(attribute('fill-opacity')),
    };
  };
  const send = (id: string, type: string) =>
    shapeOf(id)
      .getElement()!
      .dispatchEvent(new MouseEvent(type, { bubbles: true }));
  const click = (id: string) => {
    send(id, 'click');
    TestBed.tick();
  };
  const clickBesideThem = () => {
    container.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    TestBed.tick();
  };
  const tooltips = () =>
    [...container.querySelectorAll<HTMLElement>('.leaflet-tooltip')].filter(
      (tooltip) => tooltip.style.opacity !== '0',
    );
  const popup = () => container.querySelector('.leaflet-popup-content');
  const rings = () => container.querySelectorAll('path[stroke="#ffeb3b"]');
  return {
    buildings,
    loadedWorld,
    analysis: found,
    highlight,
    shown,
    shapeOf,
    isDrawn: (id: string) => {
      try {
        return shapeOf(id) !== null;
      } catch {
        return false;
      }
    },
    pathOf,
    platformsAreOnTheRailLayer,
    strengths,
    keepsTheLogisticsOfTheFactory,
    explained,
    opened,
    look,
    hover: (id: string) => send(id, 'mouseover'),
    tooltipOf: (id: string) => String(shapeOf(id).getTooltip()?.getContent() ?? ''),
    tooltips,
    click,
    clickBesideThem,
    popup,
    rings,
  };
}

describe('the buildings and belts on the map', () => {
  describe('their colours', () => {
    it('fills a machine with the colour of its status, grey-blue while it is not analysed', () => {
      const { look } = onAMap();

      expect(look('smelter').fill).toBe(statusColours.starved);
      expect(look('constructor').fill).toBe(statusColours.unknown);
    });

    it("outlines a factory's buildings in the factory's colour", () => {
      const { look } = onAMap([ironHub]);

      expect(look('smelter')).toMatchObject({
        outline: outlineColours[0],
        fill: statusColours.starved,
      });
      expect(look('constructor').outline).toBe(statusColours.unknown);
    });

    it("outlines a miner in its node's purity, and any other provider blue", () => {
      const { look } = onAMap();

      expect(look('miner').outline).toBe(purityColours['pure']);
      expect(look('drone port').outline).toBe('#42a5f5');
    });

    it('draws a splitter grey-blue, a consumer purple and a generator in the colour of its status (BR-W8)', () => {
      const { look } = onAMap();

      expect(['splitter', 'sink', 'generator'].map((id) => look(id).outline)).toEqual([
        '#78909c',
        '#ab47bc',
        statusColours.starved,
      ]);
    });

    const lineOf = ({
      outline,
      weight,
      opacity,
    }: ReturnType<ReturnType<typeof onAMap>['look']>) => [outline, weight, opacity];

    it('draws a bottleneck, and a pipe short of head lift, thicker and in a colour of their own', () => {
      const { look } = onAMap();

      expect(['belt', 'pipe', 'full belt', 'short pipe'].map((id) => lineOf(look(id)))).toEqual([
        ['#90a4ae', 1.5, 0.6],
        ['#4dd0e1', 2.5, 0.6],
        ['#ef5350', 4, 1],
        ['#ffa726', 3.5, 1],
      ]);
    });

    it('draws a belt with a loose end as a bottleneck', () => {
      const { look } = onAMap();

      expect(lineOf(look('loose belt'))).toEqual(lineOf(look('full belt')));
    });
  });

  describe('a highlight', () => {
    it('fades every building outside it, and none once it is let go', () => {
      const { look, highlight } = onAMap();

      highlight.set(highlightedIronHub);
      TestBed.tick();
      expect(look('smelter')).toMatchObject({ weight: 3.5, opacity: 1, fillOpacity: 0.75 });
      expect(look('constructor')).toMatchObject({ weight: 1, opacity: 0.15, fillOpacity: 0.15 });

      highlight.set(null);
      TestBed.tick();
      expect(look('constructor')).toMatchObject({ opacity: 1, fillOpacity: 0.75 });
    });

    it.each([
      ['a splitter grey-blue', 'splitter', '#78909c'],
      ['a consumer purple', 'sink', '#ab47bc'],
      ["a generator in its status's colour", 'generator', statusColours.starved],
    ])('keeps %s while it fades', (_, id, colour) => {
      const { look, highlight } = onAMap();

      highlight.set({
        of: 'factory',
        factoryId: 'empty',
        pieces: new Set(),
        own: new Set(),
      });
      TestBed.tick();

      expect(look(id)).toMatchObject({ outline: colour, fill: colour, fillOpacity: 0.15 });
    });

    it("lights a factory's own splitters with its machines and keeps a shared one faded, without moving the map to them (BR-W3)", () => {
      const { buildings, look, highlight } = onAMap();

      highlight.set(highlightedIronHub);
      TestBed.tick();

      expect(look('splitter')).toMatchObject({ weight: 3.5, opacity: 1, fillOpacity: 0.75 });
      expect(look('shared splitter')).toMatchObject({ opacity: 0.15, fillOpacity: 0.15 });
      const { bounds } = buildings.highlighted()!;
      expect([bounds.getWest(), bounds.getEast()]).toEqual([0, 50]);
    });

    it('fades a splitter while a status is highlighted', () => {
      const { look, highlight } = onAMap();

      highlight.set({ of: 'status', pieces: new Set(['smelter']) });
      TestBed.tick();

      expect(look('splitter')).toMatchObject({ opacity: 0.15, fillOpacity: 0.15 });
    });

    it('asks the map to show the buildings and belts in it, and nothing without one', () => {
      const { buildings, highlight } = onAMap();
      expect(buildings.highlighted()).toBeNull();

      highlight.set({ of: 'status', pieces: new Set(['constructor', 'full belt']) });

      const { bounds, margin, maxZoom } = buildings.highlighted()!;
      expect([bounds.getWest(), bounds.getEast(), margin, maxZoom]).toEqual([10, 225, 48, 1]);
    });

    it('rings what has the shown status, and nothing of a factory', () => {
      const { highlight, rings } = onAMap();

      highlight.set({ of: 'status', pieces: new Set(['smelter', 'full belt']) });
      TestBed.tick();
      expect(rings()).toHaveLength(2);

      highlight.set(highlightedIronHub);
      TestBed.tick();
      expect(rings()).toHaveLength(0);
    });
  });

  describe('a tooltip', () => {
    it('says what a machine makes and how it runs', () => {
      const { tooltipOf } = onAMap();

      expect(tooltipOf('smelter')).toContain('<b>smelter</b> · Iron Ingot<br>Starved · 50%');
    });

    it('says what a generator burns and how it runs (BR-A15)', () => {
      const { tooltipOf } = onAMap();

      expect(tooltipOf('generator')).toContain('Burns Coal · Starved · 50%');
    });

    it('names a splitter, a consumer and a miner with its ore', () => {
      const { tooltipOf } = onAMap();

      expect(tooltipOf('splitter')).toContain('<b>splitter</b>');
      expect(tooltipOf('sink')).toContain('<b>sink</b>');
      expect(tooltipOf('miner')).toContain('<b>miner</b> · Iron Ore · pure');
    });

    it('stays open where it was when the analysis draws its building again', () => {
      const { hover, tooltips, analysis: found } = onAMap();
      found.set(undefined);
      TestBed.tick();
      hover('smelter');
      expect(tooltips().map(({ textContent }) => textContent)).toEqual([
        expect.stringContaining('Not analysed yet'),
      ]);

      found.set(analysis);
      TestBed.tick();

      expect(tooltips().map(({ textContent }) => textContent)).toEqual([
        expect.stringContaining('Starved · 50%'),
      ]);
    });

    it('leaves a freight or fluid platform to the rail layer while that shows it', () => {
      const { tooltipOf, platformsAreOnTheRailLayer } = onAMap();
      expect(tooltipOf('platform')).toContain('Build_TrainDockingStation_C');

      platformsAreOnTheRailLayer.set(true);
      TestBed.tick();
      expect(['platform', 'fluid platform', 'sink'].map((id) => tooltipOf(id) === '')).toEqual([
        true,
        true,
        false,
      ]);

      platformsAreOnTheRailLayer.set(false);
      TestBed.tick();
      expect(tooltipOf('platform')).toContain('Build_TrainDockingStation_C');
    });

    it('stays open on a platform when the analysis draws the buildings again', () => {
      const { hover, tooltips, analysis: found } = onAMap();
      hover('platform');
      expect(tooltips()).toHaveLength(1);

      found.set({ ...analysis });
      TestBed.tick();

      expect(tooltips().map(({ textContent }) => textContent)).toEqual([
        expect.stringContaining('Build_TrainDockingStation_C'),
      ]);
    });

    it('opens on a piece asked for, at the place it is given', () => {
      const { buildings, tooltips } = onAMap();

      buildings.openTooltip('splitter', buildings.placeOf('splitter')!);

      expect(tooltips().map(({ textContent }) => textContent)).toEqual([
        expect.stringContaining('splitter'),
      ]);
    });
  });

  it('says where a building or a belt lies, and nothing of an unknown piece or before the world is in', () => {
    const { buildings, loadedWorld } = onAMap();

    expect(buildings.placeOf('constructor')).toEqual([-0, 10]);
    expect(buildings.placeOf('belt')).toEqual([-0, 245]);
    expect(buildings.placeOf('gone')).toBeNull();

    loadedWorld.set(undefined);
    expect(buildings.placeOf('belt')).toBeNull();
  });

  describe('a click on a building', () => {
    it("opens its factory's page at the first click with a mouse", () => {
      onScreen(false);
      const { click, opened, highlight, tooltipOf } = onAMap([ironHub]);
      expect(tooltipOf('smelter')).toContain('Factory <b>Iron Hub</b> · click to open');

      click('smelter');

      expect(opened).toEqual(['iron']);
      expect(highlight()).toBeNull();
    });

    it('highlights its factory and says what it is at the first tap, and opens the factory at the second', () => {
      onScreen(true);
      const { click, opened, highlight, tooltips } = onAMap([ironHub]);

      click('smelter');
      expect(opened).toEqual([]);
      expect(highlight()).toEqual(highlightedIronHub);
      expect(tooltips().map(({ textContent }) => textContent)).toEqual([
        expect.stringContaining('Factory Iron Hub · tap again to open'),
      ]);

      click('smelter');
      expect(opened).toEqual(['iron']);
    });

    it('opens the factory at a tap on the label the first tap showed', () => {
      onScreen(true);
      const { click, opened, tooltips } = onAMap([ironHub]);

      click('smelter');
      tooltips()[0].click();

      expect(opened).toEqual(['iron']);
    });

    it('takes a tap on another building of the factory for a first one', () => {
      onScreen(true);
      const { click, opened, tooltips } = onAMap([ironHub]);

      click('smelter');
      click('sink');

      expect(opened).toEqual([]);
      expect(tooltips().map(({ textContent }) => textContent)).toEqual([
        expect.stringContaining('sink'),
      ]);
    });

    it('takes a tap for a first one again once its factory is no longer highlighted', () => {
      onScreen(true);
      const { click, opened, highlight } = onAMap([ironHub]);
      click('smelter');

      highlight.set(null);
      TestBed.tick();
      click('smelter');

      expect(opened).toEqual([]);
      expect(highlight()).toEqual(highlightedIronHub);
    });

    it('lets go of the tapped building on a tap beside the buildings, so its label stays away', () => {
      onScreen(true);
      const { click, clickBesideThem, highlight, tooltips } = onAMap([ironHub]);
      click('smelter');

      clickBesideThem();
      highlight.set(null);
      TestBed.tick();

      expect(tooltips()).toEqual([]);
    });

    it('explains a held-back machine of no factory, and says so in its tooltip (BR-A11)', () => {
      const { click, explained, tooltipOf } = onAMap();
      expect(tooltipOf('smelter')).toContain('Click to explain why');
      expect(tooltipOf('constructor')).not.toContain('Click to explain why');

      click('smelter');
      click('constructor');

      expect(explained).toEqual([{ className: 'smelter', recipe: 'Iron Ingot', limit: 'starved' }]);
    });

    it('opens the factory of a held-back machine rather than explaining it', () => {
      const { click, explained, opened, tooltipOf } = onAMap([ironHub]);
      expect(tooltipOf('smelter')).not.toContain('Click to explain why');

      click('smelter');

      expect([opened, explained]).toEqual([['iron'], []]);
    });
  });

  describe('as strong as the open tab shows them', () => {
    const withLogisticsOfEachKind: WorldMapResponse = {
      ...world,
      logistics: [
        { ...other('merger', 40), className: 'Build_ConveyorAttachmentMerger_C' },
        { ...other('pump', 70), className: 'Build_PipelinePump_C' },
        { ...other('valve', 300), className: 'Build_Valve_C' },
        { ...other('storage', 320), className: 'Build_StorageContainerMk1_C' },
        { ...other('tank', 340), className: 'Build_PipeStorageTank_C' },
      ],
    };
    const ofBelts = ['belt', 'full belt', 'merger'];
    const ofPipes = ['pipe', 'short pipe', 'pump', 'valve'];
    const buildings = ['smelter', 'miner', 'sink', 'storage', 'tank'];
    const all = [...ofBelts, ...ofPipes, ...buildings];
    const onAMapWithThem = (factories: readonly TracedFactory[] = []) => {
      const shown = onAMap(factories);
      const set = (strengths: Partial<Record<Layer, Strength>>) => {
        shown.strengths.set(strengths);
        TestBed.tick();
      };
      shown.loadedWorld.set(withLogisticsOfEachKind);
      TestBed.tick();
      return { ...shown, set };
    };

    it('hides belts with their mergers, pipes with their pumps and valves, and the buildings, each apart', () => {
      const { set, isDrawn } = onAMapWithThem();
      expect(all.filter(isDrawn)).toEqual(all);

      set({ belts: 'hidden', pipes: 'hidden' });
      expect(all.filter(isDrawn)).toEqual(buildings);

      set({ belts: 'hidden', buildings: 'hidden' });
      expect(all.filter(isDrawn)).toEqual(ofPipes);

      set({});
      expect(all.filter(isDrawn)).toEqual(all);
    });

    it('fades belts and pipes with what stands on them, never a building, and gives them their look back', () => {
      const { set, look } = onAMapWithThem();
      const before = all.map(look);

      set({ belts: 'faded', pipes: 'faded' });
      expect([...ofBelts, ...ofPipes].map((id) => look(id).opacity)).toEqual(
        [...ofBelts, ...ofPipes].map(() => 0.15),
      );
      expect(look('pump').fillOpacity).toBe(0.15);
      expect(buildings.map(look)).toEqual(before.slice(-buildings.length));

      set({});
      expect(all.map(look)).toEqual(before);
    });

    it('keeps belts faded, and hidden ones off the map, when they are drawn anew', () => {
      const { set, look, isDrawn, analysis: found } = onAMapWithThem();
      set({ belts: 'faded', pipes: 'hidden' });

      found.set({ ...analysis });
      TestBed.tick();

      expect(['belt', 'merger'].map((id) => look(id).opacity)).toEqual([0.15, 0.15]);
      expect(ofPipes.filter(isDrawn)).toEqual([]);
    });

    it('puts belts back under the buildings, and pumps and mergers over them', () => {
      const { set, shapeOf } = onAMapWithThem();
      const order = () => {
        const paths = [...document.querySelectorAll('.leaflet-overlay-pane path')];
        return ['belt', 'pipe', 'smelter', 'sink', 'merger', 'pump']
          .map((id) => paths.indexOf(shapeOf(id).getElement()!))
          .map((at, index, places) => index === 0 || at > places[index - 1]);
      };

      set({ belts: 'hidden', pipes: 'hidden' });
      set({});
      expect(order()).not.toContain(false);

      set({ buildings: 'hidden' });
      set({});
      expect(order()).not.toContain(false);
    });

    it('keeps the belts, pipes, mergers and pumps of the highlighted factory, also when they are drawn anew, until it is let go', () => {
      const {
        set,
        isDrawn,
        highlight,
        keepsTheLogisticsOfTheFactory,
        analysis: found,
      } = onAMapWithThem([ironHub]);
      const own = ['belt', 'merger', 'pipe', 'pump'];
      set({ belts: 'hidden', pipes: 'hidden' });
      highlight.set({ ...highlightedIronHub, own: new Set(['smelter', 'storage', ...own]) });
      keepsTheLogisticsOfTheFactory.set(true);
      TestBed.tick();
      expect(all.filter(isDrawn)).toEqual(all.filter((id) => [...own, ...buildings].includes(id)));

      found.set({ ...analysis });
      TestBed.tick();
      expect(all.filter(isDrawn)).toEqual(all.filter((id) => [...own, ...buildings].includes(id)));

      highlight.set(null);
      keepsTheLogisticsOfTheFactory.set(false);
      TestBed.tick();
      expect(all.filter(isDrawn)).toEqual(buildings);
    });

    it('gives the belts of the highlighted factory their full strength where all others are hidden, also right after they were faded', () => {
      const { set, look, highlight, keepsTheLogisticsOfTheFactory } = onAMapWithThem([ironHub]);
      highlight.set({ ...highlightedIronHub, own: new Set(['belt', 'pump']) });
      TestBed.tick();
      const before = ['belt', 'pump'].map(look);
      set({ belts: 'faded', pipes: 'faded' });

      keepsTheLogisticsOfTheFactory.set(true);
      set({ belts: 'hidden', pipes: 'hidden' });

      expect(['belt', 'pump'].map(look)).toEqual(before);
    });

    it('shows every belt again once, also after those of a highlighted factory', () => {
      const { set, isDrawn, highlight, keepsTheLogisticsOfTheFactory } = onAMapWithThem([ironHub]);
      set({ belts: 'hidden', pipes: 'hidden' });
      highlight.set({ ...highlightedIronHub, own: new Set(['belt', 'pump']) });
      keepsTheLogisticsOfTheFactory.set(true);
      TestBed.tick();

      keepsTheLogisticsOfTheFactory.set(false);
      set({});

      expect(all.filter(isDrawn)).toEqual(all);
    });
  });

  describe('with one floor of a factory shown (BR-W16)', () => {
    const withoutTheSmelter = {
      ...everythingFromAbove,
      building: ({ id }: { id: string }) => id !== 'smelter' && id !== 'splitter',
    };

    it('draws nothing of a hidden building, not even its label, and brings it back', () => {
      const { shown, hover, tooltips, isDrawn, buildings, highlight } = onAMap([ironHub]);
      highlight.set(highlightedIronHub);
      TestBed.tick();
      const framed = buildings.highlighted();
      hover('smelter');
      expect(tooltips()).toHaveLength(1);

      shown.set(withoutTheSmelter);
      TestBed.tick();

      expect(tooltips()).toEqual([]);
      expect(['smelter', 'splitter', 'sink', 'constructor'].filter(isDrawn)).toEqual([
        'sink',
        'constructor',
      ]);
      expect(buildings.highlighted()).toBe(framed);

      shown.set(everythingFromAbove);
      TestBed.tick();
      expect(isDrawn('smelter')).toBe(true);
    });

    it('leaves the other buildings as they are drawn, and brings a hidden one back in its place among them', () => {
      const { shown, shapeOf } = onAMap([ironHub]);
      const drawn = () => ['smelter', 'constructor', 'splitter', 'sink'].map(shapeOf);
      const order = () => {
        const paths = [...document.querySelectorAll('.leaflet-overlay-pane path')];
        return drawn().map((shape) => paths.indexOf(shape.getElement()!));
      };
      const [before, orderBefore] = [drawn(), order()];

      shown.set(withoutTheSmelter);
      TestBed.tick();
      expect(shapeOf('constructor')).toBe(before[1]);
      shown.set(everythingFromAbove);
      TestBed.tick();

      expect(drawn().every((shape, index) => shape === before[index])).toBe(true);
      expect(order()).toEqual(orderBefore);
    });

    it('keeps a building hidden, and opens no label for it, when the buildings are drawn anew', () => {
      const { shown, isDrawn, tooltips, buildings, analysis: found } = onAMap([ironHub]);
      shown.set(withoutTheSmelter);
      TestBed.tick();

      found.set({ ...analysis });
      TestBed.tick();
      buildings.openTooltip('smelter', [0, 0]);

      expect(isDrawn('smelter')).toBe(false);
      expect(tooltips()).toEqual([]);
    });

    it('lets go of a tapped building once it is hidden', () => {
      onScreen(true);
      const { click, shown, tooltips } = onAMap([ironHub]);
      click('smelter');
      expect(tooltips()).toHaveLength(1);

      shown.set(withoutTheSmelter);
      TestBed.tick();
      shown.set(everythingFromAbove);
      TestBed.tick();

      expect(tooltips()).toEqual([]);
    });

    it('draws the parts left of a line, with its popup closed, also when the lines are drawn anew, and all of it again', () => {
      const { shown, click, popup, pathOf, analysis: found } = onAMap();
      const [whole, other] = [pathOf('loose belt'), pathOf('full belt')];
      click('loose belt');
      expect(popup()).not.toBeNull();
      const only = (...parts: { x: number; y: number; z: number }[][]) =>
        shown.set({
          ...everythingFromAbove,
          partsOf: (line) => (line === 'loose belt' ? parts : 'whole'),
        });

      only([
        { x: 20000, y: 0, z: 0 },
        { x: 20200, y: 0, z: 0 },
      ]);
      TestBed.tick();
      const left = pathOf('loose belt');
      expect(left).not.toEqual(whole);
      expect(popup()?.closest<HTMLElement>('.leaflet-popup')?.style.opacity ?? '0').toBe('0');
      expect(pathOf('full belt')).toEqual(other);

      found.set({ ...analysis });
      TestBed.tick();
      expect(pathOf('loose belt')).toEqual(left);

      only();
      TestBed.tick();
      expect(pathOf('loose belt')).toEqual(['[]']);

      shown.set(everythingFromAbove);
      TestBed.tick();
      expect(pathOf('loose belt')).toEqual(whole);
    });
  });

  describe("a bottleneck's or loose end's popup, with See in 3D (#366)", () => {
    it('says that a belt has an end connected to nothing, and links to the area around it in 3D with it selected', () => {
      const { click, popup } = onAMap();

      click('loose belt');

      expect(popup()?.textContent).toContain('loose belt');
      expect(popup()?.textContent).toContain('One end connected to nothing');
      const link = popup()?.querySelector<HTMLAnchorElement>('a.see-in-3d');
      expect(link?.textContent).toBe('See in 3D');
      expect(link?.getAttribute('href')).toMatch(
        /^\/snapshots\/s1\/area\?x0=17000&y0=-3000&x1=24000&y1=3000&select=loose%20belt$/,
      );
    });

    it('says how much a bottleneck carries, and opens the area in 3D from its link', () => {
      const { click, popup } = onAMap();
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

      click('full belt');
      popup()?.querySelector<HTMLAnchorElement>('a.see-in-3d')!.click();

      expect(popup()?.textContent).toContain('Bottleneck');
      expect(popup()?.textContent).toContain('carries 60/min of 60/min, 15/min more offered');
      expect(String(navigate.mock.calls[0][0])).toContain('/snapshots/s1/area?');
    });

    it('closes its tooltip when the popup opens, so on a touch screen the two never overlap', () => {
      const { hover, click, popup, tooltips } = onAMap();
      hover('loose belt');
      expect(tooltips()).toHaveLength(1);

      click('loose belt');

      expect(popup()).not.toBeNull();
      expect(tooltips()).toEqual([]);
    });

    it('opens on no belt or pipe that is neither', () => {
      const { click, popup } = onAMap();

      click('belt');
      click('short pipe');

      expect(popup()).toBeNull();
    });
  });
});

import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import * as L from 'leaflet';

import { Api } from '../../api/api';
import { getMapArt } from '../../api/fn/catalog/get-map-art';
import { getArrangements } from '../../api/fn/world/get-arrangements';
import { getDesignRisks } from '../../api/fn/world/get-design-risks';
import { getRailDesignRisks } from '../../api/fn/world/get-rail-design-risks';
import { getRails } from '../../api/fn/world/get-rails';
import { getVehiclePathDesignRisks } from '../../api/fn/world/get-vehicle-path-design-risks';
import { getDrones } from '../../api/fn/world/get-drones';
import { getFoundations } from '../../api/fn/world/get-foundations';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { getResourceNodes } from '../../api/fn/catalog/get-resource-nodes';
import { getSnapshot } from '../../api/fn/world/get-snapshot';
import { getWorldMap } from '../../api/fn/world/get-world-map';
import { analyseSnapshot } from '../../api/fn/world/analyse-snapshot';
import { traceFactories } from '../../api/fn/world/trace-factories';
import { ArrangementSummary } from '../../api/models/arrangement-summary';
import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRiskOrder } from '../../api/models/design-risk-order';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { DronesResponse } from '../../api/models/drones-response';
import { FactoryTrace } from '../../api/models/factory-trace';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { MapRails } from '../../api/models/map-rails';
import { RailsResponse } from '../../api/models/rails-response';
import { CatalogNames } from '../../shared/catalog-names';
import { Sidebar } from '../../sidebar/sidebar';
import { SidebarTabs } from '../../sidebar/sidebar-tabs';
import { RiskKind } from '../risks/risk-kind';
import { noRails } from '../rails/rail-analysis';
import { MapPage } from './map-page';

const factory = (factoryId: string, name: string, traceable = true): FactoryTrace => ({
  factoryId,
  name,
  traceable,
  machines: [],
  inputs: [],
  outputs: [],
  missing: [],
  logistics: 0,
  ownLogistics: [],
  slabs: [],
  floors: [],
  roof: null,
});

class ResizeObserverThatNeverCallsBackInJsdom {
  observe(): void {
    return;
  }
  disconnect(): void {
    return;
  }
}

beforeEach(() => {
  const canvasContextThatDoesNothingInJsdom: unknown = new Proxy(
    () => canvasContextThatDoesNothingInJsdom,
    { get: () => canvasContextThatDoesNothingInJsdom },
  );
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(
    // eslint-disable-next-line @typescript-eslint/consistent-type-assertions
    canvasContextThatDoesNothingInJsdom as CanvasRenderingContext2D,
  );
  vi.stubGlobal('ResizeObserver', ResizeObserverThatNeverCallsBackInJsdom);
});

const { setView } = L.Map.prototype;
let mapsMade: L.Map[] = [];
const lastMapMade = () => mapsMade.at(-1)!;
beforeEach(() => {
  mapsMade = [];
  vi.spyOn(L.Map.prototype, 'setView').mockImplementation(function (this: L.Map, ...view) {
    if (!mapsMade.includes(this)) mapsMade.push(this);
    return setView.apply(this, view);
  });
});

const leafletDrewItsCanvas = () => new Promise((drawn) => requestAnimationFrame(drawn));

afterEach(function beforeTheMapIsRemoved() {
  return leafletDrewItsCanvas();
});

const run = (id: string, requestedAt: string, unroutedBelts = 0): ArrangementSummary => ({
  id,
  snapshotId: 'snapshot-1',
  world: 'Desert Start',
  requestedAt,
  computedAt: requestedAt,
  status: 'ready',
  quality: 'optimal',
  error: null,
  area: null,
  exclusions: [],
  plotWidthMetres: 48,
  plotDepthMetres: 48,
  roadXMetres: 32,
  roadYMetres: 32,
  ceilingMetres: 64,
  supplyLines: false,
  footprints: false,
  seconds: 60,
  spotWeight: 1,
  together: 0,
  duration: null,
  costNow: 1000,
  cost: 660,
  beltMetres: 1234,
  levelsUsed: 2,
  unroutedBelts,
  placements: 1,
  lastResortCrossings: 0,
});

const kind = (
  of: DesignRiskKind,
  order: DesignRiskOrder,
  title: string,
  count: number,
  summary = '',
): RiskKind<DesignRiskKind, DesignRiskOrder> => ({
  kind: of,
  title,
  summary,
  source: 'Pipeline Manual, p. 5',
  sourceUrl: 'https://example.test/Pipeline_Manual.pdf',
  order,
  count,
  notCheckedBecause: null,
});

const ironHub = { id: 'iron', name: 'Iron Hub', position: { x: 0, y: 0, z: 0 } };
const copperOutpost = { id: 'copper', name: 'Copper Outpost', position: { x: 90, y: 0, z: 0 } };
const drones: DronesResponse = {
  holdsDrones: true,
  drones: [{ id: 'd1', home: copperOutpost, pairedWith: ironHub, queueing: null, riskIndexes: [] }],
  ports: [],
  risks: [],
  riskKinds: [],
  risksNotCheckedBecause: null,
};

const railDesignRisks: RailDesignRisksResponse = {
  risks: [
    {
      kind: 'deadEnd',
      site: 'trackEnd',
      sitsAt: 'side',
      tracks: ['side'],
      signalsInError: [],
      position: { x: 120, y: 0, z: 0 },
      numbers: [],
      unused: false,
      trains: [],
      signals: [],
      nearestStation: null,
    },
  ],
  kinds: [
    {
      kind: 'deadEnd',
      title: 'A dead end',
      summary: 'A track end joined to nothing.',
      source: 'Satisfactory Wiki, Buffer Stop',
      sourceUrl: 'https://satisfactory.wiki.gg/wiki/Buffer_Stop',
      order: 'stopsTrains',
      count: 1,
      notCheckedBecause: null,
    },
  ],
  notCheckedBecause: null,
};

const designRisks: DesignRisksResponse = {
  risks: [
    {
      kind: 'pumpWithoutPower',
      piece: 'pump-1',
      pieceClassName: 'Build_PipelinePump_C',
      position: { x: 0, y: 70, z: 0 },
      machines: [
        { id: 'blender-1', className: 'Build_Blender_C', recipe: null },
        { id: 'blender-2', className: 'Build_Blender_C', recipe: null },
        { id: 'extractor-1', className: 'Build_WaterPump_C', recipe: null },
      ],
      unused: false,
      numbers: [{ name: 'pipes only unpowered pumps lift', value: 3, unit: null }],
      placement: null,
    },
    {
      kind: 'pumpWithoutPower',
      piece: 'pump-2',
      pieceClassName: 'Build_PipelinePump_C',
      position: { x: 0, y: 80, z: 0 },
      machines: [],
      unused: true,
      numbers: [{ name: 'pipe only unpowered pumps lift', value: 1, unit: null }],
      placement: null,
    },
    {
      kind: 'secondaryOutputNotAtTheBottom',
      piece: 'pipe-1',
      pieceClassName: 'Build_Pipeline_C',
      position: { x: 45, y: 0, z: 0 },
      machines: [{ id: 'refinery-1', className: 'Build_OilRefinery_C', recipe: null }],
      unused: false,
      numbers: [{ name: 'above the lowest other source', value: 1.5, unit: 'm' }],
      placement: 'comesLast',
    },
    {
      kind: 'pumpThatLiftsNothing',
      piece: 'pump-3',
      pieceClassName: 'Build_PipelinePump_C',
      position: { x: 30, y: 0, z: 0 },
      machines: [{ id: 'refinery-1', className: 'Build_OilRefinery_C', recipe: null }],
      unused: false,
      numbers: [{ name: 'room left without it', value: 8, unit: 'm' }],
      placement: null,
    },
  ],
  kinds: [
    kind(
      'pumpWithoutPower',
      'stopsTheFlow',
      'A pump without power',
      2,
      'An unpowered pump lifts nothing.',
    ),
    kind('nearTheLimit', 'canStopAMachineLater', 'Near the limit', 0),
    kind(
      'secondaryOutputNotAtTheBottom',
      'canStopAMachineLater',
      'A secondary output not at the bottom',
      1,
      'It should come in lowest.',
    ),
    {
      ...kind('bufferOnAGasLine', 'worksBadly', 'A fluid buffer on a gas line', 0),
      notCheckedBecause: "The snapshot doesn't say which fluids are gases.",
    },
    kind(
      'pumpThatLiftsNothing',
      'needless',
      'A pump that lifts nothing',
      1,
      'Head lift does not stack.',
    ),
  ],
};

const withASideTrack: RailsResponse = {
  holdsRails: true,
  tracks: [{ id: 'side', block: 0, blockColour: 0, pathBlock: false }],
  switches: [],
  trains: [],
  trainRisks: [],
  trainRiskKinds: [],
  trainRisksNotCheckedBecause: null,
};

const sideTrackShapes: MapRails = {
  tracks: [
    {
      id: 'side',
      railNetwork: 0,
      unused: false,
      lengthMetres: 70,
      curve: [
        {
          location: { x: 50, y: 0, z: 0 },
          arriveTangent: { x: 70, y: 0, z: 0 },
          leaveTangent: { x: 70, y: 0, z: 0 },
        },
        {
          location: { x: 120, y: 0, z: 0 },
          arriveTangent: { x: 70, y: 0, z: 0 },
          leaveTangent: { x: 70, y: 0, z: 0 },
        },
      ],
    },
  ],
  signals: [],
  stations: [],
  bufferStops: [],
};

async function render(
  id?: string,
  mapArt: unknown = null,
  focus?: string,
  traces: FactoryTrace[] = [
    factory('f-1', 'Rubber'),
    factory('f-2', 'Plastic'),
    factory('f-3', 'Gone', false),
  ],
  runs: ArrangementSummary[] = [
    run('run-2', '2026-11-25T14:30:00Z', 1),
    run('run-1', '2026-11-24T09:05:00Z'),
  ],
  rails: RailsResponse = withASideTrack,
  mapRails: MapRails = sideTrackShapes,
) {
  const answers = new Map<unknown, unknown>([
    [
      getResourceNodes,
      [
        {
          name: 'BP_ResourceNode1',
          resource: 'Desc_OreIron_C',
          purity: 'pure',
          position: { x: 1000, y: 2000, z: 0 },
        },
      ],
    ],
    [
      getSnapshot,
      {
        id,
        sessionName: 'Desert Start',
        counts: {
          machines: 2425,
          logistics: 38699,
          providers: 416,
          consumers: 693,
          connections: 39228,
        },
        unknownRecipes: ['Recipe_Alternate_Mystery_C'],
        unsupported: [{ className: 'Build_SpaceElevator_C', count: 1 }],
      },
    ],
    [
      getWorldMap,
      {
        machines: [
          {
            id: 'smelter-1',
            className: 'Build_SmelterMk1_C',
            recipe: 'Recipe_IngotIron_C',
            position: { x: 0, y: 0, z: 0 },
            yaw: 0,
          },
        ],
        conveyors: [
          {
            id: 'belt-loose',
            className: 'Build_ConveyorBeltMk1_C',
            kind: 'belt',
            contents: null,
            looseEnds: 1,
            curve: [
              {
                location: { x: 10000, y: 20000, z: 500 },
                arriveTangent: { x: 0, y: 0, z: 0 },
                leaveTangent: { x: 0, y: 0, z: 0 },
              },
              {
                location: { x: 12000, y: 20000, z: 500 },
                arriveTangent: { x: 0, y: 0, z: 0 },
                leaveTangent: { x: 0, y: 0, z: 0 },
              },
            ],
          },
          {
            id: 'lift-full',
            className: 'Build_ConveyorLiftMk1_C',
            kind: 'belt',
            contents: null,
            looseEnds: 0,
            curve: [
              {
                location: { x: 30000, y: 20000, z: 0 },
                arriveTangent: { x: 0, y: 0, z: 0 },
                leaveTangent: { x: 0, y: 0, z: 0 },
              },
              {
                location: { x: 30000, y: 20000, z: 1200 },
                arriveTangent: { x: 0, y: 0, z: 0 },
                leaveTangent: { x: 0, y: 0, z: 0 },
              },
            ],
          },
          {
            id: 'pipe-1',
            className: 'Build_Pipeline_C',
            kind: 'pipe',
            contents: null,
            looseEnds: 0,
            headLift: { status: 'shortOfHeadLift', metres: 4.3 },
            curve: [
              {
                location: { x: 4000, y: 0, z: 0 },
                arriveTangent: { x: 0, y: 0, z: 0 },
                leaveTangent: { x: 0, y: 0, z: 0 },
              },
              {
                location: { x: 5000, y: 0, z: 0 },
                arriveTangent: { x: 0, y: 0, z: 0 },
                leaveTangent: { x: 0, y: 0, z: 0 },
              },
            ],
          },
        ],
        providers: [
          {
            id: 'miner-1',
            className: 'Build_MinerMk3_C',
            node: 'BP_ResourceNode1',
            resource: 'Desc_OreIron_C',
            purity: 'pure',
            position: { x: 1000, y: 2000, z: 0 },
            yaw: 0,
          },
          {
            id: 'port-1',
            className: 'Build_DroneStation_C',
            position: { x: -2000, y: 3000, z: 0 },
            yaw: 0,
          },
        ],
        logistics: [
          {
            id: 'splitter-1',
            className: 'Build_ConveyorAttachmentSplitter_C',
            contents: null,
            isGenerator: false,
            position: { x: 0, y: 4000, z: 0 },
            yaw: 0,
          },
          {
            id: 'pump-1',
            className: 'Build_PipelinePump_C',
            contents: null,
            isGenerator: false,
            position: { x: 0, y: 7000, z: 0 },
            yaw: 0,
          },
          {
            id: 'pump-2',
            className: 'Build_PipelinePumpMk2_C',
            contents: null,
            isGenerator: false,
            position: { x: 0, y: 8000, z: 0 },
            yaw: 0,
          },
        ],
        consumers: [
          {
            id: 'sink-1',
            className: 'Build_ResourceSink_C',
            contents: null,
            isGenerator: false,
            position: { x: 0, y: 5000, z: 0 },
            yaw: 0,
          },
          {
            id: 'generator-1',
            className: 'Build_GeneratorCoal_C',
            contents: null,
            isGenerator: true,
            position: { x: 0, y: 6000, z: 0 },
            yaw: 0,
          },
          {
            id: 'platform-1',
            className: 'Build_TrainDockingStation_C',
            contents: null,
            isGenerator: false,
            position: { x: 0, y: 9000, z: 0 },
            yaw: 0,
          },
          {
            id: 'platform-2',
            className: 'Build_TrainDockingStationLiquid_C',
            contents: null,
            isGenerator: false,
            position: { x: 0, y: 10000, z: 0 },
            yaw: 0,
          },
        ],
        footprints: [],
        rails: mapRails,
        vehiclePaths: [],
        truckStations: [],
        vehicles: [],
        holdsSavedPlaces: true,
      },
    ],
    [traceFactories, traces],
    [getArrangements, runs],
    [getDesignRisks, designRisks],
    [getRails, rails],
    [getRailDesignRisks, railDesignRisks],
    [
      getVehicles,
      { holdsVehiclePaths: true, vehicles: [], vehicleRisks: [], vehicleRiskKinds: [] },
    ],
    [getVehiclePathDesignRisks, { risks: [], kinds: [], notCheckedBecause: null }],
    [getDrones, drones],
    [getFoundations, { status: 'held', shapes: [], rotations: [], pieces: [], slabTops: [] }],
  ]);
  const api = {
    invoke: vi.fn((fn: unknown) =>
      fn === getMapArt
        ? mapArt
          ? Promise.resolve(mapArt)
          : Promise.reject(new HttpErrorResponse({ status: 404 }))
        : Promise.resolve(answers.get(fn) ?? []),
    ),
    invoke$Response: vi.fn((fn: unknown) =>
      Promise.resolve(
        answers.has(fn)
          ? { status: 200, body: answers.get(fn) }
          : {
              status: 200,
              body: {
                machines: [
                  {
                    id: 'smelter-1',
                    className: 'Build_SmelterMk1_C',
                    recipe: 'Recipe_IngotIron_C',
                    limit: 'starved',
                    utilisation: 0.5,
                    starvedOf: {},
                    blockedOn: {},
                  },
                ],
                generators: [
                  {
                    id: 'generator-1',
                    className: 'Build_GeneratorCoal_C',
                    fuel: 'Desc_Coal_C',
                    limit: 'starved',
                    utilisation: 0.5,
                    limitingItem: 'Desc_Coal_C',
                    starvedOf: { Desc_Coal_C: 0.5 },
                    blockedOn: {},
                    position: null,
                    approximate: false,
                  },
                ],
                pipeFlows: [
                  {
                    id: 'pipe-1',
                    perMinute: { Desc_Water_C: 300 },
                    ofNetwork: true,
                    capacity: 600,
                  },
                ],
                bottlenecks: [
                  {
                    id: 'lift-full',
                    className: 'Build_ConveyorLiftMk1_C',
                    flow: 60,
                    capacity: 60,
                    offeredMore: 15,
                    position: null,
                    approximate: false,
                  },
                ],
                unusedSupply: [
                  {
                    id: 'miner-1',
                    className: 'Build_MinerMk3_C',
                    item: 'Desc_OreIron_C',
                    delivered: 120,
                    offered: 480,
                    position: { x: 1000, y: 2000, z: 0 },
                    approximate: false,
                  },
                ],
                unknownSupply: [
                  {
                    id: 'platform-1',
                    className: 'Build_TrainDockingStation_C',
                    confirmed: true,
                    delivered: { Desc_OreIron_C: 60 },
                    stockMinutes: 12,
                    position: null,
                    approximate: false,
                  },
                ],
                dronePorts: [
                  {
                    id: 'port-1',
                    className: 'Build_DroneStation_C',
                    fuel: 'Desc_PackagedRocketFuel_C',
                    burns: null,
                    supplied: 0,
                    position: null,
                    approximate: false,
                    noDroneRefuels: true,
                  },
                ],
                summary: { machines: 1, running: 0, starved: 1, outputBlocked: 0, noRecipe: 0 },
                generatorSummary: {
                  generators: 0,
                  running: 0,
                  starved: 0,
                  outputBlocked: 0,
                  fuelUnknown: 0,
                },
                settled: true,
              },
            },
      ),
    ),
  };
  localStorage.clear();
  TestBed.configureTestingModule({
    imports: [MapPage],
    providers: [
      provideRouter([]),
      { provide: Api, useValue: api },
      {
        provide: CatalogNames,
        useValue: {
          icon: (className: string) =>
            className === 'Desc_OreIron_C' ? '/api/v1/catalog/icons/Desc_OreIron_C' : null,
          iconOfItemNamed: () => null,
          item: (item: string) => item,
          building: (name: string) => name,
          recipe: (r: string) => r,
        },
      },
    ],
  });
  const fixture = TestBed.createComponent(MapPage);
  if (id) fixture.componentRef.setInput('id', id);
  if (focus) fixture.componentRef.setInput('focus', focus);
  const sidebar = TestBed.createComponent(Sidebar);
  await fixture.whenStable();
  await sidebar.whenStable();
  const tabs: HTMLElement = sidebar.nativeElement;
  const open = async (label: string) => {
    const icon = tabs.querySelector<HTMLButtonElement>(`.rail button[aria-label="${label}"]`)!;
    if (icon.getAttribute('aria-pressed') !== 'true') icon.click();
    await fixture.whenStable();
    await sidebar.whenStable();
  };
  const element: HTMLElement = fixture.nativeElement;
  return { fixture, sidebar, api, element, tabs, open };
}

describe('the world map with no snapshot loaded', () => {
  const cells = (tabs: HTMLElement) =>
    Array.from(tabs.querySelectorAll<HTMLButtonElement>('.node-kinds button.kind'));

  it('has a tab of the resource nodes: a row per resource, a cell per purity from impure to pure', async () => {
    const { tabs, open } = await render();

    await open('Resource nodes');

    expect(tabs.querySelectorAll('.node-kinds .row')).toHaveLength(1);
    expect(cells(tabs).map((cell) => cell.getAttribute('aria-label'))).toEqual([
      'Pure Desc_OreIron_C · 1 node',
    ]);
    const badge = cells(tabs)[0].querySelector<HTMLElement>('.badge')!;
    expect(badge.querySelector('img')?.getAttribute('src')).toBe(
      '/api/v1/catalog/icons/Desc_OreIron_C',
    );
    expect(badge.style.getPropertyValue('--purity')).toBe('#43a047');
  });

  it('hides that kind of node from the map when its cell is clicked, and shows it again on a second click', async () => {
    const { fixture, element, tabs, open } = await render();
    await open('Resource nodes');
    const cell = cells(tabs)[0];
    expect(cell.getAttribute('aria-pressed')).toBe('true');

    cell.click();
    await fixture.whenStable();
    expect(element.querySelector('.node-pin')).toBeNull();
    expect(cell.getAttribute('aria-pressed')).toBe('false');

    cell.click();
    await fixture.whenStable();
    expect(element.querySelector('.node-pin')).not.toBeNull();
  });

  it('hides every node at once, and shows them all again', async () => {
    const { fixture, element, tabs, open } = await render();
    await open('Resource nodes');
    const button = (label: string) =>
      Array.from(tabs.querySelectorAll<HTMLButtonElement>('.node-kinds .all button')).find(
        (candidate) => candidate.textContent?.trim() === label,
      )!;

    button('Hide all').click();
    await fixture.whenStable();
    expect(element.querySelector('.node-pin')).toBeNull();

    button('Show all').click();
    await fixture.whenStable();
    expect(element.querySelector('.node-pin')).not.toBeNull();
  });

  it('asks for the resource nodes, nothing of a snapshot', async () => {
    const { api } = await render();

    expect(api.invoke.mock.calls.map(([fn]) => fn)).toContain(getResourceNodes);
    expect(api.invoke.mock.calls.every(([fn]) => fn === getResourceNodes || fn === getMapArt)).toBe(
      true,
    );
    expect(api.invoke$Response).not.toHaveBeenCalled();
  });

  describe("a resource node's pin, coloured by its purity (BR-W9)", () => {
    it("draws a resource node as a pin: its resource's icon on its purity's colour, on a stick to where it lies", async () => {
      const { element } = await render();

      const pin = element.querySelector<HTMLElement>('.node-pin');
      expect(pin?.querySelector('.node-marker img')?.getAttribute('src')).toBe(
        '/api/v1/catalog/icons/Desc_OreIron_C',
      );
      expect(pin?.style.getPropertyValue('--purity')).toBe('#43a047');
    });
  });

  it('sizes the resource nodes for how far the map is zoomed in', async () => {
    const { element } = await render();

    const map = element.querySelector<HTMLElement>('.leaflet-container')!;
    expect(map.style.getPropertyValue('--node-size')).toMatch(/^\d+px$/);
  });

  it('offers nothing that needs a snapshot', async () => {
    const { element } = await render();

    const text = element.querySelector('.page-header')?.textContent ?? '';
    expect(text).not.toContain('Hold shift');
    expect(element.querySelector('.factories')).toBeNull();
  });

  it('has the resource nodes in the sidebar, and no factories there', async () => {
    const { tabs } = await render();

    expect(
      [...tabs.querySelectorAll('.rail button')].map((b) => b.getAttribute('aria-label')),
    ).toEqual(['Resource nodes']);
  });
});

describe('the world map of a snapshot', () => {
  describe('the rail toggle and the rails key', () => {
    const toggle = (element: HTMLElement) =>
      element.querySelector<HTMLButtonElement>('button.rail-toggle');

    it('is on by default, and its toggle switches it off', async () => {
      const { fixture, element } = await render('s1');

      expect(toggle(element)?.getAttribute('aria-pressed')).toBe('true');
      toggle(element)!.click();
      fixture.detectChanges();
      expect(toggle(element)?.getAttribute('aria-pressed')).toBe('false');
    });

    it('names the tracks in the legend, coloured by their block, path blocks hatched, and both signals', async () => {
      const { element } = await render('s1');

      const legend = element.querySelector('.legend')?.textContent;
      expect(legend).toContain('Track (colour: its block)');
      expect(legend).toContain('Path block (hatched)');
      expect(legend).toContain('Block signal');
      expect(legend).toContain('Path signal');
      expect(legend).toContain('Train station');
      expect(legend).toContain('Freight platform');
      expect(legend).toContain('Fluid platform');
      expect(legend).toContain('Empty platform');
      expect(legend).toContain('Buffer stop');
      expect(legend).toContain('Switch');
    });

    it('folds the rails key under its own heading, closed at first: open it would cover the map on a desktop too', async () => {
      const { element } = await render('s1');

      const rails = element.querySelector<HTMLDetailsElement>('.legend details.rails-key');
      expect(rails?.querySelector('summary')?.textContent?.trim()).toBe('Rails');
      expect(rails?.open).toBe(false);
    });

    it("says a snapshot imported before rails were read doesn't hold the rails, with no toggle", async () => {
      const { element } = await render(
        's1',
        null,
        undefined,
        undefined,
        undefined,
        { ...withASideTrack, holdsRails: false, tracks: [] },
        noRails,
      );

      expect(toggle(element)).toBeNull();
      expect(element.querySelector('.legend')?.textContent).toContain(
        "This snapshot doesn't hold the rails",
      );
    });

    it('has no toggle, no rails key and no Trains or Rail design tab in a world without rails', async () => {
      const { element, tabs } = await render(
        's1',
        null,
        undefined,
        undefined,
        undefined,
        { ...withASideTrack, tracks: [] },
        noRails,
      );

      expect(toggle(element)).toBeNull();
      expect(element.querySelector('.legend')?.textContent).not.toMatch(/rails/i);
      const labels = [...tabs.querySelectorAll('.rail button')].map((button) =>
        button.getAttribute('aria-label'),
      );
      expect(labels).toContain('Pipe design');
      expect(labels).not.toContain('Trains');
      expect(labels).not.toContain('Rail design');
    });
  });

  it('lists the drones of the snapshot in the Drones tab', async () => {
    const { tabs, open } = await render('s1');

    await open('Drones');

    expect(names(tabs, '.drones li .flight')).toEqual(['Copper Outpost → Iron Hub']);
  });

  it('opens the Drones tab on the drone of a clicked flight line, and hides the lines on their button', async () => {
    const { element, tabs, fixture } = await render('s1');

    for (const type of ['pointerdown', 'click'])
      element
        .querySelector('path.flight-line-touch')
        ?.dispatchEvent(new MouseEvent(type, { bubbles: true }));
    await fixture.whenStable();
    expect(names(tabs, '.drones button[aria-expanded="true"] .flight')).toEqual([
      'Copper Outpost → Iron Hub',
    ]);

    element.querySelector<HTMLButtonElement>('[aria-label="Flight line layer"]')?.click();
    await fixture.whenStable();
    expect(element.querySelectorAll('path.flight-line')).toHaveLength(0);
  });

  describe('the Trains tab', () => {
    const rails = (trains: RailsResponse['trains'], holdsRails = true): RailsResponse => ({
      holdsRails,
      tracks: [],
      switches: [],
      trains,
      trainRisks: [],
      trainRiskKinds: [],
      trainRisksNotCheckedBecause: null,
    });

    it('lists the trains of the snapshot to choose from', async () => {
      const { tabs, open } = await render(
        's1',
        null,
        undefined,
        undefined,
        undefined,
        rails([
          {
            id: 'coal',
            name: 'Coal Express',
            length: 16,
            twoHeaded: false,
            cars: [{ id: 'l1', kind: 'locomotive', facesBackwards: false }],
            stops: [],
            legs: [],
            unpredictableLegs: [],
            riskIndexes: [],
          },
        ]),
      );

      await open('Trains');

      expect(
        [...tabs.querySelectorAll('.trains .picker > li > button .name')].map((pill) =>
          pill.textContent?.trim(),
        ),
      ).toEqual(['Coal Express']);
    });

    it('says when no trains run in the snapshot', async () => {
      const { tabs, open } = await render('s1');

      await open('Trains');

      expect(tabs.querySelector('.trains')?.textContent).toContain(
        'No trains run in this snapshot.',
      );
    });
  });

  it('lists the unused supply in a tab: each source, its item, what it gives of what it could, linked to it on the map', async () => {
    const { tabs, open } = await render('s1');

    await open('Unused supply');

    const entries = [...tabs.querySelectorAll('.supply li')];
    expect(entries).toHaveLength(1);
    expect(entries[0].textContent).toContain('Build_MinerMk3_C');
    expect(entries[0].textContent).toContain('Desc_OreIron_C');
    expect(entries[0].textContent).toMatch(/120.*of.*480/);
    expect(entries[0].querySelector('a')?.getAttribute('href')).toContain('focus=miner-1');
  });

  it('draws the listed sources on the map under their tab, and selects one on a click as its row does', async () => {
    const { fixture, element, open } = await render('s1');
    const icons = () => element.querySelectorAll<HTMLElement>('.supply-marker');
    expect(icons()).toHaveLength(0);

    await open('Unused supply');
    expect(icons()).toHaveLength(1);
    expect(element.querySelector('.legend')?.textContent).toContain('Left over');

    icons()[0].click();
    await fixture.whenStable();
    expect(TestBed.inject(Router).url).toContain('focus=miner-1');

    await open('Info');
    expect(icons()).toHaveLength(0);
  });

  it('brings the map back to a place whose link is clicked again, and lowers a sheet at full height to show it', async () => {
    const { fixture, sidebar, tabs, open } = await render('s1', null, 'miner-1');
    await open('Unused supply');
    const link = tabs.querySelector<HTMLAnchorElement>('.supply li a')!;
    link.click();
    await fixture.whenStable();
    const fitBounds = vi.spyOn(L.Map.prototype, 'fitBounds');
    const sheet = TestBed.inject(SidebarTabs).sheet;
    sheet.set('full');
    await sidebar.whenStable();
    expect(fitBounds).not.toHaveBeenCalled();

    link.click();
    await fixture.whenStable();

    expect(fitBounds).toHaveBeenCalled();
    expect(sheet()).toBe('half');
  });

  it('lists the unknown supply in a tab: each source and what it is assumed to give', async () => {
    const { tabs, open } = await render('s1');

    await open('Unknown supply');

    const entries = [...tabs.querySelectorAll('.supply li')];
    expect(entries).toHaveLength(1);
    expect(entries[0].textContent).toContain('Build_TrainDockingStation_C');
    expect(entries[0].textContent).toMatch(/Desc_OreIron_C.*60/);
    expect(entries[0].querySelector('a')?.getAttribute('href')).toContain('focus=platform-1');
  });

  describe('the Rail design tab (BR-A26)', () => {
    it("lists the snapshot's rail design risks and highlights the picked one's tracks on the map", async () => {
      const { fixture, element, tabs, open } = await render('s1');

      await open('Rail design');
      expect(element.querySelector('.picked-risk')).toBeNull();
      tabs.querySelector<HTMLButtonElement>('.rail-design li button')!.click();
      await fixture.whenStable();

      expect(tabs.querySelector('.rail-design summary strong')?.textContent).toBe('A dead end');
      expect(element.querySelectorAll('.picked-risk')).toHaveLength(1);
      expect(element.querySelector('.picked-risk-place')).not.toBeNull();
    });
  });

  describe('the Pipe design tab (BR-A24, BR-A25)', () => {
    const rows = (tabs: HTMLElement) => [...tabs.querySelectorAll('.pipe-design details')];

    it("lists the snapshot's design risks under their kind, a needless kind among them", async () => {
      const { tabs, open } = await render('s1');

      await open('Pipe design');

      expect(rows(tabs).map((row) => row.querySelector('summary strong')?.textContent)).toEqual([
        'A pump without power',
        'Near the limit',
        'A secondary output not at the bottom',
        'A fluid buffer on a gas line',
        'A pump that lifts nothing',
      ]);
    });

    it('links each risk to its piece on the map', async () => {
      const { tabs, open } = await render('s1');

      await open('Pipe design');

      expect(
        [...tabs.querySelectorAll('.pipe-design li a')].map((link) => link.getAttribute('href')),
      ).toEqual([
        expect.stringContaining('focus=pump-1'),
        expect.stringContaining('focus=pipe-1'),
        expect.stringContaining('focus=pump-3'),
      ]);
    });
  });

  describe('the resource nodes, on the map only under their own tab', () => {
    it('leaves the resource nodes off the map under the overview of its findings', async () => {
      const { element } = await render('s1');

      expect(element.querySelector('.node-pin')).toBeNull();
    });

    it('draws the resource nodes under their own tab, and takes them off again under another', async () => {
      const { element, open } = await render('s1');

      await open('Resource nodes');
      expect(element.querySelector('.node-pin')).not.toBeNull();

      await open('Unused supply');
      expect(element.querySelector('.node-pin')).toBeNull();
    });

    it('leaves them off the map under Arrangements, which shows only buildings and foundations', async () => {
      const { element, open } = await render('s1');

      await open('Arrangements');

      expect(element.querySelector('.node-pin')).toBeNull();
    });
  });

  describe('the open tab decides what the map shows', () => {
    const entriesOf = (element: HTMLElement) =>
      element.querySelector('.legend .entries')?.textContent?.replace(/\s+/g, ' ') ?? '';
    const rail = (element: HTMLElement) =>
      element.querySelector<HTMLElement>('.leaflet-rails-pane')!;
    const railSwitch = (element: HTMLElement) =>
      element.querySelector<HTMLButtonElement>('.rail-toggle');
    const isDimmed = (element: HTMLElement) =>
      element.querySelector('.map')!.classList.contains('dimmed-picture');

    it('fades the rails and dims the picture under Drones, with the rail button still there, until the sidebar is closed', async () => {
      const { element, fixture, open } = await render('s1');
      expect([rail(element).style.opacity, isDimmed(element)]).toEqual(['', false]);

      await open('Drones');
      expect([rail(element).style.opacity, isDimmed(element)]).toEqual(['0.15', true]);
      expect(railSwitch(element)).not.toBeNull();
      expect(entriesOf(element)).not.toContain('Block signal');

      TestBed.inject(SidebarTabs).collapsed.set(true);
      await fixture.whenStable();
      expect([rail(element).style.opacity, isDimmed(element)]).toEqual(['', false]);
      expect(entriesOf(element)).toContain('Block signal');
    });

    it('takes the rails and their button off under Factories, and gives the button back as it was set', async () => {
      const { element, fixture, open } = await render('s1');
      expect(rail(element).querySelectorAll('path.track')).toHaveLength(1);

      await open('Factories');
      expect(rail(element).querySelectorAll('path.track')).toHaveLength(0);
      expect(railSwitch(element)).toBeNull();

      await open('Info');
      expect(rail(element).querySelectorAll('path.track')).toHaveLength(1);
      railSwitch(element)!.click();
      await fixture.whenStable();
      await open('Factories');
      await open('Info');
      expect(railSwitch(element)?.getAttribute('aria-pressed')).toBe('false');
    });

    it('lists in the legend only what the tab shows', async () => {
      const { element, open } = await render('s1');
      const listed = () =>
        ['Starved', 'Belt', 'Pipe above', 'Provider', 'Storage', 'Pump, junction', 'Rails'].filter(
          (entry) => entriesOf(element).includes(entry),
        );
      expect(listed()).toEqual(['Starved', 'Belt', 'Pipe above', 'Provider', 'Rails']);

      await open('Factories');
      expect(listed()).toEqual(['Starved', 'Provider', 'Storage']);

      await open('Pipe design');
      expect(listed()).toEqual(['Pipe above', 'Pump, junction']);

      await open('Resource nodes');
      expect(entriesOf(element).trim()).toBe('');
    });

    it('adds belts and pipes to the legend under Factories once a factory is highlighted', async () => {
      const { element, fixture, tabs, open } = await render('s1');
      await open('Factories');

      tabs.querySelector<HTMLButtonElement>('.factory-name:not(:disabled)')!.click();
      await fixture.whenStable();

      expect(entriesOf(element)).toContain('Pipe above its head lift');
    });

    it('hides the foundations under Pipe design', async () => {
      const { element, open } = await render('s1');
      const foundations = element.querySelector<HTMLElement>('.leaflet-foundations-pane')!;

      await open('Pipe design');
      expect(foundations.style.display).toBe('none');

      await open('Factories');
      expect(foundations.style.display).toBe('');
    });

    it("gives a train platform its building's tooltip where the rails are faded", async () => {
      const { element, fixture, open } = await render('s1');
      await open('Unknown supply');

      fixture.componentRef.setInput('focus', 'platform-1');
      await fixture.whenStable();

      expect(element.querySelector('.leaflet-tooltip')?.textContent).toContain(
        'Build_TrainDockingStation_C',
      );
    });
  });

  it('draws a pin for a resource node a miner stands on too, saying what stands on it', async () => {
    const { element, open } = await render('s1');
    await open('Resource nodes');

    const pin = element.querySelector<HTMLElement>('.node-pin');
    expect(pin?.querySelector('.node-marker img')?.getAttribute('src')).toBe(
      '/api/v1/catalog/icons/Desc_OreIron_C',
    );
  });

  it('has no legend entry for the resource nodes: the pins speak for themselves', async () => {
    const { element } = await render('s1');

    const legend = element.querySelector('.legend')?.textContent ?? '';
    expect([legend.includes('Free node'), legend.includes('Resource node')]).toEqual([
      false,
      false,
    ]);
  });

  it('folds the legend behind a button, which opens and closes it: on a phone it covers the map', async () => {
    const { fixture, element } = await render('s1');
    const legend = () => element.querySelector<HTMLElement>('.legend')!;
    const button = element.querySelector<HTMLButtonElement>('.legend-toggle')!;
    expect([legend().classList.contains('open'), button.getAttribute('aria-expanded')]).toEqual([
      false,
      'false',
    ]);

    button.click();
    await fixture.whenStable();
    expect([legend().classList.contains('open'), button.getAttribute('aria-expanded')]).toEqual([
      true,
      'true',
    ]);

    button.click();
    await fixture.whenStable();
    expect(legend().classList.contains('open')).toBe(false);
  });

  const names = (element: HTMLElement, selector: string) =>
    [...element.querySelectorAll(selector)].map((entry) => entry.textContent?.trim());

  it('opens the sidebar on the overview of its findings, with its factories and supply in the tabs after it', async () => {
    const { tabs } = await render('snapshot-1');

    expect(
      [...tabs.querySelectorAll('.rail button')].map((b) => b.getAttribute('aria-label')),
    ).toEqual([
      'Info',
      'Trains',
      'Drones',
      'Pipe design',
      'Rail design',
      'Factories',
      'Arrangements',
      'Unused supply',
      'Unknown supply',
      'Resource nodes',
    ]);
    expect(tabs.querySelector('.info')?.textContent).toMatch(/1\s*starved/);
  });

  it('says how to see an area in 3D, with no button for it in the header, nor a link to the findings', async () => {
    const { element } = await render('snapshot-1');

    const header = element.querySelector<HTMLElement>('.page-header')!;
    expect(header.textContent).toContain('Hold shift and drag to see an area in 3D');
    expect(header.textContent).toContain('ctrl to arrange its factories');
    expect(header.textContent).not.toContain('Open an area in 3D');
    expect(header.textContent).not.toContain('Findings');
  });

  describe('on a touch screen, with no keys to hold', () => {
    const pointer = (type: string, x: number, y: number) =>
      new PointerEvent(type, { bubbles: true, isPrimary: true, button: 0, clientX: x, clientY: y });

    async function selectArea() {
      const rendered = await render('snapshot-1');
      const map = rendered.element.querySelector<HTMLElement>('.leaflet-container')!;
      rendered.element.querySelector<HTMLButtonElement>('button.area-select')!.click();
      rendered.fixture.detectChanges();
      map.dispatchEvent(pointer('pointerdown', 10, 10));
      map.dispatchEvent(pointer('pointermove', 110, 110));
      map.dispatchEvent(pointer('pointerup', 110, 110));
      rendered.fixture.detectChanges();
      await rendered.fixture.whenStable();
      return rendered;
    }
    const choice = (element: HTMLElement, label: string) =>
      [...element.querySelectorAll<HTMLButtonElement>('.area-choices button')].find((button) =>
        button.textContent?.includes(label),
      );

    it('has a button to select an area, which a drag then draws instead of moving the map', async () => {
      const { fixture, element } = await render('snapshot-1');
      const select = element.querySelector<HTMLButtonElement>('button.area-select')!;

      select.click();
      fixture.detectChanges();

      expect(select.getAttribute('aria-pressed')).toBe('true');
      expect(element.querySelector('.drawing-hint')?.textContent).toContain('Drag over an area');
    });

    it('offers to open the area drawn in 3D or to arrange it, once let go', async () => {
      const { element } = await selectArea();

      expect(choice(element, '3D')).toBeTruthy();
      expect(choice(element, 'Arrange')).toBeTruthy();
    });

    it('opens the area drawn in 3D', async () => {
      const { fixture, element } = await selectArea();
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

      choice(element, '3D')!.click();
      await fixture.whenStable();

      expect(navigate).toHaveBeenCalledWith(
        ['/snapshots', 'snapshot-1', 'area'],
        expect.objectContaining({
          queryParams: expect.objectContaining({ x0: expect.any(Number) }),
        }),
      );
    });

    it('opens the optimal arrangement of the area drawn', async () => {
      const { fixture, element } = await selectArea();
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

      choice(element, 'Arrange')!.click();
      await fixture.whenStable();

      expect(navigate).toHaveBeenCalledWith(
        ['/snapshots', 'snapshot-1', 'arrangement'],
        expect.anything(),
      );
    });

    it('lets go of the area drawn on Cancel, and of selecting', async () => {
      const { fixture, element } = await selectArea();

      choice(element, 'Cancel')!.click();
      fixture.detectChanges();

      expect(element.querySelector('.area-choices')).toBeNull();
      expect(element.querySelector('button.area-select')?.getAttribute('aria-pressed')).toBe(
        'false',
      );
    });

    it('offers nothing for a tap without a drag', async () => {
      const { fixture, element } = await render('snapshot-1');
      const map = element.querySelector<HTMLElement>('.leaflet-container')!;
      element.querySelector<HTMLButtonElement>('button.area-select')!.click();

      map.dispatchEvent(pointer('pointerdown', 10, 10));
      map.dispatchEvent(pointer('pointerup', 10, 10));
      fixture.detectChanges();

      expect(element.querySelector('.area-choices')).toBeNull();
    });
  });

  describe('a click while an area is being chosen', () => {
    async function whileChoosingAnArea(tab?: string) {
      const width = vi.spyOn(Element.prototype, 'clientWidth', 'get').mockReturnValue(800);
      const height = vi.spyOn(Element.prototype, 'clientHeight', 'get').mockReturnValue(600);
      onTestFinished(() => {
        width.mockRestore();
        height.mockRestore();
      });
      const rendered = await render('snapshot-1');
      if (tab) await rendered.open(tab);
      const { element, fixture } = rendered;
      const chooseAnArea = async () => {
        element.querySelector<HTMLButtonElement>('button.area-select')!.click();
        await fixture.whenStable();
      };
      const popup = () => element.querySelector('.leaflet-popup-content');
      return { ...rendered, chooseAnArea, popup };
    }
    const click = (target: Element, x = 0, y = 0) =>
      target.dispatchEvent(
        new MouseEvent('click', { bubbles: true, cancelable: true, clientX: x, clientY: y }),
      );

    it('opens no popup of a loose belt, which it opens once the choosing is over', async () => {
      const { element, chooseAnArea, popup } = await whileChoosingAnArea();
      const beltInTheMiddle = L.latLng(-200, 110);
      lastMapMade().setView(beltInTheMiddle, 0, { animate: false });
      await leafletDrewItsCanvas();
      const clickTheBelt = () =>
        click(element.querySelector('.leaflet-overlay-pane > canvas')!, 400, 300);
      await chooseAnArea();

      clickTheBelt();
      expect(popup()).toBeNull();

      await chooseAnArea();
      clickTheBelt();
      expect(popup()?.textContent).toContain('One end connected to nothing');
    });

    it("opens no popup of a pipe risk's mark", async () => {
      const { element, chooseAnArea, popup } = await whileChoosingAnArea('Pipe design');
      await chooseAnArea();

      click(element.querySelector('.design-risk')!);

      expect(popup()).toBeNull();
    });

    it('highlights no track', async () => {
      const { element, chooseAnArea } = await whileChoosingAnArea();
      await chooseAnArea();

      click(element.querySelector('path.track')!);

      expect(element.querySelectorAll('path.picked-track')).toHaveLength(0);
    });
  });

  it('opens the area dragged over with shift held in 3D', async () => {
    const { fixture, element } = await render('snapshot-1');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const map = element.querySelector<HTMLElement>('.leaflet-container')!;
    const at = (type: string, x: number, y: number) =>
      new MouseEvent(type, { bubbles: true, shiftKey: true, button: 0, clientX: x, clientY: y });

    map.dispatchEvent(
      new PointerEvent('pointerdown', { bubbles: true, shiftKey: true, button: 0 }),
    );
    map.dispatchEvent(at('mousedown', 10, 10));
    map.dispatchEvent(at('mousemove', 110, 110));
    map.dispatchEvent(at('mouseup', 110, 110));
    await fixture.whenStable();

    expect(navigate).toHaveBeenCalledWith(['/snapshots', 'snapshot-1', 'area'], expect.anything());
  });

  it('opens the optimal arrangement of the area dragged over with ctrl held', async () => {
    const { fixture, element } = await render('snapshot-1');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const map = element.querySelector<HTMLElement>('.leaflet-container')!;
    const at = (type: string, x: number, y: number) =>
      new MouseEvent(type, { bubbles: true, ctrlKey: true, button: 0, clientX: x, clientY: y });

    map.dispatchEvent(new PointerEvent('pointerdown', { bubbles: true, ctrlKey: true, button: 0 }));
    map.dispatchEvent(at('mousedown', 10, 10));
    map.dispatchEvent(at('mousemove', 110, 110));
    map.dispatchEvent(at('mouseup', 110, 110));
    await fixture.whenStable();

    expect(navigate).toHaveBeenCalledWith(
      ['/snapshots', 'snapshot-1', 'arrangement'],
      expect.objectContaining({
        queryParams: expect.objectContaining({ x0: expect.any(Number), y1: expect.any(Number) }),
      }),
    );
  });

  it('warns on the Info tab of recipes the catalog does not know and buildings the analysis leaves out', async () => {
    const { tabs } = await render('snapshot-1');

    const info = tabs.querySelector('.info')?.textContent ?? '';
    expect(info).toContain("Recipes the catalog doesn't know");
    expect(info).toContain('Recipe_Alternate_Mystery_C');
    expect(info).toContain('Buildings the analysis leaves out');
    expect(info).toMatch(/Build_SpaceElevator_C\s*×\s*1/);
  });

  it('says under the overview what the snapshot holds', async () => {
    const { tabs } = await render('snapshot-1');

    expect(tabs.querySelector('.info app-what-it-holds')?.textContent).toMatch(/2425\s*machines/);
  });

  describe('the Arrangements tab (asked 2026-11-25: the arrangement was reached only by drawing an area)', () => {
    it("lists the world's runs of the optimal arrangement, newest first, each summed up in a line", async () => {
      const { api, tabs, open } = await render('snapshot-1');

      await open('Arrangements');

      expect(api.invoke).toHaveBeenCalledWith(getArrangements, { world: 'Desert Start' });
      expect(names(tabs, '.arrangements .run .what')).toEqual([
        '6 × 6 · roads 4 · 4 · −34% · 1 not routed · Optimal',
        '6 × 6 · roads 4 · 4 · −34% · Optimal',
      ]);
      expect(tabs.querySelectorAll('.arrangements .run .when')).toHaveLength(2);
    });

    it('opens a run on the arrangement page', async () => {
      const { tabs, open } = await render('snapshot-1');

      await open('Arrangements');

      const first = tabs.querySelector<HTMLAnchorElement>('.arrangements a.run')!;
      expect(first.getAttribute('href')).toBe('/snapshots/snapshot-1/arrangement?run=run-2');
    });

    it('says how to arrange an area while the world has no runs', async () => {
      const { tabs, open } = await render('snapshot-1', null, undefined, undefined, []);

      await open('Arrangements');

      expect(tabs.querySelector('.arrangements')?.textContent).toMatch(
        /None yet\. Hold ctrl and drag over an area/,
      );
    });
  });

  it('lists its factories by name in the sidebar, not beside the map', async () => {
    const { element, tabs, open } = await render('snapshot-1');

    await open('Factories');

    expect(names(tabs, '.factories .factory-name')).toEqual(['Gone', 'Plastic', 'Rubber']);
    expect(element.querySelector('.factories')).toBeNull();
  });

  const factoryButton = (tabs: HTMLElement, name: string) =>
    [...tabs.querySelectorAll<HTMLButtonElement>('.factories button.factory-name')].find(
      (button) => button.textContent?.trim() === name,
    )!;

  it('marks the count clicked in the overview as shown, and lets go of it when a factory is picked', async () => {
    const { fixture, sidebar, tabs, open } = await render('snapshot-1');
    const starved = () =>
      [...tabs.querySelectorAll<HTMLElement>('.info mat-card')].find((card) =>
        card.textContent?.includes('starved'),
      )!;

    starved().click();
    await fixture.whenStable();
    await sidebar.whenStable();
    expect(starved().getAttribute('aria-pressed')).toBe('true');

    await open('Factories');
    factoryButton(tabs, 'Rubber').click();
    await open('Info');
    expect(starved().getAttribute('aria-pressed')).toBe('false');
  });

  it('highlights a factory picked in the list, and none once it is picked again', async () => {
    const { fixture, sidebar, tabs, open } = await render('snapshot-1');
    await open('Factories');
    const rubber = () => factoryButton(tabs, 'Rubber');

    rubber().click();
    await fixture.whenStable();
    await sidebar.whenStable();
    expect(names(tabs, '.factories .highlighted .factory-name')).toEqual(['Rubber']);

    rubber().click();
    await fixture.whenStable();
    await sidebar.whenStable();
    expect(names(tabs, '.factories .highlighted .factory-name')).toEqual([]);
  });

  const clickTheMap = async (
    element: HTMLElement,
    fixture: { whenStable: () => Promise<unknown> },
  ) => {
    element
      .querySelector<HTMLElement>('.leaflet-container')!
      .dispatchEvent(new MouseEvent('click', { bubbles: true, clientX: 5, clientY: 5 }));
    await fixture.whenStable();
  };

  it('lets go of the factory picked when the map is clicked anywhere else, so nothing is faded', async () => {
    const { fixture, sidebar, element, tabs, open } = await render('snapshot-1');
    await open('Factories');
    factoryButton(tabs, 'Rubber').click();
    await fixture.whenStable();

    await clickTheMap(element, fixture);
    await sidebar.whenStable();

    expect(names(tabs, '.factories .highlighted .factory-name')).toEqual([]);
  });

  it('lets go of the count shown when the map is clicked anywhere else', async () => {
    const { fixture, sidebar, element, tabs } = await render('snapshot-1');
    const starved = () =>
      [...tabs.querySelectorAll<HTMLElement>('.info mat-card')].find((card) =>
        card.textContent?.includes('starved'),
      )!;
    starved().click();
    await fixture.whenStable();

    await clickTheMap(element, fixture);
    await sidebar.whenStable();

    expect(starved().getAttribute('aria-pressed')).toBe('false');
  });

  it("opens the tooltip of a link's held-back machine, which offers to explain it (BR-A11)", async () => {
    const { element } = await render('snapshot-1', null, 'smelter-1');

    expect(element.querySelector('.leaflet-tooltip')?.textContent).toContain(
      'Click to explain why',
    );
  });

  it("gives a train platform its building's tooltip only while the rail layer doesn't show it", async () => {
    const { element } = await render('snapshot-1', null, 'platform-1');
    expect(element.querySelector('.leaflet-tooltip')).toBeNull();

    TestBed.resetTestingModule();
    const withoutRails = await render(
      'snapshot-1',
      null,
      'platform-1',
      undefined,
      undefined,
      { ...withASideTrack, holdsRails: false, tracks: [] },
      noRails,
    );
    expect(withoutRails.element.querySelector('.leaflet-tooltip')?.textContent).toContain(
      'Build_TrainDockingStation_C',
    );
  });

  it('offers no factory to highlight that cannot be traced', async () => {
    const { tabs, open } = await render('snapshot-1');
    await open('Factories');

    const gone = [
      ...tabs.querySelectorAll<HTMLButtonElement>('.factories button.factory-name'),
    ].find((button) => button.textContent?.trim() === 'Gone')!;
    expect(gone.disabled).toBe(true);
  });

  it("highlights a tapped building's factory in the list, and opens the factory's page at the second tap", async () => {
    vi.stubGlobal(
      'matchMedia',
      vi.fn((query: string) => ({
        matches: query === '(hover: none)',
        media: query,
        addListener: () => undefined,
        removeListener: () => undefined,
      })),
    );
    onTestFinished(() => void vi.unstubAllGlobals());
    const { fixture, tabs, open } = await render('snapshot-1', null, undefined, [
      {
        ...factory('f-1', 'Rubber'),
        machines: [
          { id: 'smelter-1', className: 'Build_SmelterMk1_C', recipe: null, owner: 'f-1' },
        ],
      },
      factory('f-2', 'Plastic'),
    ]);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const tapTheSmelter = async () => {
      const there: L.Layer[] = [];
      lastMapMade().eachLayer((layer) => {
        if (layer instanceof L.CircleMarker && layer.getLatLng().equals([0, 0])) there.push(layer);
      });
      there[0].fire('click', { originalEvent: new MouseEvent('click') });
      await fixture.whenStable();
    };

    await tapTheSmelter();
    await open('Factories');
    expect(names(tabs, '.factories .highlighted .factory-name')).toEqual(['Rubber']);
    expect(navigate).not.toHaveBeenCalled();

    await tapTheSmelter();
    expect(navigate).toHaveBeenCalledWith(['/snapshots', 'snapshot-1', 'factories', 'f-1']);
  });

  it('has no switches for colouring belts or hiding layers, and no factory drop-down', async () => {
    const { element } = await render('snapshot-1');

    expect(element.textContent).not.toContain('Colour belts by what they carry');
    expect(element.querySelector('.leaflet-control-layers')).toBeNull();
    expect(element.querySelector('mat-select')).toBeNull();
  });
});

describe("the game's map picture under the world map", () => {
  const art = {
    gameVersion: '1.2',
    x0: -1000,
    y0: -500,
    x1: 1000,
    y1: 500,
    tiles: [
      {
        column: 0,
        row: 0,
        x0: -1000,
        y0: -500,
        x1: 0,
        y1: 500,
        url: '/api/v1/catalog/map-art/tiles/0/0',
      },
      {
        column: 1,
        row: 0,
        x0: 0,
        y0: -500,
        x1: 1000,
        y1: 500,
        url: '/api/v1/catalog/map-art/tiles/1/0',
      },
    ],
  };
  const images = (element: HTMLElement) =>
    [...element.querySelectorAll('img.leaflet-image-layer')].map((image) =>
      image.getAttribute('src'),
    );

  it('lays each tile of the map art under the map, also with no snapshot loaded', async () => {
    const { element } = await render(undefined, art);

    expect(images(element)).toEqual([
      '/api/v1/catalog/map-art/tiles/0/0',
      '/api/v1/catalog/map-art/tiles/1/0',
    ]);
  });

  it("lays it under a snapshot's map too", async () => {
    const { element } = await render('snapshot-1', art);

    expect(images(element)).toHaveLength(2);
  });

  it('holds the map to the buildings beyond the picture too, on a second visit, when the picture is there before the world', async () => {
    const width = vi.spyOn(Element.prototype, 'clientWidth', 'get').mockReturnValue(800);
    const height = vi.spyOn(Element.prototype, 'clientHeight', 'get').mockReturnValue(600);
    onTestFinished(() => {
      width.mockRestore();
      height.mockRestore();
    });
    const firstVisit = await render('snapshot-1', art);
    await leafletDrewItsCanvas();
    firstVisit.fixture.destroy();

    const secondVisit = TestBed.createComponent(MapPage);
    secondVisit.componentRef.setInput('id', 'snapshot-1');
    await secondVisit.whenStable();

    const heldTo = lastMapMade().options.maxBounds;
    const liftBeyondThePicture = L.latLng(-200, 300);
    expect(heldTo).toBeInstanceOf(L.LatLngBounds);
    expect(heldTo instanceof L.LatLngBounds && heldTo.contains(liftBeyondThePicture)).toBe(true);
  });

  it('shows the map without a picture before the map art is imported', async () => {
    const { element } = await render();

    expect(images(element)).toEqual([]);
    expect(element.textContent).not.toContain("couldn't be loaded");
  });
});

describe('where the map opens, and who may move it after that', () => {
  const smeltery: FactoryTrace = {
    ...factory('f-1', 'Smeltery'),
    machines: [{ id: 'smelter-1', className: 'Build_SmelterMk1_C', recipe: null, owner: 'f-1' }],
  };
  const factoryPlace = L.latLng(0, 0);
  const linkedLift = L.latLng(-200, 300);
  const smallPicture = {
    gameVersion: '1.2',
    x0: -5000,
    y0: -5000,
    x1: 5000,
    y1: 5000,
    tiles: [],
  };

  beforeEach(() => {
    const width = vi.spyOn(Element.prototype, 'clientWidth', 'get').mockReturnValue(800);
    const height = vi.spyOn(Element.prototype, 'clientHeight', 'get').mockReturnValue(600);
    onTestFinished(() => {
      width.mockRestore();
      height.mockRestore();
    });
  });

  async function visit(
    link: { focus?: string; factory?: string },
    arrivingLate: readonly unknown[] = [],
    mapArt: unknown = null,
  ) {
    const first = await render('snapshot-1', mapArt, undefined, [smeltery]);
    await leafletDrewItsCanvas();
    first.fixture.destroy();
    const arrive = new Map<unknown, () => void>();
    const held = arrivingLate.map((fn) => ({
      fn,
      until: new Promise<void>((resolve) => arrive.set(fn, resolve)),
    }));
    const [answer, response] = [
      first.api.invoke.getMockImplementation()!,
      first.api.invoke$Response.getMockImplementation()!,
    ];
    const arrival = (fn: unknown) => held.find((late) => late.fn === fn)?.until;
    first.api.invoke.mockImplementation(async (fn) => {
      await arrival(fn);
      return answer(fn);
    });
    first.api.invoke$Response.mockImplementation(async (fn) => {
      await arrival(fn);
      return response(fn);
    });
    const fixture = TestBed.createComponent(MapPage);
    fixture.componentRef.setInput('id', 'snapshot-1');
    for (const [name, value] of Object.entries(link)) fixture.componentRef.setInput(name, value);
    const settled = async () => {
      for (let turn = 0; turn < 5; turn += 1) {
        await new Promise((done) => setTimeout(done, 0));
        TestBed.tick();
      }
      await new Promise((done) => setTimeout(done, 400));
    };
    await settled();
    const map = lastMapMade();
    return {
      arrives: async (fn: unknown) => {
        arrive.get(fn)!();
        await settled();
      },
      playerPansTo: async (place: L.LatLng) => {
        map.fire('dragstart');
        map.setView(place, map.getZoom(), { animate: false });
        await settled();
      },
      isAt: (place: L.LatLng) =>
        map.latLngToContainerPoint(place).distanceTo(map.getSize().divideBy(2)) < 2,
      shows: (place: L.LatLng) => map.getBounds().contains(place),
    };
  }

  it('stays where the player panned to when the analysis finishes', async () => {
    const { arrives, playerPansTo, isAt } = await visit({ factory: 'f-1' }, [analyseSnapshot]);
    expect(isAt(factoryPlace)).toBe(true);
    const elsewhere = L.latLng(-100, 100);
    await playerPansTo(elsewhere);

    await arrives(analyseSnapshot);

    expect(isAt(elsewhere)).toBe(true);
  });

  it("stays on the link's building when the link's factory arrives after it", async () => {
    const { arrives, isAt } = await visit({ factory: 'f-1', focus: 'lift-full' }, [traceFactories]);
    expect(isAt(linkedLift)).toBe(true);

    await arrives(traceFactories);

    expect(isAt(linkedLift)).toBe(true);
  });

  it('stays where the player panned to when the world of the link arrives after that', async () => {
    const { arrives, playerPansTo, isAt } = await visit({ focus: 'lift-full' }, [getWorldMap]);
    const elsewhere = L.latLng(-100, 100);
    await playerPansTo(elsewhere);

    await arrives(getWorldMap);

    expect(isAt(elsewhere)).toBe(true);
  });

  it('opens on a linked building beyond the map picture', async () => {
    const { shows } = await visit({ focus: 'lift-full' }, [], smallPicture);

    expect(shows(linkedLift)).toBe(true);
  });

  it('opens on a linked building beyond the map picture that was there before the world', async () => {
    const { arrives, shows } = await visit({ focus: 'lift-full' }, [getWorldMap], smallPicture);

    await arrives(getWorldMap);

    expect(shows(linkedLift)).toBe(true);
  });
});

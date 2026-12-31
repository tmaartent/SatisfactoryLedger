import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { Strength } from '../map/layers-by-tab';
import { Api } from '../../api/api';
import { getRailDesignRisks } from '../../api/fn/world/get-rail-design-risks';
import { getRails } from '../../api/fn/world/get-rails';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { MapRails } from '../../api/models/map-rails';
import { MapTrack } from '../../api/models/map-track';
import { RailsResponse } from '../../api/models/rails-response';
import { TrackResponse } from '../../api/models/track-response';
import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { linkTo } from '../area/see-in-3d';
import { removeMapWorkingAroundLeafletAnimations } from '../map/leaflet-animations-workaround';
import { noRails } from './rail-analysis';
import { RailsOnTheMap, railsOnTheMap } from './rails-on-the-map';

const maps: L.Map[] = [];

afterEach(() => {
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

const block = (id: string): TrackResponse => ({ id, block: 0, blockColour: 0, pathBlock: false });

const track = (id: string, from: number, to: number): MapTrack => ({
  id,
  railNetwork: 0,
  unused: false,
  lengthMetres: Math.abs(to - from),
  curve: [
    {
      location: { x: from, y: 0, z: 0 },
      arriveTangent: { x: to - from, y: 0, z: 0 },
      leaveTangent: { x: to - from, y: 0, z: 0 },
    },
    {
      location: { x: to, y: 0, z: 0 },
      arriveTangent: { x: to - from, y: 0, z: 0 },
      leaveTangent: { x: to - from, y: 0, z: 0 },
    },
  ],
});

const aSideTrack: MapRails = {
  tracks: [track('main', 0, 50), track('side', 50, 120)],
  signals: [
    {
      id: 'entry',
      kind: 'block',
      at: { x: 50, y: 0, z: 0 },
      towards: { x: 1, y: 0, z: 0 },
      twoWay: false,
    },
  ],
  stations: [],
  bufferStops: [],
};

const aStation: MapRails['stations'][number] = {
  id: 'station',
  name: 'Coal',
  from: { x: 0, y: 0, z: 0 },
  to: { x: 16, y: 0, z: 0 },
  building: {
    className: 'Build_TrainStation_C',
    position: { x: 8, y: 0, z: 0 },
    yaw: 0,
  },
  platforms: [],
};

const withASideTrack: RailsResponse = {
  holdsRails: true,
  tracks: [block('main'), block('side')],
  switches: [],
  trains: [],
  trainRisks: [],
  trainRiskKinds: [],
  trainRisksNotCheckedBecause: null,
};

const aDeadEnd: RailDesignRisksResponse = {
  risks: [
    {
      kind: 'deadEnd',
      site: 'trackEnd',
      sitsAt: 'side',
      tracks: ['side'],
      signalsInError: ['entry'],
      position: { x: 120, y: 0, z: 0 },
      numbers: [],
      unused: false,
      trains: [],
      signals: [],
      nearestStation: null,
    },
  ],
  kinds: [],
  notCheckedBecause: null,
};

interface Fit {
  bounds: L.LatLngBounds;
  margin: number;
  maxZoom?: number;
}

async function onAMap(
  rails: RailsResponse | Promise<RailsResponse> = withASideTrack,
  designRisks: RailDesignRisksResponse = aDeadEnd,
  shapes: MapRails = aSideTrack,
) {
  const answers = new Map<unknown, unknown>([
    [getRails, rails],
    [getRailDesignRisks, designRisks],
  ]);
  const api = {
    invoke$Response: vi.fn(async (fn: unknown) => ({ status: 200, body: await answers.get(fn) })),
  };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const params = signal<{ id: string } | undefined>({ id: 's1' });
  const openTab = signal<string | undefined>(undefined);
  const fits: Fit[] = [];
  const strengthOnTheTab = signal<Strength>('shown');
  const onTheMap: RailsOnTheMap = TestBed.runInInjectionContext(() =>
    railsOnTheMap(
      params,
      () => shapes,
      openTab,
      { highlight: (asked) => fits.push(asked) },
      () => (onTheMap.switchedOn() ? strengthOnTheTab() : 'hidden'),
    ),
  );
  const map = mapOnPage();
  onTheMap.attach(map);
  const settled = () => TestBed.inject(ApplicationRef).whenStable();
  if (rails instanceof Promise) TestBed.tick();
  else await settled();
  const element = map.getContainer();
  return { onTheMap, map, element, params, openTab, strengthOnTheTab, fits, answers, settled };
}

const trainRisk: TrainRiskResponse = {
  kind: 'doesNotFitAfterPathSignal',
  site: 'signal',
  sitsAt: 'entry',
  trains: ['coal'],
  tracks: ['main'],
  position: { x: 50, y: 0, z: 0 },
  numbers: [],
  heldUp: [],
  from: null,
  to: null,
  standing: {
    signal: 'entry',
    room: 20,
    stands: [{ track: 'main', from: 10, to: 50 }],
    tail: [],
    cars: [
      { id: 'l1', kind: 'locomotive', facesBackwards: false },
      { id: 'w1', kind: 'freightWagon', facesBackwards: false },
    ],
  },
};

const coalExpress: TrainResponse = {
  id: 'coal',
  name: 'Coal Express',
  length: 32,
  twoHeaded: false,
  cars: [
    { id: 'l1', kind: 'locomotive', facesBackwards: false },
    { id: 'w1', kind: 'freightWagon', facesBackwards: false },
  ],
  stops: [],
  legs: [
    {
      from: { station: 'mine', name: 'Coal Mine' },
      to: { station: 'works', name: 'Steel Works' },
      tracks: ['main'],
      blocks: [0],
      lengthMetres: 100,
      problem: null,
      problemText: null,
    },
  ],
  unpredictableLegs: [],
  riskIndexes: [0],
};

const withATrain: RailsResponse = {
  ...withASideTrack,
  trains: [coalExpress],
  trainRisks: [trainRisk],
};

describe('the rails on the map', () => {
  it('gives each train the risks it points at, a risk of several trains as one object', async () => {
    const waitCycle: TrainRiskResponse = {
      ...trainRisk,
      kind: 'waitCycle',
      trains: ['coal', 'ore'],
      standing: null,
    };
    const { onTheMap } = await onAMap({
      ...withASideTrack,
      trains: [
        { ...coalExpress, riskIndexes: [1, 0] },
        { ...coalExpress, id: 'ore', riskIndexes: [1] },
        { ...coalExpress, id: 'sand', riskIndexes: [] },
      ],
      trainRisks: [trainRisk, waitCycle],
    });

    const [coal, ore, sand] = onTheMap.trainReport()?.trains ?? [];
    expect(coal.risks).toEqual([waitCycle, trainRisk]);
    expect(ore.risks).toEqual([waitCycle]);
    expect(ore.risks[0]).toBe(coal.risks[0]);
    expect(sand.risks).toEqual([]);
  });

  it("draws the snapshot's tracks once it is on a map", async () => {
    const { element } = await onAMap();

    expect(element.querySelectorAll('path.track')).toHaveLength(2);
  });

  it('takes the tracks off the map while the rail layer is switched off', async () => {
    const { onTheMap, element, settled } = await onAMap();

    onTheMap.switchedOn.set(false);
    await settled();

    expect(element.querySelectorAll('path.track')).toHaveLength(0);
  });

  it('fades its tracks and signals where the open tab fades them, and leaves the platforms to the buildings then', async () => {
    const { onTheMap, map, element, strengthOnTheTab, settled } = await onAMap();
    const track = element.querySelector('path.track');
    const opacities = () =>
      ['path.track', '.signal'].map(
        (drawn) =>
          element.querySelector(drawn)?.closest<HTMLElement>('.leaflet-pane')?.style.opacity,
      );
    expect(opacities()).toEqual(['', '']);

    strengthOnTheTab.set('faded');
    await settled();
    expect(opacities()).toEqual(['0.15', '0.15']);
    expect(element.querySelector('path.track')).toBe(track);
    expect(map.getPane('markerPane')?.style.opacity).toBe('');
    expect(onTheMap.showsPlatforms()).toBe(false);

    strengthOnTheTab.set('shown');
    await settled();
    expect(opacities()).toEqual(['', '']);
    expect(onTheMap.showsPlatforms()).toBe(true);
  });

  it('draws the signals of the rail design risks in error', async () => {
    const { element } = await onAMap();

    expect(element.querySelectorAll('.signal.in-error')).toHaveLength(1);
  });

  it('names the signal error in the tooltip of a signal in error, by its rail design risk', async () => {
    const deadEnd = {
      kind: 'deadEnd' as const,
      title: 'Dead end',
      summary: '',
      source: '',
      sourceUrl: '',
      order: 'stopsTrains' as const,
      count: 1,
      notCheckedBecause: null,
    };
    const { map } = await onAMap(withASideTrack, { ...aDeadEnd, kinds: [deadEnd] });
    const tooltips: string[] = [];
    map.eachLayer((layer) => {
      const content = layer.getTooltip()?.getContent();
      if (typeof content === 'string') tooltips.push(content);
    });

    expect(tooltips.find((tooltip) => tooltip.includes('Block signal'))).toContain(
      'Dead end: see Rail design',
    );
  });

  it('shows the platforms on the rail layer only while it is on and the snapshot holds the rails', async () => {
    const { onTheMap, settled } = await onAMap();

    expect(onTheMap.holdsRails()).toBe(true);
    expect(onTheMap.showsPlatforms()).toBe(true);
    onTheMap.switchedOn.set(false);
    await settled();
    expect(onTheMap.showsPlatforms()).toBe(false);
  });

  it("says a snapshot imported before rails were read doesn't hold them, offers the tabs that say so, and shows no platforms", async () => {
    const { onTheMap } = await onAMap(
      { ...withASideTrack, holdsRails: false, tracks: [] },
      aDeadEnd,
      noRails,
    );

    expect(onTheMap.railsNotRead()).toBe(true);
    expect(onTheMap.offersTabs()).toBe(true);
    expect(onTheMap.holdsRails()).toBe(false);
    expect(onTheMap.showsPlatforms()).toBe(false);
  });

  it('offers no toggle, key or tabs in a world without a track or a train station', async () => {
    const { onTheMap } = await onAMap({ ...withASideTrack, tracks: [] }, aDeadEnd, noRails);

    expect(onTheMap.holdsRails()).toBe(false);
    expect(onTheMap.offersTabs()).toBe(false);
    expect(onTheMap.railsNotRead()).toBe(false);
  });

  it('offers them in a world with only a train station', async () => {
    const { onTheMap } = await onAMap({ ...withASideTrack, tracks: [] }, aDeadEnd, {
      ...noRails,
      stations: [aStation],
    });

    expect(onTheMap.holdsRails()).toBe(true);
    expect(onTheMap.offersTabs()).toBe(true);
  });
});

describe('a clicked track on the map', () => {
  const click = (element: Element) =>
    element.dispatchEvent(new MouseEvent('click', { bubbles: true }));

  it('is highlighted alone beneath the tracks, until another track or the map is clicked', async () => {
    const { element, map } = await onAMap();
    const [main, side] = element.querySelectorAll('path.track');
    const highlighted = () => [...element.querySelectorAll('path.picked-track')];

    click(main);
    expect(highlighted().map((line) => line.getAttribute('d'))).toEqual([main.getAttribute('d')]);
    expect(highlighted()[0].getAttribute('stroke')).toBe('#ffeb3b');
    expect(highlighted()[0].previousElementSibling).toBeNull();

    click(side);
    expect(highlighted().map((line) => line.getAttribute('d'))).toEqual([side.getAttribute('d')]);

    click(map.getContainer());
    expect(highlighted()).toHaveLength(0);
  });
});

describe('the tracks on the map before their blocks are worked out', () => {
  it('draws the tracks in the neutral rail colour and says the blocks are being worked out', async () => {
    const { onTheMap, element } = await onAMap(new Promise<RailsResponse>(() => undefined));

    expect(onTheMap.holdsRails()).toBe(true);
    expect(onTheMap.blocksLegend()).toBe('Blocks: being worked out');
    expect(
      [...element.querySelectorAll('path.track')].map((path) => path.getAttribute('stroke')),
    ).toEqual(['#9e9e9e', '#9e9e9e']);
  });

  it('colours the tracks by block once the blocks are in', async () => {
    let answer: (rails: RailsResponse) => void = () => undefined;
    const { onTheMap, element, settled } = await onAMap(
      new Promise<RailsResponse>((resolve) => (answer = resolve)),
    );

    answer({ ...withASideTrack, tracks: [block('main'), { ...block('side'), blockColour: 1 }] });
    await settled();

    expect(onTheMap.blocksLegend()).toBeNull();
    expect(
      [...element.querySelectorAll('path.track')].map((path) => path.getAttribute('stroke')),
    ).toEqual(['#42a5f5', '#66bb6a']);
  });

  it('keeps the tracks neutral with the reason when working out the rails failed', async () => {
    const failed = Promise.reject(new Error('A track bent backwards'));
    failed.catch(() => undefined);
    const { onTheMap, element, settled } = await onAMap(failed);
    await settled();

    expect(onTheMap.blocksLegend()).toBe('Blocks: not worked out, A track bent backwards');
    expect(element.querySelectorAll('path.track.neutral')).toHaveLength(2);
  });
});

describe('a picked rail design risk on the map (BR-A26)', () => {
  it('is highlighted while the Rail design tab is open, and the map fits it', async () => {
    const { onTheMap, element, openTab, fits, settled } = await onAMap();

    openTab.set('rail-design');
    onTheMap.choice.pickedDesignRisk.set(aDeadEnd.risks[0]);
    await settled();

    expect(element.querySelectorAll('.picked-risk')).toHaveLength(1);
    expect(element.querySelector('.picked-risk-place')).not.toBeNull();
    expect(fits.at(-1)?.maxZoom).toBe(1);
  });

  it('is no longer highlighted when another tab opens, and is still picked on coming back', async () => {
    const { onTheMap, element, openTab, settled } = await onAMap();

    openTab.set('rail-design');
    onTheMap.choice.pickedDesignRisk.set(aDeadEnd.risks[0]);
    await settled();
    openTab.set('trains');
    await settled();
    expect(element.querySelector('.picked-risk')).toBeNull();
    openTab.set('rail-design');
    await settled();
    expect(element.querySelectorAll('.picked-risk')).toHaveLength(1);
  });

  it("is let go of when a new snapshot's rail design risks load", async () => {
    const { onTheMap, params, settled } = await onAMap();

    onTheMap.choice.pickedDesignRisk.set(aDeadEnd.risks[0]);
    params.set({ id: 's2' });
    await settled();

    expect(onTheMap.choice.pickedDesignRisk()).toBeNull();
  });
});

describe('the rail design risks on unused rail networks on the map (BR-A26)', () => {
  const onAnUnusedNetwork: RailDesignRisksResponse = {
    ...aDeadEnd,
    risks: [{ ...aDeadEnd.risks[0], unused: true }],
  };

  it("doesn't draw their signals in error while they are hidden, and draws them once shown", async () => {
    const { onTheMap, element, settled } = await onAMap(withASideTrack, onAnUnusedNetwork);

    expect(onTheMap.choice.showUnusedDesignRisks()).toBe(false);
    expect(element.querySelector('.signal.in-error')).toBeNull();
    onTheMap.choice.showUnusedDesignRisks.set(true);
    await settled();
    expect(element.querySelectorAll('.signal.in-error')).toHaveLength(1);
  });

  it('lets go of a picked risk that hiding them again hides', async () => {
    const { onTheMap, settled } = await onAMap(withASideTrack, onAnUnusedNetwork);

    onTheMap.choice.showUnusedDesignRisks.set(true);
    onTheMap.choice.pickedDesignRisk.set(onAnUnusedNetwork.risks[0]);
    await settled();
    onTheMap.choice.showUnusedDesignRisks.set(false);
    await settled();

    expect(onTheMap.choice.pickedDesignRisk()).toBeNull();
  });

  it('keeps a picked risk on a used network when hiding them again', async () => {
    const { onTheMap, settled } = await onAMap();

    onTheMap.choice.showUnusedDesignRisks.set(true);
    onTheMap.choice.pickedDesignRisk.set(aDeadEnd.risks[0]);
    await settled();
    onTheMap.choice.showUnusedDesignRisks.set(false);
    await settled();

    expect(onTheMap.choice.pickedDesignRisk()).toBe(aDeadEnd.risks[0]);
  });
});

describe('a chosen train on the map', () => {
  it("fits the map to the chosen train's route", async () => {
    const { onTheMap, fits, settled } = await onAMap(withATrain);

    onTheMap.choice.chosen.set('coal');
    await settled();

    expect(fits).toHaveLength(1);
    expect(fits[0].bounds.getEast()).toBe(50);
  });

  it('highlights a picked train risk while the Trains tab is open, drawing the standing the risk carries', async () => {
    const { onTheMap, element, openTab, fits, settled } = await onAMap(withATrain);

    openTab.set('trains');
    onTheMap.choice.chosen.set('coal');
    await settled();
    onTheMap.choice.pickedRisk.set(trainRisk);
    await settled();

    expect(element.querySelectorAll('.picked-risk')).toHaveLength(1);
    expect(element.querySelectorAll('.standing-car')).toHaveLength(2);
    expect(fits.at(-1)?.maxZoom).toBe(3);
  });

  it("highlights only the open tab's pick", async () => {
    const { onTheMap, element, openTab, settled } = await onAMap(withATrain);

    onTheMap.choice.chosen.set('coal');
    await settled();
    onTheMap.choice.pickedRisk.set(trainRisk);
    onTheMap.choice.pickedDesignRisk.set(aDeadEnd.risks[0]);
    openTab.set('rail-design');
    await settled();

    expect(element.querySelectorAll('.standing-car')).toHaveLength(0);
    expect(element.querySelector('.picked-risk-place')).not.toBeNull();
  });

  it('lets go of the picked train risk when another train is chosen', async () => {
    const { onTheMap, settled } = await onAMap(withATrain);

    onTheMap.choice.chosen.set('coal');
    await settled();
    onTheMap.choice.pickedRisk.set(trainRisk);
    onTheMap.choice.chosen.set(null);
    await settled();

    expect(onTheMap.choice.pickedRisk()).toBeNull();
  });
});

describe('a rail layer that was switched off', () => {
  it('is switched on by a picked rail design risk, with its tracks', async () => {
    const { onTheMap, element, openTab, settled } = await onAMap();
    openTab.set('rail-design');
    onTheMap.switchedOn.set(false);
    await settled();

    onTheMap.choice.pickedDesignRisk.set(aDeadEnd.risks[0]);
    await settled();

    expect(onTheMap.switchedOn()).toBe(true);
    expect(element.querySelectorAll('path.track')).toHaveLength(2);
  });

  it('is switched on by a picked train risk, with its tracks', async () => {
    const { onTheMap, element, openTab, settled } = await onAMap(withATrain);
    openTab.set('trains');
    onTheMap.choice.chosen.set('coal');
    onTheMap.switchedOn.set(false);
    await settled();

    onTheMap.choice.pickedRisk.set(trainRisk);
    await settled();

    expect(onTheMap.switchedOn()).toBe(true);
    expect(element.querySelectorAll('path.track')).toHaveLength(2);
  });
});

describe('See in 3D from a picked rail risk on the map', () => {
  it('links the picked rail design risk to the area around it, and nothing while none is picked', async () => {
    const { onTheMap, settled } = await onAMap();

    expect(onTheMap.choice.designRiskIn3d()).toBeNull();
    onTheMap.choice.pickedDesignRisk.set(aDeadEnd.risks[0]);
    await settled();

    expect(onTheMap.choice.designRiskIn3d()).toEqual(
      linkTo({ snapshot: 's1', railDesignRisk: aDeadEnd.risks[0] }),
    );
  });

  it("links the picked train risk with its train, and nothing once it's let go of", async () => {
    const { onTheMap, settled } = await onAMap(withATrain);

    onTheMap.choice.chosen.set('coal');
    await settled();
    onTheMap.choice.pickedRisk.set(trainRisk);
    expect(onTheMap.choice.riskIn3d()).toEqual(
      linkTo({ snapshot: 's1', trainRisk, train: 'coal' }),
    );

    onTheMap.choice.chosen.set(null);
    expect(onTheMap.choice.riskIn3d()).toBeNull();
  });
});

import { Locator, Page } from '@playwright/test';

import { pipes, rails as railWorld, snapshot } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import {
  evidence,
  expect,
  pages,
  phone,
  mapStoppedMoving,
  tabLiesOverPage,
  test,
  touch,
  whole,
} from './test';

const tracks = (page: Page) => page.locator('.leaflet-rails-pane path.track');

const hatching = (page: Page) => page.locator('.leaflet-rails-pane path.path-block-hatching');

const signal = (page: Page, kind: 'block' | 'path') =>
  page.locator(`.leaflet-marker-pane .signal.${kind}-signal`);

const toggle = (page: Page) => page.getByRole('button', { name: 'Rail layer' });

const OtherNetworkDashes = '6 4';

const LeafletZoomAnimation = 300;

const LegendGap = 16;

const EmptyCorner = 20;

const EmptySpotTries = 6;

const LeafletHoverThrottle = 50;

const marker = (page: Page, kind: string) => page.locator(`.leaflet-rails-pane path.${kind}`);

const freightPlatform = 'Persistent_Level:PersistentLevel.Build_TrainDockingStation_C_2147427754';

const theRowsFreeEnd = { x: 2519, y: -1908, z: 41 };

async function clearOfTheLegendAndTheFocus(page: Page, row: Locator): Promise<void> {
  const legend = await page.locator('.legend').boundingBox();
  const map = (await page.locator('.map').boundingBox())!;
  const left = Math.min(
    ...(await row.evaluateAll((paths) => paths.map((path) => path.getBoundingClientRect().x))),
  );
  if (legend && left <= legend.x + legend.width) {
    const [x, y] = [map.x + map.width / 2, map.y + map.height / 4];
    await page.mouse.move(x, y);
    await page.mouse.down();
    await page.mouse.move(x + legend.x + legend.width - left + LegendGap, y, { steps: 5 });
    await page.mouse.up();
    await page.waitForTimeout(LeafletZoomAnimation);
  }
  const [x, y] = await nothingDrawnAt(page, map);
  await page.mouse.click(x, y);
  await expect(page.locator('.leaflet-tooltip')).toHaveCount(0);
}

async function nothingDrawnAt(
  page: Page,
  map: { x: number; y: number; width: number; height: number },
): Promise<[number, number]> {
  const across = Array.from({ length: EmptySpotTries }, (_, i) => i / (EmptySpotTries - 1));
  const spots = across.flatMap((down) =>
    across.map((left): [number, number] => [
      map.x + map.width - EmptyCorner - left * (map.width - 2 * EmptyCorner),
      map.y + map.height - EmptyCorner - down * (map.height - 2 * EmptyCorner),
    ]),
  );
  for (const [x, y] of spots) {
    await page.mouse.move(x, y);
    await page.waitForTimeout(LeafletHoverThrottle);
    const empty = await page.evaluate(
      ([x, y]) => {
        const under = document.elementFromPoint(x, y);
        return (
          !!under?.closest('.leaflet-container') &&
          !under.closest('.leaflet-control-container, .legend, .leaflet-tooltip') &&
          !under.classList.contains('leaflet-interactive') &&
          !under.closest('.leaflet-marker-icon')
        );
      },
      [x, y],
    );
    if (empty) return [x, y];
  }
  throw new Error('No spot on the map with nothing drawn at it');
}

async function withABufferStopAndASwitch(page: Page): Promise<void> {
  const rails = `/api/v1/world/snapshots/${snapshot}/rails`;
  const answers: Record<string, { body: unknown }> = recorded.answers;
  const body: { bufferStops: unknown[]; switches: unknown[] } = JSON.parse(
    JSON.stringify(answers[`GET ${rails}`].body),
  );
  body.bufferStops = [
    {
      id: 'Persistent_Level:PersistentLevel.Build_RailroadEndStop_C_1',
      at: theRowsFreeEnd,
      towards: { x: -1, y: 0, z: 0 },
    },
  ];
  body.switches = [{ at: { x: 2583, y: -1908, z: 41 }, tracks: 2 }];
  await page.route(`**${rails}`, (route) => route.fulfill({ json: body }));
}

const fluidPlatform =
  'Persistent_Level:PersistentLevel.Build_TrainDockingStationLiquid_C_2147380559';

const pathBlockTrack =
  'Persistent_Level:PersistentLevel.Build_RailroadTrackIntegrated_C_2147290407';

const whereTheStationsTracksMeet = { x: -3167.68, y: -1231.53, z: -16.11 };

async function withSignalsAtAStation(page: Page): Promise<void> {
  const rails = `/api/v1/world/snapshots/${pipes}/rails`;
  const answers: Record<string, { body: unknown }> = recorded.answers;
  const body: {
    tracks: { id: string; block: number; blockColour: number; pathBlock: boolean }[];
    signals: unknown[];
  } = JSON.parse(JSON.stringify(answers[`GET ${rails}`].body));
  Object.assign(
    body.tracks.find((track) => track.id === pathBlockTrack)!,
    {
      block: 3,
      blockColour: 1,
      pathBlock: true,
    },
  );
  body.signals = [
    {
      id: 'Persistent_Level:PersistentLevel.Build_RailroadPathSignal_C_1',
      kind: 'path',
      twoWay: true,
      at: whereTheStationsTracksMeet,
      towards: { x: -1, y: 0, z: 0 },
    },
    {
      id: 'Persistent_Level:PersistentLevel.Build_RailroadBlockSignal_C_1',
      kind: 'block',
      twoWay: true,
      at: whereTheStationsTracksMeet,
      towards: { x: 1, y: 0, z: 0 },
    },
  ];
  await page.route(`**${rails}`, (route) => route.fulfill({ json: body }));
}

const station = (id: string) => `Persistent_Level:PersistentLevel.Build_TrainStation_C_${id}`;

const noNumbers: { name: string; value: number; unit: string }[] = [];

const nobody: string[] = [];

const trainRisk = (
  train: string,
  kind:
    | 'noPath'
    | 'stationUnreachableWithSignals'
    | 'doesNotFitAfterPathSignal'
    | 'doesNotFitInPassingLane'
    | 'longerThanItsPlatforms'
    | 'trainStationOnAThroughLine',
  [fromName, from]: [string, string],
  [toName, to]: [string, string],
  tracks: string[],
) => ({
  kind,
  trains: [`Persistent_Level:PersistentLevel.BP_Train_C_${train}`],
  from: { station: station(from), name: fromName },
  to: { station: station(to), name: toName },
  site: 'station',
  sitsAt: station(to),
  tracks,
  position: { x: -3215.4, y: -1150, z: -16.11 },
  numbers: noNumbers,
  heldUp: nobody,
});

const waitCycle = (trains: string[], tracks: string[]) => ({
  kind: 'waitCycle',
  trains: trains.map((train) => `Persistent_Level:PersistentLevel.BP_Train_C_${train}`),
  from: null,
  to: null,
  site: 'blocks',
  sitsAt: tracks[0],
  tracks,
  position: { x: -3210.2, y: -1150, z: -16.11 },
  numbers: [
    { name: 'blocks', unit: 'pieces', value: tracks.length },
    { name: 'trains', unit: 'pieces', value: trains.length },
  ],
  heldUp: [],
});

const timmersdalaOnAThroughLine = () => ({
  ...trainRisk(
    '1',
    'trainStationOnAThroughLine',
    ['Timmersdala', '2147290408'],
    ['Tilburg', '2147384129'],
    [integrated('2147384128')],
  ),
  trains: ['1', '3'].map((train) => `Persistent_Level:PersistentLevel.BP_Train_C_${train}`),
  heldUp: ['Persistent_Level:PersistentLevel.BP_Train_C_3'],
});

const fluidExpressAndLongHaulWaitCycle = () =>
  waitCycle(['1', '3'], [integrated('2147380557'), longHaulTrack(11), longHaulTrack(12)]);

const longHaulRoom = (
  kind: 'doesNotFitAfterPathSignal' | 'doesNotFitInPassingLane',
  track: number,
  signal: string,
  x: number,
  room: number,
) => ({
  ...trainRisk(
    '3',
    kind,
    ['Tilburg', '2147384129'],
    ['Skövde', '2147406283'],
    [longHaulTrack(track)],
  ),
  site: 'signal',
  sitsAt: `Persistent_Level:PersistentLevel.Build_RailroadBlockSignal_C_${signal}`,
  position: { x, y: -1150, z: -16.11 },
  numbers: [
    { name: 'train length', value: 32, unit: 'm' },
    { name: 'room', value: room, unit: 'm' },
  ],
});

const vehicle = (id: string, kind: 'locomotive' | 'freightWagon', facesBackwards = false) => ({
  id: `Persistent_Level:PersistentLevel.BP_${kind === 'locomotive' ? 'Locomotive' : 'FreightWagon'}_C_${id}`,
  kind,
  facesBackwards,
});

const longHaulVehicles = [vehicle('7', 'locomotive'), vehicle('8', 'freightWagon')];

const integrated = (id: string) =>
  `Persistent_Level:PersistentLevel.Build_RailroadTrackIntegrated_C_${id}`;

const longHaulBlocks = 15;

const longHaulTrack = (i: number) =>
  `Persistent_Level:PersistentLevel.Build_RailroadTrack_C_${i + 1}`;

const longHaulTrackLength = (i: number) => (i % 3 === 0 ? 12 : 6);

function longHaulLine(): unknown[] {
  const y = -1150;
  let x = -3215;
  return Array.from({ length: longHaulBlocks }, (_, i) => {
    const length = longHaulTrackLength(i);
    const point = (at: number) => ({
      location: { x: at, y, z: -16.11 },
      arriveTangent: { x: length, y: 0, z: 0 },
      leaveTangent: { x: length, y: 0, z: 0 },
    });
    const track = {
      id: longHaulTrack(i),
      railNetwork: 3,
      block: 3 + i,
      blockColour: i % 8,
      pathBlock: i % 5 === 2,
      lengthMetres: length,
      curve: [point(x), point(x + length)],
    };
    x += length;
    return track;
  });
}

async function withTrains(page: Page): Promise<void> {
  const rails = `/api/v1/world/snapshots/${pipes}/rails`;
  const answers: Record<string, { body: unknown }> = recorded.answers;
  const body: { tracks: unknown[]; trains: unknown[] } = JSON.parse(
    JSON.stringify(answers[`GET ${rails}`].body),
  );
  body.tracks.push(...longHaulLine());
  body.trains = [
    {
      id: 'Persistent_Level:PersistentLevel.BP_Train_C_1',
      name: 'Fluid Express',
      length: 80,
      twoHeaded: true,
      vehicles: [
        vehicle('1', 'locomotive'),
        vehicle('2', 'freightWagon'),
        vehicle('3', 'freightWagon'),
        vehicle('4', 'freightWagon'),
        vehicle('5', 'locomotive', true),
      ],
      stops: [
        { trainStation: { station: station('2147290408'), name: 'Timmersdala' } },
        { trainStation: { station: station('2147384129'), name: 'Tilburg' } },
        { trainStation: { station: station('2147406283'), name: 'Skövde' } },
      ],
      legs: [
        {
          from: { station: station('2147290408'), name: 'Timmersdala' },
          to: { station: station('2147384129'), name: 'Tilburg' },
          tracks: [
            integrated('2147290407'),
            integrated('2147287543'),
            integrated('2147384128'),
            integrated('2147380557'),
          ],
          blocks: [0, 1],
        },
      ],
      unpredictableLegs: [
        {
          from: { station: station('2147384129'), name: 'Tilburg' },
          to: { station: station('2147406283'), name: 'Skövde' },
          why: 'equalRoutes',
        },
        {
          from: { station: station('2147406283'), name: 'Skövde' },
          to: { station: station('2147290408'), name: 'Timmersdala' },
          why: 'noWay',
        },
      ],
      risks: [
        trainRisk(
          '1',
          'noPath',
          ['Skövde', '2147406283'],
          ['Timmersdala', '2147290408'],
          [integrated('2147290407')],
        ),
        fluidExpressAndLongHaulWaitCycle(),
        {
          ...trainRisk(
            '1',
            'longerThanItsPlatforms',
            ['Timmersdala', '2147290408'],
            ['Tilburg', '2147384129'],
            [integrated('2147384128')],
          ),
          numbers: [
            { name: 'train length', value: 80, unit: 'm' },
            { name: 'station length', value: 48, unit: 'm' },
          ],
        },
        timmersdalaOnAThroughLine(),
      ],
      riskCount: 4,
      afterPathBlocks: [],
      inPassingLanes: [],
    },
    {
      id: 'Persistent_Level:PersistentLevel.BP_Train_C_2',
      name: 'Shunter',
      length: 16,
      twoHeaded: false,
      vehicles: [vehicle('6', 'locomotive', true)],
      stops: [{ trainStation: { station: station('2147406283'), name: 'Skövde' } }],
      legs: [],
      unpredictableLegs: [],
      risks: [],
      riskCount: 0,
      afterPathBlocks: [],
      inPassingLanes: [],
    },
    {
      id: 'Persistent_Level:PersistentLevel.BP_Train_C_3',
      name: 'Long Haul',
      length: 32,
      twoHeaded: false,
      vehicles: longHaulVehicles,
      stops: [
        { trainStation: { station: station('2147384129'), name: 'Tilburg' } },
        { trainStation: { station: station('2147406283'), name: 'Skövde' } },
      ],
      legs: [
        {
          from: { station: station('2147384129'), name: 'Tilburg' },
          to: { station: station('2147406283'), name: 'Skövde' },
          tracks: Array.from({ length: longHaulBlocks }, (_, i) => longHaulTrack(i)),
          blocks: Array.from({ length: longHaulBlocks }, (_, i) => 3 + i),
        },
      ],
      unpredictableLegs: [
        {
          from: { station: station('2147406283'), name: 'Skövde' },
          to: { station: station('2147384129'), name: 'Tilburg' },
          why: 'noWay',
        },
      ],
      risks: [
        trainRisk(
          '3',
          'noPath',
          ['Skövde', '2147406283'],
          ['Tilburg', '2147384129'],
          [integrated('2147384128')],
        ),
        trainRisk(
          '3',
          'stationUnreachableWithSignals',
          ['Tilburg', '2147384129'],
          ['Skövde', '2147406283'],
          [longHaulTrack(9)],
        ),
        timmersdalaOnAThroughLine(),
        fluidExpressAndLongHaulWaitCycle(),
        longHaulRoom('doesNotFitAfterPathSignal', 3, '1', -3191, 12),
        longHaulRoom('doesNotFitInPassingLane', 13, '4', -3107, 6),
        longHaulRoom('doesNotFitInPassingLane', 11, '3', -3125, 12),
      ],
      riskCount: 7,
      afterPathBlocks: [
        {
          signal: 'Persistent_Level:PersistentLevel.Build_RailroadBlockSignal_C_1',
          room: 12,
          stands: [{ track: longHaulTrack(3), from: 0, to: 12 }],
          tail: [
            { track: longHaulTrack(2), from: 0, to: 6 },
            { track: longHaulTrack(1), from: 0, to: 6 },
            { track: longHaulTrack(0), from: 4, to: 12 },
          ],
          vehicles: longHaulVehicles,
        },
        {
          signal: 'Persistent_Level:PersistentLevel.Build_RailroadBlockSignal_C_2',
          room: 40,
          stands: [{ track: longHaulTrack(8), from: 0, to: 6 }],
          tail: [],
          vehicles: longHaulVehicles,
        },
      ],
      inPassingLanes: [
        {
          signal: 'Persistent_Level:PersistentLevel.Build_RailroadBlockSignal_C_4',
          room: 6,
          stands: [{ track: longHaulTrack(13), from: 0, to: 6 }],
          tail: [
            { track: longHaulTrack(12), from: 0, to: 12 },
            { track: longHaulTrack(11), from: 0, to: 6 },
            { track: longHaulTrack(10), from: 0, to: 6 },
            { track: longHaulTrack(9), from: 10, to: 12 },
          ],
          vehicles: longHaulVehicles,
        },
        {
          signal: 'Persistent_Level:PersistentLevel.Build_RailroadBlockSignal_C_3',
          room: 12,
          stands: [
            { track: longHaulTrack(11), from: 0, to: 6 },
            { track: longHaulTrack(10), from: 0, to: 6 },
          ],
          tail: [
            { track: longHaulTrack(9), from: 0, to: 12 },
            { track: longHaulTrack(8), from: 0, to: 6 },
            { track: longHaulTrack(7), from: 4, to: 6 },
          ],
          vehicles: longHaulVehicles,
        },
      ],
    },
  ];
  await page.route(`**${rails}`, (route) => route.fulfill({ json: body }));
}

const trainsTab = (page: Page) => page.locator('app-trains-tab');

const routeOutline = (page: Page) => page.locator('.leaflet-rails-pane path.route-outline');

const standingCars = (page: Page) => page.locator('.leaflet-rails-standing-pane path.standing-car');

const standingTrainLabel = (page: Page) => page.locator('.standing-train-label');

async function expectStandingTrain(page: Page, cars: string[], sticksOut: string): Promise<void> {
  await expect(standingCars(page)).toHaveCount(cars.length);
  expect(
    await standingCars(page).evaluateAll((paths) =>
      paths.map((path) =>
        ['locomotive', 'wagon', 'outside'].find((kind) => path.classList.contains(kind)),
      ),
    ),
  ).toEqual(cars);
  expect(
    await standingCars(page)
      .and(page.locator('.outside'))
      .evaluateAll((paths) => [...new Set(paths.map((path) => path.getAttribute('stroke')))]),
  ).toEqual(['#e53935']);
  await expect(standingTrainLabel(page)).toHaveCount(1);
  await expect(standingTrainLabel(page)).toHaveText(sticksOut);
  const width = async () => {
    const boxes = await standingCars(page).evaluateAll((paths) =>
      paths.map((path) => path.getBoundingClientRect()),
    );
    return Math.max(...boxes.map((box) => box.right)) - Math.min(...boxes.map((box) => box.left));
  };
  await expect(async () => {
    const before = await width();
    await page.waitForTimeout(LeafletZoomAnimation);
    expect(await width()).toEqual(before);
  }).toPass();
  expect(await width()).toBeGreaterThan(200);
}

async function lowerTheSheetAsShrinkingContentDoes(page: Page): Promise<void> {
  await page
    .locator('app-sidebar .tab')
    .evaluate((tab: HTMLElement) => (tab.style.height = '15dvh'));
}

const RoundingPixel = 1;

const CentredWithin = 4;

async function expectWholeRouteInView(page: Page): Promise<{ top: number; bottom: number }> {
  const box = () =>
    page.locator('.leaflet-rails-pane').evaluate((pane) => {
      const route = [...pane.querySelectorAll('path.route-outline')].map((path) =>
        path.getBoundingClientRect(),
      );
      return [
        Math.min(...route.map((rect) => rect.left)),
        Math.min(...route.map((rect) => rect.top)),
        Math.max(...route.map((rect) => rect.right)),
        Math.max(...route.map((rect) => rect.bottom)),
      ];
    });
  await expect(async () => {
    const before = await box();
    await page.waitForTimeout(LeafletZoomAnimation);
    expect(await box()).toEqual(before);
  }).toPass();
  const [left, top, right, bottom] = await box();
  const map = (await page.locator('.map').boundingBox())!;
  expect(left).toBeGreaterThanOrEqual(map.x - RoundingPixel);
  expect(top).toBeGreaterThanOrEqual(map.y - RoundingPixel);
  expect(right).toBeLessThanOrEqual(map.x + map.width + RoundingPixel);
  expect(bottom).toBeLessThanOrEqual(map.y + map.height + RoundingPixel);
  return { top, bottom };
}

async function panAway(page: Page): Promise<void> {
  const map = (await page.locator('.map').boundingBox())!;
  const [x, y] = [map.x + map.width / 2, map.y + map.height / 4];
  await page.mouse.move(x, y);
  await page.mouse.down();
  await page.mouse.move(x - map.width / 2, y, { steps: 5 });
  await page.mouse.up();
  await expect(routeOutline(page).first()).not.toBeInViewport();
}

const waitCycleOnTheMap = (page: Page) => page.locator('.leaflet-rails-pane path.wait-cycle');

const offRoute = (page: Page) => page.locator('.leaflet-rails-pane path.track.off-route');

const routeStops = (page: Page) => page.locator('.leaflet-marker-pane .route-stop');

async function openTrains(page: Page): Promise<void> {
  const button = page.locator('app-sidebar nav.rail button[aria-label="Trains"]');
  if ((await button.getAttribute('aria-pressed')) !== 'true') await button.click();
}

test.describe('the rail layer on the world map', () => {
  test('draws every track along its curve, on by default, each block in a colour other than the blocks it meets, path blocks hatched, tracks off the largest rail network with a dashed edge, signals facing their way on the right of the track and only when zoomed in, and its toggle hides them', async ({
    page,
  }) => {
    await withSignalsAtAStation(page);
    await page.goto(`${pages.pipes}?focus=${fluidPlatform}`);
    await whole(page);

    await expect(tracks(page)).toHaveCount(6);
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'true');
    const colours = await tracks(page).evaluateAll((paths) =>
      paths.map((path) => path.getAttribute('stroke')),
    );
    expect(new Set(colours).size).toBe(2);
    await expect(hatching(page)).toHaveCount(1);
    await expect(page.locator('.legend')).toContainText('Track (colour: its block)');
    await expect(page.locator('.legend')).toContainText('Path block (hatched)');
    if (!phone(page)) {
      const key = page.locator('.legend details.rails-key');
      await expect(key.getByText('Path block (hatched)')).toBeHidden();
      await key.getByText('Rails', { exact: true }).click();
      await expect(key.getByText('Path block (hatched)')).toBeVisible();
      await key.getByText('Rails', { exact: true }).click();
    }
    const offTheMainLine = page.locator('.leaflet-rails-pane path.track-casing.other-rail-network');
    await expect(offTheMainLine).toHaveCount(4);
    await expect(offTheMainLine.first()).toHaveAttribute('stroke-dasharray', OtherNetworkDashes);
    await expect(offTheMainLine.first()).toHaveAttribute('stroke', '#e0e0e0');
    await expect(
      page.locator('.leaflet-rails-pane path.track-casing:not(.other-rail-network)').first(),
    ).not.toHaveAttribute('stroke-dasharray', /./);
    await expect(page.locator('.legend')).toContainText(
      'Track off the largest rail network (light dashed edge)',
    );

    await expect(signal(page, 'path')).toHaveCount(1);
    await expect(signal(page, 'block')).toHaveCount(1);
    await expect(signal(page, 'path').locator('svg')).toHaveAttribute('style', /rotate\(180deg\)/);
    await expect(signal(page, 'block').locator('svg')).toHaveAttribute('style', /rotate\(0deg\)/);
    await expect(signal(page, 'path').locator('circle')).toHaveCount(1);
    await expect(signal(page, 'block').locator('circle')).toHaveCount(0);
    const facingWest = (await signal(page, 'path').boundingBox())!;
    const facingEast = (await signal(page, 'block').boundingBox())!;
    expect(facingWest.y).toBeLessThan(facingEast.y);

    await page.getByRole('button', { name: 'Zoom in' }).click();
    await page.waitForTimeout(LeafletZoomAnimation);
    await evidence(page, 'rail-layer', page.locator('.map'));

    const zoomOut = page.getByRole('button', { name: 'Zoom out' });
    while (await zoomOut.isEnabled()) {
      await zoomOut.click();
      await page.waitForTimeout(LeafletZoomAnimation);
    }
    await expect(tracks(page)).toHaveCount(6);
    await expect(signal(page, 'path')).toHaveCount(0);
    await expect(signal(page, 'block')).toHaveCount(0);

    await toggle(page).click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'false');
    await expect(tracks(page)).toHaveCount(0);
    await expect(signal(page, 'path')).toHaveCount(0);
  });

  test('marks each train station with its platforms in their row and their kind, a platform built turned round, buffer stops, and switches only when zoomed in', async ({
    page,
  }) => {
    await withABufferStopAndASwitch(page);
    await page.goto(`${pages.map}?focus=${freightPlatform}`);
    await whole(page);
    await page.getByRole('button', { name: 'Zoom out' }).click();
    await page.waitForTimeout(LeafletZoomAnimation);

    await expect(marker(page, 'train-station')).toHaveCount(1);
    await expect(marker(page, 'platform')).toHaveCount(3);
    const fromTheStationOut = await marker(page, 'platform').evaluateAll((paths) =>
      paths
        .map((path) => ({ x: path.getBoundingClientRect().x, kind: path.classList[1] }))
        .sort((a, b) => b.x - a.x)
        .map((platform) => platform.kind),
    );
    expect(fromTheStationOut).toEqual(['fluid-platform', 'freight-platform', 'freight-platform']);
    const station = (await marker(page, 'train-station').boundingBox())!;
    const fluid = (await marker(page, 'fluid-platform').boundingBox())!;
    expect(station.x).toBeGreaterThan(fluid.x);
    await expect(marker(page, 'fluid-platform')).toHaveAttribute('stroke', '#29b6f6');
    await expect(marker(page, 'freight-platform').first()).toHaveAttribute('stroke', '#a1887f');
    await expect(marker(page, 'turned-round')).toHaveCount(1);
    await expect(marker(page, 'fluid-platform')).toHaveClass(/turned-round/);
    await expect(marker(page, 'buffer-stop')).toHaveCount(1);
    await expect(marker(page, 'switch')).toHaveCount(1);
    await expect(page.locator('.legend')).toContainText('Train station');
    await expect(page.locator('.legend')).toContainText('Fluid platform');
    await expect(page.locator('.legend')).toContainText('Buffer stop');

    if (!(await touch(page))) {
      await page.mouse.move(fluid.x + fluid.width / 2, fluid.y + fluid.height / 2 - 4);
      const tooltip = page.locator('.leaflet-tooltip', { hasText: 'Fluid platform' });
      await expect(tooltip).toContainText('Fluid platform 1 of 3 of Skövde');
      await expect(tooltip).toContainText('turned round');
      await expect(page.locator('.leaflet-tooltip')).toHaveCount(1);
      await page.mouse.move(0, 0);
    }
    await page.getByRole('button', { name: 'Zoom in' }).click();
    await page.waitForTimeout(LeafletZoomAnimation);
    await clearOfTheLegendAndTheFocus(page, marker(page, 'platform'));
    await evidence(page, 'rail-markers', page.locator('.map'));

    const zoomOut = page.getByRole('button', { name: 'Zoom out' });
    while (await zoomOut.isEnabled()) {
      await zoomOut.click();
      await page.waitForTimeout(LeafletZoomAnimation);
    }
    await expect(marker(page, 'train-station')).toHaveCount(1);
    await expect(marker(page, 'switch')).toHaveCount(0);
    await page.getByRole('button', { name: 'Zoom in' }).click();
    await page.waitForTimeout(LeafletZoomAnimation);

    await toggle(page).click();
    await expect(marker(page, 'train-station')).toHaveCount(0);
    await expect(marker(page, 'switch')).toHaveCount(0);
  });

  test('lists every train in the Trains tab; a chosen one shows its vehicles to scale and facing, its length, whether it is two-headed, its stops or that it has no route, the legs not predicted, its risks by kind and along its route, its route on the map in its colour with numbered stops and the blocks of its wait cycles highlighted, the map fitted to its whole route', async ({
    page,
  }) => {
    await withTrains(page);
    await page.goto(`${pages.pipes}?focus=${fluidPlatform}`);
    await whole(page);
    await openTrains(page);
    await expect(tracks(page)).toHaveCount(6 + longHaulBlocks);
    await expect(routeOutline(page)).toHaveCount(0);
    await expect(routeStops(page)).toHaveCount(0);
    await expect(offRoute(page)).toHaveCount(0);

    const pills = trainsTab(page).locator('.picker > li > button');
    await expect(pills.locator('.name')).toHaveText(['Fluid Express', 'Shunter', 'Long Haul']);
    await expect(pills.locator('.risk-count')).toHaveText(['4', '0', '7']);
    await expect(pills.first()).toHaveAttribute('aria-expanded', 'false');
    await expect(trainsTab(page).locator('.train')).toHaveCount(0);

    await pills.filter({ hasText: 'Shunter' }).click();
    await expect(trainsTab(page).locator('.train h3')).toContainText('Shunter · 16 m');
    await expect(trainsTab(page).locator('.badge')).toHaveCount(0);
    await expect(trainsTab(page).locator('.vehicle')).toHaveText(['L▶']);
    await expect(trainsTab(page).locator('.no-route')).toHaveText(
      'One stop, at Skövde: it has no route.',
    );

    await pills.filter({ hasText: 'Fluid Express' }).click();
    await expect(pills.first()).toHaveAttribute('aria-expanded', 'true');
    await expect(pills.nth(1)).toHaveAttribute('aria-expanded', 'false');
    await expect(trainsTab(page).locator('.picker > li').first().locator('.train')).toHaveCount(1);
    await expect(trainsTab(page).locator('.train h3')).toContainText('Fluid Express · 80 m');
    await expect(trainsTab(page).locator('.badge')).toHaveText('two-headed');
    const vehicles = trainsTab(page).locator('.vehicle');
    await expect(vehicles).toHaveText(['◀L', 'F', 'F', 'F', 'L▶']);
    const widths = await vehicles.evaluateAll((spans) =>
      spans.map((span) => span.getBoundingClientRect().width),
    );
    expect(new Set(widths).size).toBe(1);
    await expect(trainsTab(page).locator('.stops li')).toHaveText([
      'Timmersdala',
      'Tilburg',
      'Skövde',
    ]);
    await expect(trainsTab(page).locator('.no-route')).toHaveCount(0);
    await expect(trainsTab(page).locator('.unpredictable li')).toHaveText([
      'Tilburg → Skövde not predicted: two routes of equal length',
      'Skövde → Timmersdala not predicted: no way there',
    ]);
    await expect(trainsTab(page).locator('.risks li')).toHaveText([
      'No path · Skövde → Timmersdala · Train station at -3,215, -1,150',
      'Wait cycle · 3 blocks at -3,210, -1,150 · trains: Fluid Express, Long Haul',
      'Longer than its platforms · Timmersdala → Tilburg · Train station at -3,215, -1,150 · train length: 80 m · station length: 48 m',
      'Train station on a through line · Timmersdala → Tilburg · Train station at -3,215, -1,150 · held up: Long Haul',
    ]);
    await evidence(page, 'trains-tab', trainsTab(page));

    await expect(routeOutline(page)).toHaveCount(4);
    const outline = await routeOutline(page).evaluateAll((paths) =>
      paths.map((path) => path.getAttribute('stroke')),
    );
    expect(new Set(outline)).toEqual(new Set(['#26c6da']));
    await expect(offRoute(page)).toHaveCount(2 + longHaulBlocks);
    await expect(offRoute(page).first()).toHaveAttribute('stroke-opacity', '0.55');
    const onRoute = page.locator('.leaflet-rails-pane path.track:not(.off-route)');
    await expect(onRoute).toHaveCount(4);
    await expect(onRoute.first()).toHaveAttribute('stroke-opacity', '1');
    const insideTheOutline = await onRoute.evaluateAll((paths) =>
      paths.map((path) => path.getAttribute('stroke')),
    );
    expect(new Set(insideTheOutline)).toEqual(new Set(['#42a5f5']));
    await expect(routeStops(page)).toHaveText(['1', '2', '3']);
    await expect(routeStops(page).first()).toHaveAttribute('title', 'Stop 1: Timmersdala');
    await expect(waitCycleOnTheMap(page)).toHaveCount(3);
    expect(
      new Set(
        await waitCycleOnTheMap(page).evaluateAll((paths) =>
          paths.map((path) => path.getAttribute('stroke')),
        ),
      ),
    ).toEqual(new Set(['#ffeb3b']));

    const fluidExpress = pills.filter({ hasText: 'Fluid Express' });
    await fluidExpress.click();
    await expect(routeOutline(page)).toHaveCount(0);
    await expect(routeStops(page)).toHaveCount(0);
    await expect(waitCycleOnTheMap(page)).toHaveCount(0);
    await expect(offRoute(page)).toHaveCount(0);

    const longHaul = pills.filter({ hasText: 'Long Haul' });
    await longHaul.click();
    await expect(routeOutline(page)).toHaveCount(longHaulBlocks);
    await expect(trainsTab(page).locator('.risks li strong')).toHaveText([
      'No path',
      'Station unreachable with signals',
      'Wait cycle',
      "Train doesn't fit after a path signal",
      "Train doesn't fit in a passing lane",
      "Train doesn't fit in a passing lane",
      'Train station on a through line',
    ]);
    await expect(trainsTab(page).locator('.risks li').nth(4)).toHaveText(
      "Train doesn't fit in a passing lane · Tilburg → Skövde · Signal at -3,125, -1,150 · train length: 32 m · room: 12 m",
    );
    await expect(trainsTab(page).locator('.risks li').nth(5)).toHaveText(
      "Train doesn't fit in a passing lane · Tilburg → Skövde · Signal at -3,107, -1,150 · train length: 32 m · room: 6 m",
    );
    await expect(page.locator('.picked-risk-place')).toHaveCount(0);
    await expect(standingCars(page)).toHaveCount(0);
    await trainsTab(page)
      .locator('.risks li')
      .nth(5)
      .getByRole('button', { name: 'Signal at -3,107, -1,150' })
      .click();
    const pickedPlace = page.locator('.picked-risk-place');
    await expect(pickedPlace).toHaveCount(1);
    await expect(async () => {
      const before = await pickedPlace.boundingBox();
      await page.waitForTimeout(LeafletZoomAnimation);
      expect(await pickedPlace.boundingBox()).toEqual(before);
    }).toPass();
    if (!tabLiesOverPage(page)) await expect(pickedPlace).toBeInViewport();
    await expectStandingTrain(
      page,
      ['locomotive', 'outside', 'outside', 'outside', 'outside', 'outside'],
      '26 m of the train sticks out',
    );
    await evidence(page, 'train-risk-picked', trainsTab(page), page.locator('.map'));

    await fluidExpress.click();
    await longHaul.click();
    await expect(standingCars(page)).toHaveCount(0);
    await expect(standingTrainLabel(page)).toHaveCount(0);
    await expect(page.locator('.leaflet-rails-pane path.route-stands')).toHaveCount(0);

    await trainsTab(page)
      .locator('.risks li')
      .nth(3)
      .getByRole('button', { name: 'Signal at -3,191, -1,150' })
      .click();
    await expectStandingTrain(
      page,
      ['locomotive', 'outside', 'outside', 'outside', 'outside'],
      '20 m of the train sticks out',
    );
    if (!tabLiesOverPage(page)) await expect(standingTrainLabel(page)).toBeInViewport();
    await evidence(page, 'train-stands-where-it-does-not-fit', page.locator('.map'));

    await panAway(page);
    await fluidExpress.click();
    await expect(routeOutline(page)).toHaveCount(4);
    await expectWholeRouteInView(page);
    if (phone(page)) {
      await lowerTheSheetAsShrinkingContentDoes(page);
      const route = await expectWholeRouteInView(page);
      const map = (await page.locator('.map').boundingBox())!;
      const sheet = (await page.locator('app-sidebar').boundingBox())!;
      expect(Math.abs((route.top + route.bottom) / 2 - (map.y + sheet.y) / 2)).toBeLessThan(
        CentredWithin,
      );
      await page
        .locator('app-sidebar .tab')
        .evaluate((tab: HTMLElement) => (tab.style.height = ''));
    }
    if (tabLiesOverPage(page) && !phone(page))
      await page.getByRole('button', { name: 'Collapse the sidebar' }).click();
    if (!phone(page)) await clearOfTheLegendAndTheFocus(page, routeOutline(page));
    await evidence(page, 'train-route', page.locator('.map'));
  });

  test("says a snapshot imported before rails were read doesn't hold the rails, and draws none", async ({
    page,
  }) => {
    await page.route(`**/api/v1/world/snapshots/${snapshot}/rails`, (route) =>
      route.fulfill({
        json: {
          holdsRails: false,
          tracks: [],
          signals: [],
          stations: [],
          bufferStops: [],
          switches: [],
          trains: [],
          trainRiskKinds: [],
        },
      }),
    );
    await page.goto(pages.map);
    await whole(page);

    await expect(page.locator('.legend')).toContainText("This snapshot doesn't hold the rails");
    await expect(toggle(page)).toHaveCount(0);
    await expect(tracks(page)).toHaveCount(0);
    await openTrains(page);
    await expect(page.locator('section.trains')).toContainText(
      "This snapshot doesn't hold the rails.",
    );
  });

  const railWorldsRails = new RegExp(
    `/api/v1/world/snapshots/${railWorld}/(rails|rail-design-risks)$`,
  );

  test('shows the world at once while the rails are being worked out, says so in the Trains and Rail design tabs, and adds the rails, the trains and the rail design risks when they are ready', async ({
    page,
  }) => {
    let ready = false;
    await page.route(railWorldsRails, (route) =>
      ready ? route.fallback() : route.fulfill({ status: 202, json: { status: 'pending' } }),
    );
    await page.goto(pages.rails);
    await whole(page);

    await expect(page.locator('app-map-page > mat-progress-bar')).toHaveCount(0);
    await expect(page.locator('h1')).toHaveText('Train Test World');
    await expect(page.locator('.leaflet-container')).toBeVisible();
    await expect(tracks(page)).toHaveCount(0);
    await expect(page.locator('.legend')).not.toContainText("doesn't hold the rails");
    await openTrains(page);
    const trains = page.locator('section.trains');
    await expect(trains).toContainText(
      "The analysis service is working out the trains' routes and risks.",
    );
    await expect(trains.locator('mat-progress-bar')).toBeVisible();
    await page.locator('app-sidebar nav.rail button[aria-label="Rail design"]').click();
    const railDesign = page.locator('section.rail-design');
    await expect(railDesign).toContainText(
      'The analysis service is working out the rail design risks.',
    );

    ready = true;
    await expect(railDesign.locator('summary').first()).toBeVisible({ timeout: 10_000 });
    await expect(railDesign.locator('mat-progress-bar')).toHaveCount(0);
    await expect(railDesign.locator('summary')).toHaveCount(14);
    await expect(railDesign.locator('summary', { hasText: 'A dead end' })).toContainText('· 13');
    await expect(railDesign.locator('summary', { hasText: 'Dead-end station' })).toContainText(
      '· 14',
    );
    await expect(
      railDesign.locator('summary', { hasText: 'Two-way track split into blocks' }),
    ).toContainText('· 4');
    await expect(tracks(page).first()).toBeAttached();
    expect(await tracks(page).count()).toBeGreaterThan(100);
    const ring = railDesign.locator('details', { hasText: 'Ring of blocks' });
    await ring.locator('summary strong').click();
    await ring.locator('li button').click();
    await expect(page.locator('.picked-risk')).toHaveCount(9);
    await mapStoppedMoving(page);
    await evidence(page, 'rails-worked-out', railDesign, page.locator('.map'));

    await openTrains(page);
    await expect(trainsTab(page).locator('.picker > li')).toHaveCount(33);
  });

  test('says why the rails could not be worked out in the Trains and Rail design tabs, and still shows the world', async ({
    page,
  }) => {
    const reason = 'Response status code does not indicate success: 500 (Internal Server Error).';
    await page.route(railWorldsRails, (route) =>
      route.fulfill({
        status: 500,
        json: {
          title: "The rails of this snapshot couldn't be worked out",
          status: 500,
          detail: reason,
          code: 'World.RailsFailed',
        },
      }),
    );
    await page.goto(pages.rails);
    await whole(page);

    await expect(page.locator('app-map-page > mat-progress-bar')).toHaveCount(0);
    await expect(page.locator('h1')).toHaveText('Train Test World');
    await expect(page.locator('.leaflet-container')).toBeVisible();
    await expect(tracks(page)).toHaveCount(0);
    await openTrains(page);
    await expect(page.locator('section.trains')).toContainText(
      `The rails couldn't be worked out: ${reason}`,
    );
    await page.locator('app-sidebar nav.rail button[aria-label="Rail design"]').click();
    const railDesign = page.locator('section.rail-design');
    await expect(railDesign).toContainText(
      `The rail design risks couldn't be worked out: ${reason}`,
    );
    await evidence(page, 'rails-failed', railDesign);
  });
});

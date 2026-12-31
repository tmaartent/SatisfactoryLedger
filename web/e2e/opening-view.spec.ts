import { Page } from '@playwright/test';

import { factory, holdBack, pipes, rails, snapshot, trucks } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { mapStoppedMoving } from './map';
import { evidence, expect, phone, tabLiesOverPage, test, touch, whole } from './test';

interface Point {
  x: number;
  y: number;
}

interface Building {
  id: string;
  position: Point;
}

interface Curved {
  curve: { location: Point }[];
}

interface RecordedWorld {
  machines: Building[];
  providers: Building[];
  logistics: Building[];
  consumers: Building[];
  conveyors: Curved[];
  rails: {
    tracks: Curved[];
    signals: unknown[];
    bufferStops: unknown[];
    stations: { from: Point; to: Point; platforms: { from: Point; to: Point }[] }[];
  };
  vehiclePaths: Curved[];
  truckStations: { place: Point }[];
  vehicles: { place: Point }[];
}

interface RecordedFactory {
  factoryId: string;
  machines: { id: string }[];
  ownLogistics: string[];
}

const answers: Record<string, { body: unknown }> = recorded.answers;

const answerOf = <T>(world: string, path: string): T =>
  JSON.parse(JSON.stringify(answers[`GET /api/v1/world/snapshots/${world}/${path}`].body));

const mapOf = (world: string) => `/snapshots/${world}/map`;

const inMetres = ({ position }: Building): Point => ({
  x: position.x / 100,
  y: position.y / 100,
});

const everythingIn = (world: RecordedWorld): Point[] => [
  ...[world.machines, world.providers, world.logistics, world.consumers].flat().map(inMetres),
  ...world.conveyors
    .flatMap(({ curve }) => curve)
    .map(({ location }) => ({ x: location.x / 100, y: location.y / 100 })),
  ...[...world.rails.tracks, ...world.vehiclePaths].flatMap(({ curve }) =>
    curve.map(({ location }) => location),
  ),
  ...world.rails.stations.flatMap((station) =>
    [station, ...station.platforms].flatMap(({ from, to }) => [from, to]),
  ),
  ...[...world.truckStations, ...world.vehicles].map(({ place }) => place),
];

function boxAround(points: Point[]) {
  const [xs, ys] = [points.map(({ x }) => x), points.map(({ y }) => y)];
  const [left, right] = [Math.min(...xs), Math.max(...xs)];
  const [top, bottom] = [Math.min(...ys), Math.max(...ys)];
  return { left, right, top, bottom, x: (left + right) / 2, y: (top + bottom) / 2 };
}

async function placeUnder(
  page: Page,
  x: number,
  y: number,
  notWhatItSaidBefore: string[] = [],
): Promise<Point & { said: string }> {
  await page.mouse.move(x, y);
  const readout = page.locator('.pointer');
  await expect(readout).toHaveText(/^−?\d+, −?\d+ m$/);
  for (const before of notWhatItSaidBefore) await expect(readout).not.toHaveText(before);
  const said = (await readout.textContent())!;
  const [east, south] = said.replaceAll('−', '-').split(',');
  return { x: parseInt(east), y: parseInt(south), said };
}

async function openingView(page: Page) {
  await whole(page);
  await mapStoppedMoving(page);
  const map = (await page.locator('.leaflet-container').boundingBox())!;
  const [near, far] = [
    { x: map.x + map.width * 0.2, y: map.y + map.height * 0.2 },
    { x: map.x + map.width * 0.8, y: map.y + map.height * 0.6 },
  ];
  const from = await placeUnder(page, near.x, near.y);
  const nudged = await placeUnder(page, near.x + 1, near.y + 1);
  await expect(async () => {
    const to = await placeUnder(page, far.x, far.y, [from.said, nudged.said]);
    expect(to.x).toBeGreaterThan(from.x);
    expect(to.y).toBeGreaterThan(from.y);
  }).toPass();
  const to = await placeUnder(page, far.x, far.y, [from.said, nudged.said]);
  const pixelsPerMetre = (far.x - near.x) / (to.x - from.x);
  const middle = {
    x: from.x + (map.x + map.width / 2 - near.x) / pixelsPerMetre,
    y: from.y + (map.y + map.height / 2 - near.y) / pixelsPerMetre,
  };
  return { map, middle, pixelsPerMetre };
}

const FillAtLeast = 0.8;

const FitMargin = 24;

const PixelsOffByRounding = 6;

async function expectFittedTo(page: Page, points: Point[]): Promise<void> {
  await expect(async () => {
    const { map, middle, pixelsPerMetre } = await openingView(page);
    const shown = boxAround(points);
    const [width, height] = [shown.right - shown.left, shown.bottom - shown.top].map(
      (metres) => metres * pixelsPerMetre,
    );
    expect(Math.abs(shown.x - middle.x) * pixelsPerMetre).toBeLessThan(PixelsOffByRounding);
    expect(Math.abs(shown.y - middle.y) * pixelsPerMetre).toBeLessThan(PixelsOffByRounding);
    expect(width).toBeLessThan(map.width);
    expect(height).toBeLessThan(map.height);
    expect(
      Math.max(width / (map.width - 2 * FitMargin), height / (map.height - 2 * FitMargin)),
    ).toBeGreaterThan(FillAtLeast);
  }).toPass();
}

const WholeWorldPixelsPerMetre = 1 / 8;

const LinkedPixelsPerMetre = 2;

async function expectShownFromCloseBy(page: Page, places: Point[]): Promise<void> {
  const { middle, pixelsPerMetre } = await openingView(page);
  const shown = boxAround(places);
  expect(pixelsPerMetre).toBeCloseTo(LinkedPixelsPerMetre, 1);
  expect(Math.abs(shown.x - middle.x) * pixelsPerMetre).toBeLessThan(PixelsOffByRounding);
  expect(Math.abs(shown.y - middle.y) * pixelsPerMetre).toBeLessThan(PixelsOffByRounding);
}

test('the map opens fitted to everything the snapshot places, also with only rails or without machines, on the whole world when it places nothing, and on the building or factory a link names', async ({
  page,
}) => {
  test.slow();
  for (const world of [rails, trucks, pipes, snapshot]) {
    await page.goto(mapOf(world));
    await expectFittedTo(page, everythingIn(answerOf<RecordedWorld>(world, 'map')));
  }
  await page.mouse.move(0, 0);
  await evidence(page, 'world-opens-on-everything', page.locator('.map'));

  const world = answerOf<RecordedWorld>(snapshot, 'map');
  const expectLinkedTo = async (link: string, machines: Building[]) => {
    await page.goto(`${mapOf(snapshot)}?${link}`);
    await expectShownFromCloseBy(page, machines.map(inMetres));
  };
  await expectLinkedTo(`focus=${world.machines[0].id}`, [world.machines[0]]);
  const ofTheFactory = answerOf<RecordedFactory[]>(snapshot, 'factories')
    .find(({ factoryId }) => factoryId === factory)!
    .machines.map(({ id }) => id);
  await expectLinkedTo(
    `factory=${factory}`,
    world.machines.filter(({ id }) => ofTheFactory.includes(id)),
  );

  await page.route(`**/api/v1/world/snapshots/${snapshot}/map`, (route) =>
    route.fulfill({
      json: {
        ...world,
        machines: [],
        providers: [],
        logistics: [],
        consumers: [],
        conveyors: [],
        rails: { tracks: [], signals: [], stations: [], bufferStops: [] },
        vehiclePaths: [],
        truckStations: [],
        vehicles: [],
      },
    }),
  );
  await page.goto(mapOf(snapshot));
  const { middle, pixelsPerMetre } = await openingView(page);
  expect(pixelsPerMetre).toBeCloseTo(WholeWorldPixelsPerMetre, 2);
  expect(Math.abs(middle.x) * pixelsPerMetre).toBeLessThan(PixelsOffByRounding);
  expect(Math.abs(middle.y) * pixelsPerMetre).toBeLessThan(PixelsOffByRounding);
});

test('an answer that comes late moves the map to what was asked for, but not off the building of a link, nor once the player has panned', async ({
  page,
}) => {
  test.slow();
  const world = answerOf<RecordedWorld>(snapshot, 'map');
  const ofTheFactory = answerOf<RecordedFactory[]>(snapshot, 'factories')
    .find(({ factoryId }) => factoryId === factory)!
    .machines.map(({ id }) => id);
  const machines = world.machines.filter(({ id }) => ofTheFactory.includes(id));
  const theFactory = machines.map(inMetres);
  const elsewhere = world.machines.find(({ id }) => !ofTheFactory.includes(id))!;

  await page.route('**/api/v1/catalog/map-art', (route) =>
    route.fulfill({ json: wholeMapPicture }),
  );
  const letTheFactoriesIn = await holdBack(page, /\/factories$/);
  await page.goto(`${mapOf(snapshot)}?factory=${factory}`);
  await expectFittedTo(page, everythingIn(world));
  await letTheFactoriesIn();
  await expectShownFromCloseBy(page, theFactory);

  const letThemInAfterTheBuilding = await holdBack(page, /\/factories$/);
  await page.goto(`${mapOf(snapshot)}?factory=${factory}&focus=${elsewhere.id}`);
  await expectShownFromCloseBy(page, [inMetres(elsewhere)]);
  await letThemInAfterTheBuilding();
  await expectShownFromCloseBy(page, [inMetres(elsewhere)]);

  const letTheAnalysisIn = await holdBack(page, /\/analysis$/);
  await page.goto(`${mapOf(snapshot)}?factory=${factory}`);
  await expectShownFromCloseBy(page, theFactory);
  const map = (await page.locator('.leaflet-container').boundingBox())!;
  const [x, y] = [map.x + map.width / 2, map.y + map.height / 4];
  await page.mouse.move(x, y);
  await page.mouse.down();
  await page.mouse.move(x - map.width / 4, y, { steps: 5 });
  await page.mouse.up();
  const { middle: pannedTo } = await openingView(page);
  expect(pannedTo.x).toBeGreaterThan(boxAround(theFactory).x + map.width / 16);
  const analysed = page.waitForResponse(/\/analysis$/);
  await letTheAnalysisIn();
  await analysed;
  const { middle } = await openingView(page);
  expect(Math.abs(middle.x - pannedTo.x)).toBeLessThan(PixelsOffByRounding);
  expect(Math.abs(middle.y - pannedTo.y)).toBeLessThan(PixelsOffByRounding);
});

test('a second visit to the map reaches a building beyond the map picture too', async ({
  page,
}) => {
  const world = answerOf<RecordedWorld>(snapshot, 'map');
  const eastEndOfThePicture = 200_000;
  const farBeyond = {
    ...world.logistics[0],
    id: 'far-beyond-the-picture',
    position: { ...world.logistics[0].position, x: 800_000 },
  };
  await page.route('**/api/v1/catalog/map-art', (route) =>
    route.fulfill({ json: { ...wholeMapPicture, x1: eastEndOfThePicture } }),
  );
  await page.route(`**/api/v1/world/snapshots/${snapshot}/map`, (route) =>
    route.fulfill({ json: { ...world, logistics: [...world.logistics, farBeyond] } }),
  );
  await page.goto(mapOf(snapshot));
  await whole(page);
  await mapStoppedMoving(page);
  await page.getByRole('link', { name: 'Catalog' }).click();
  await expect(page.locator('.leaflet-container')).toHaveCount(0);
  await page.goBack();
  await whole(page);
  await mapStoppedMoving(page);

  const map = (await page.locator('.leaflet-container').boundingBox())!;
  const [near, far, y] = [
    map.x + map.width * 0.2,
    map.x + map.width * 0.7,
    map.y + map.height * 0.4,
  ];
  await expect(async () => {
    await page.mouse.move(far, y);
    await page.mouse.down();
    await page.mouse.move(near, y, { steps: 5 });
    await page.mouse.up();
    await mapStoppedMoving(page);
    const { x } = await placeUnder(page, far, y);
    expect(x).toBeGreaterThan(eastEndOfThePicture / 100 + 100);
  }).toPass({ timeout: 15_000 });
});

const FaintestDrawn = 30;

const purplePixels = (page: Page) =>
  page
    .locator('.leaflet-overlay-pane > canvas')
    .first()
    .evaluate((canvas: HTMLCanvasElement, faintest) => {
      const { data } = canvas.getContext('2d')!.getImageData(0, 0, canvas.width, canvas.height);
      let purple = 0;
      for (let at = 0; at < data.length; at += 4)
        if (data[at + 3] >= faintest && data[at] > data[at + 1] + 50 && data[at + 2] > data[at])
          purple++;
      return purple;
    }, FaintestDrawn);

async function strengthsAt(page: Page, places: Point[], middle: Point): Promise<number[]> {
  const map = (await page.locator('.leaflet-container').boundingBox())!;
  const onScreen = places.map(({ x, y }) => ({
    x: map.x + map.width / 2 + (x - middle.x) * LinkedPixelsPerMetre,
    y: map.y + map.height / 2 + (y - middle.y) * LinkedPixelsPerMetre,
  }));
  return page
    .locator('.leaflet-overlay-pane > canvas')
    .first()
    .evaluate((canvas: HTMLCanvasElement, spots) => {
      const { left, top, width } = canvas.getBoundingClientRect();
      const scale = canvas.width / width;
      const context = canvas.getContext('2d')!;
      return spots.map(
        ({ x, y }) =>
          context.getImageData((x - left) * scale, (y - top) * scale, 1, 1).data[3] / 255,
      );
    }, onScreen);
}

const LitAtLeast = 0.7;

const FadedAtMost = 0.3;

test('a highlighted factory lights its own splitters, merger and storage and leaves other storage faded, and logistics are never drawn in the purple of consumers while the starved machines are highlighted', async ({
  page,
}) => {
  const world = answerOf<RecordedWorld>(snapshot, 'map');
  const ironPlates = answerOf<RecordedFactory[]>(snapshot, 'factories').find(
    ({ factoryId }) => factoryId === factory,
  )!;
  const machines = world.machines.filter(({ id }) =>
    ironPlates.machines.some((machine) => machine.id === id),
  );
  const middle = boxAround(machines.map(inMetres));
  const own = world.logistics.filter(({ id }) => ironPlates.ownLogistics.includes(id));
  const ofOthersNearby = world.logistics.filter(
    (building) =>
      building.id.includes('StorageContainer') &&
      !own.includes(building) &&
      Math.abs(inMetres(building).x - middle.x) < 40 &&
      Math.abs(inMetres(building).y - middle.y) < 40,
  );
  expect([own.length, ofOthersNearby.length]).toEqual([4, 4]);
  await page.goto(`${mapOf(snapshot)}?factory=${factory}`);
  await whole(page);
  await mapStoppedMoving(page);
  await expect(async () => {
    for (const strength of await strengthsAt(page, own.map(inMetres), middle))
      expect(strength).toBeGreaterThan(LitAtLeast);
    for (const strength of await strengthsAt(page, ofOthersNearby.map(inMetres), middle))
      expect(strength).toBeLessThan(FadedAtMost);
  }).toPass();
  await evidence(page, 'factory-with-its-own-logistics-lit', page.locator('.map'));

  await page.route(`**/api/v1/world/snapshots/${snapshot}/map`, (route) =>
    route.fulfill({ json: { ...world, consumers: [] } }),
  );
  await page.goto(mapOf(snapshot));
  await whole(page);
  await mapStoppedMoving(page);
  const starved = page.locator('.info mat-card', { hasText: 'starved' }).first();
  const info = page.locator('app-sidebar nav.rail button[aria-label="Info"]');
  if ((await info.getAttribute('aria-pressed')) !== 'true') await info.click();
  await starved.click();
  await expect(starved).toHaveAttribute('aria-pressed', 'true');
  if (tabLiesOverPage(page)) await info.click();
  await mapStoppedMoving(page);

  expect(await purplePixels(page)).toBe(0);
  await evidence(page, 'logistics-while-starved-highlighted', page.locator('.map'));
});

const wholeMapPicture = {
  gameVersion: '1.1',
  tiles: [],
  x0: -324_698,
  y0: -375_000,
  x1: 425_302,
  y1: 375_000,
};

test('the map opens fitted to everything on a tall screen too, where the map picture raises the least zoom, whether the picture or the world arrives first', async ({
  page,
}) => {
  test.skip(phone(page) || (await touch(page)), 'a tall monitor');
  await page.setViewportSize({ width: 1600, height: 2000 });
  const world = answerOf<RecordedWorld>(trucks, 'map');
  for (const [pictureAfter, worldAfter] of [
    [0, 0],
    [0, 400],
    [0, 700],
    [700, 0],
  ]) {
    await page.route('**/api/v1/catalog/map-art', async (route) => {
      await page.waitForTimeout(pictureAfter);
      await route.fulfill({ json: wholeMapPicture });
    });
    await page.route(`**/api/v1/world/snapshots/${trucks}/map`, async (route) => {
      await page.waitForTimeout(worldAfter);
      await route.fulfill({ json: world });
    });
    await page.goto(mapOf(trucks));
    await expectFittedTo(page, everythingIn(world));
    await page.unrouteAll({ behavior: 'wait' });
  }
});

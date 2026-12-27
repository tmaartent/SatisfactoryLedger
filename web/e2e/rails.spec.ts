import { Page } from '@playwright/test';

import { rails as railWorld, snapshot, trucks as worldWithoutRails } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { evidence, expect, pages, phone, tabLiesOverPage, test, touch, whole } from './test';
import {
  clearOfTheLegendAndTheFocus,
  LeafletZoomAnimation,
  mapStoppedMoving,
  panUntilOutOfView,
  zoomAllTheWayOut,
  zoomIn,
  zoomInUntilShown,
} from './map';

const tracks = (page: Page) => page.locator('.leaflet-rails-pane path.track');

const trackNearestTheMiddle = (page: Page) =>
  tracks(page).evaluateAll((paths) => {
    const map = document.querySelector('.map')!.getBoundingClientRect();
    const [middleX, middleY] = [map.x + map.width / 2, map.y + map.height / 2];
    const spots = paths.flatMap((path, index) => {
      if (!(path instanceof SVGPathElement)) return [];
      const halfway = path.getPointAtLength(path.getTotalLength() / 2);
      const { x, y } = new DOMPoint(halfway.x, halfway.y).matrixTransform(path.getScreenCTM()!);
      if (document.elementFromPoint(x, y) !== path) return [];
      return { index, x, y, away: Math.hypot(x - middleX, y - middleY) };
    });
    if (spots.length === 0) throw new Error('No track in view');
    return spots.reduce((nearest, spot) => (spot.away < nearest.away ? spot : nearest));
  });

const hatching = (page: Page) => page.locator('.leaflet-rails-pane path.path-block-hatching');

const signal = (page: Page, kind: 'block' | 'path') =>
  page.locator(`.leaflet-marker-pane .signal.${kind}-signal`);

const toggle = (page: Page) => page.getByRole('button', { name: 'Rail layer' });

const OtherNetworkDashes = '6 4';

const BesideTheTrack = 5;

const marker = (page: Page, kind: string) => page.locator(`.leaflet-rails-pane path.${kind}`);

const trainsTab = (page: Page) => page.locator('app-trains-tab');

const theTrainsRisksFirst = [
  'A13 Wrong',
  'T6 Wrong 2',
  'A9 Wrong',
  'T6 Wrong 1',
  'A14 Wrong 1',
  'A14 Wrong 2',
  'A15 Wrong 1',
  'A15 Wrong 2',
  'A15 Wrong 3',
  'T1 Wrong 1',
  'T2 Wrong 1',
  'T2 Wrong 2',
  'T2 Right 1',
  'T2 Right 2',
  'T4 Wrong',
  'T5 Wrong 1',
  'T5 Wrong 2',
  'A13 Right',
  'A14 Right',
  'A15 Right 1',
  'A15 Right 2',
  'A9 Right',
  'G3 1',
  'G3 2',
  'T1 Right 1',
  'T1 Right 2',
  'T1 Right 3',
  'T1 Wrong 2',
  'T4 Right',
  'T5 Right 1',
  'T5 Right 2',
  'T7',
  'T8',
];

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

const PassingLaneCars = [
  'locomotive',
  'locomotive',
  'wagon',
  'wagon',
  'wagon',
  'wagon',
  'outside',
  'outside',
  'outside',
];

const AfterThePathSignalCars = ['locomotive', 'wagon', 'wagon', 'outside', 'outside', 'outside'];

const waitCycleOnTheMap = (page: Page) => page.locator('.leaflet-rails-pane path.wait-cycle');

const offRoute = (page: Page) => page.locator('.leaflet-rails-pane path.track.off-route');

const routeStops = (page: Page) => page.locator('.leaflet-marker-pane .route-stop');

async function openTrains(page: Page): Promise<void> {
  const button = page.locator('app-sidebar nav.rail button[aria-label="Trains"]');
  if ((await button.getAttribute('aria-pressed')) !== 'true') await button.click();
}

const pill = (page: Page, train: string) =>
  trainsTab(page)
    .locator('.picker > li > button')
    .filter({ has: page.locator('.name').getByText(train, { exact: true }) });

async function toTheRailsAlongTheRouteOf(page: Page, train: string): Promise<void> {
  await openTrains(page);
  await pill(page, train).click();
  await expect(routeOutline(page).first()).toBeAttached();
  await mapStoppedMoving(page);
  await pill(page, train).click();
  await expect(routeOutline(page)).toHaveCount(0);
  await page.locator('app-sidebar nav.rail button[aria-label="Trains"]').click();
  await mapStoppedMoving(page);
}

interface RecordedRails {
  tracks: { id: string; railNetwork: number; pathBlock: boolean }[];
  signals: { kind: string }[];
}

interface RecordedBlocks {
  tracks: { id: string; pathBlock: boolean }[];
}

interface RecordedShapes {
  rails: { tracks: { id: string; railNetwork: number }[]; signals: { kind: string }[] };
}

const recordedAnswers: Record<string, { body: unknown }> = recorded.answers;

const answerOf = <T>(path: string): T =>
  JSON.parse(
    JSON.stringify(recordedAnswers[`GET /api/v1/world/snapshots/${railWorld}/${path}`].body),
  );

const railsAnswer = (): RecordedRails => {
  const { rails } = answerOf<RecordedShapes>('map');
  const blocks = new Map(
    answerOf<RecordedBlocks>('rails').tracks.map((track) => [track.id, track]),
  );
  return {
    tracks: rails.tracks.map((track) => ({
      ...track,
      pathBlock: blocks.get(track.id)?.pathBlock ?? false,
    })),
    signals: rails.signals,
  };
};

const countBy = <T>(items: T[], key: (item: T) => unknown) =>
  items.reduce(
    (counts, item) => counts.set(key(item), (counts.get(key(item)) ?? 0) + 1),
    new Map<unknown, number>(),
  );

const SignalPairApart = 40;

const signalPairsFacingEastAndWestOnScreen = (page: Page) =>
  page.locator('.leaflet-marker-pane .signal').evaluateAll((icons, apart) => {
    const shown = icons.map((icon) => {
      const box = icon.getBoundingClientRect();
      const angle = Number(
        /rotate\((-?\d+)deg\)/.exec(icon.querySelector('svg')!.style.transform)![1],
      );
      return { angle, x: box.x + box.width / 2, y: box.y + box.height / 2 };
    });
    return shown.flatMap((east) =>
      shown
        .filter(
          (west) =>
            east.angle === 0 &&
            Math.abs(west.angle) === 180 &&
            Math.abs(west.x - east.x) < 2 &&
            Math.abs(west.y - east.y) < apart,
        )
        .map((west) => ({ east, west })),
    );
  }, SignalPairApart);

const platformsOnScreenFromEachStationOut = (page: Page) =>
  page.locator('.leaflet-rails-pane').evaluate((pane) => {
    const centre = (path: Element) => {
      const box = path.getBoundingClientRect();
      return { x: box.x + box.width / 2, y: box.y + box.height / 2, shown: box.width > 0 };
    };
    const stations = [...pane.querySelectorAll('path.train-station')]
      .map(centre)
      .filter((s) => s.shown);
    const platforms = [...pane.querySelectorAll('path.platform')]
      .map((path) => ({
        ...centre(path),
        kind: [...path.classList]
          .slice(1)
          .filter((each) => each !== 'leaflet-interactive')
          .join(' '),
      }))
      .filter((platform) => platform.shown);
    const distance = (a: { x: number; y: number }, b: { x: number; y: number }) =>
      Math.hypot(a.x - b.x, a.y - b.y);
    return stations
      .map((station) => ({
        station,
        platforms: platforms
          .filter((platform) =>
            stations.every((other) => distance(platform, station) <= distance(platform, other)),
          )
          .sort((a, b) => distance(a, station) - distance(b, station)),
      }))
      .filter((row) => row.platforms.length > 0);
  });

test.describe('the rail layer on the world map', () => {
  test('draws every track along its curve, on by default, each block in a colour other than the blocks it meets, path blocks hatched, tracks off the largest rail network with a dashed edge, signals facing their way on the right of the track and only when zoomed in, and its toggle hides them', async ({
    page,
  }) => {
    const answer = railsAnswer();
    const largest = Math.max(...countBy(answer.tracks, (track) => track.railNetwork).values());
    await page.goto(pages.rails);
    await whole(page);

    await expect(tracks(page)).toHaveCount(answer.tracks.length);
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'true');
    const colours = await tracks(page).evaluateAll((paths) =>
      paths.map((path) => path.getAttribute('stroke')),
    );
    expect(new Set(colours).size).toBeGreaterThan(1);
    await expect(hatching(page)).toHaveCount(
      answer.tracks.filter((track) => track.pathBlock).length,
    );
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
    await expect(offTheMainLine).toHaveCount(answer.tracks.length - largest);
    await expect(offTheMainLine.first()).toHaveAttribute('stroke-dasharray', OtherNetworkDashes);
    await expect(offTheMainLine.first()).toHaveAttribute('stroke', '#e0e0e0');
    await expect(
      page.locator('.leaflet-rails-pane path.track-casing:not(.other-rail-network)').first(),
    ).not.toHaveAttribute('stroke-dasharray', /./);
    await expect(page.locator('.legend')).toContainText(
      'Track off the largest rail network (light dashed edge)',
    );

    await zoomInUntilShown(page, signal(page, 'path'));
    const kinds = countBy(answer.signals, (each) => each.kind);
    await expect(signal(page, 'path')).toHaveCount(kinds.get('path')!);
    await expect(signal(page, 'block')).toHaveCount(kinds.get('block')!);
    await expect(signal(page, 'path').first().locator('circle')).toHaveCount(1);
    await expect(signal(page, 'block').first().locator('circle')).toHaveCount(0);
    await evidence(page, 'rail-layer', page.locator('.map'));

    await zoomIn(page);
    await zoomIn(page);
    await mapStoppedMoving(page);
    const pairs = await signalPairsFacingEastAndWestOnScreen(page);
    expect(pairs.length).toBeGreaterThan(0);
    for (const { east, west } of pairs) {
      expect(west.y).toBeLessThan(east.y);
      expect(east.y - west.y).toBeLessThan(SignalPairApart);
    }

    await zoomAllTheWayOut(page);
    await expect(tracks(page)).toHaveCount(answer.tracks.length);
    await expect(signal(page, 'path')).toHaveCount(0);
    await expect(signal(page, 'block')).toHaveCount(0);

    await toggle(page).click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'false');
    await expect(tracks(page)).toHaveCount(0);
    await expect(signal(page, 'path')).toHaveCount(0);

    await openTrains(page);
    await pill(page, 'T1 Wrong 1').click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'false');
    await trainsTab(page)
      .locator('.risks li')
      .first()
      .getByRole('button', { name: 'Signal at 2,810, -1,739' })
      .click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'true');
    await expect(tracks(page)).toHaveCount(answer.tracks.length);
    await expect(standingCars(page)).not.toHaveCount(0);
    await mapStoppedMoving(page);
    await evidence(page, 'picked-risk-shows-the-rails', page.locator('.map'));
  });

  test('marks each train station with its platforms in their row and their kind, a platform built turned round, buffer stops, switches only when zoomed in, and a clicked track highlighted instead of boxed in', async ({
    page,
  }) => {
    await page.goto(pages.rails);
    await whole(page);
    await mapStoppedMoving(page);

    await expect(marker(page, 'train-station')).toHaveCount(55);
    await expect(marker(page, 'platform')).toHaveCount(10);
    const rows = await platformsOnScreenFromEachStationOut(page);
    const fromTheStationOut = rows.map((row) => row.platforms.map((platform) => platform.kind));
    expect(fromTheStationOut).toContainEqual([
      'freight-platform turned-round',
      'freight-platform',
      'freight-platform turned-round',
    ]);
    expect(fromTheStationOut).toContainEqual([
      'freight-platform',
      'freight-platform',
      'freight-platform',
    ]);
    for (const { station, platforms } of rows) {
      const ys = platforms.map((platform) => platform.y);
      expect(Math.max(...ys) - Math.min(...ys)).toBeLessThan(2);
      const xs = platforms.map((platform) => platform.x);
      expect(xs.every((x) => x > station.x) || xs.every((x) => x < station.x)).toBe(true);
    }
    await expect(marker(page, 'fluid-platform')).toHaveCount(1);
    await expect(marker(page, 'fluid-platform')).toHaveAttribute('stroke', '#29b6f6');
    await expect(marker(page, 'empty-platform')).toHaveCount(1);
    await expect(marker(page, 'freight-platform').first()).toHaveAttribute('stroke', '#a1887f');
    await expect(marker(page, 'turned-round')).toHaveCount(3);
    await expect(marker(page, 'buffer-stop')).toHaveCount(7);
    await toTheRailsAlongTheRouteOf(page, 'T4 Right');
    await expect(marker(page, 'switch')).toHaveCount(34);
    await expect(page.locator('.legend')).toContainText('Train station');
    await expect(page.locator('.legend')).toContainText('Fluid platform');
    await expect(page.locator('.legend')).toContainText('Buffer stop');

    if (!(await touch(page))) {
      const turned = (await platformsOnScreenFromEachStationOut(page))
        .flatMap((row) => row.platforms)
        .find((platform) => platform.kind.includes('turned-round'))!;
      await page.mouse.move(turned.x, turned.y - BesideTheTrack);
      const tooltip = page.locator('.leaflet-tooltip', { hasText: 'Freight platform' });
      await expect(tooltip).toContainText(/Freight platform \d of 3 of Train Station 38/);
      await expect(tooltip).toContainText('turned round');
      await expect(page.locator('.leaflet-tooltip')).toHaveCount(1);
      await page.mouse.move(0, 0);
    }
    await clearOfTheLegendAndTheFocus(page, marker(page, 'platform'));
    await evidence(page, 'rail-markers', page.locator('.map'));

    const { index, x, y } = await trackNearestTheMiddle(page);
    const clicked = tracks(page).nth(index);
    await page.mouse.click(x, y);
    await expect(page.locator('.leaflet-rails-pane path.picked-track')).toHaveCount(1);
    await expect(clicked).toHaveCSS('outline-style', 'none');
    await evidence(page, 'rail-track-picked', page.locator('.map'));

    await zoomAllTheWayOut(page);
    await expect(marker(page, 'train-station')).toHaveCount(55);
    await expect(marker(page, 'switch')).toHaveCount(0);
    await zoomIn(page);

    await toggle(page).click();
    await expect(marker(page, 'train-station')).toHaveCount(0);
    await expect(marker(page, 'switch')).toHaveCount(0);
  });

  test('lists every train in the Trains tab; a chosen one shows its cars to scale and facing, its length, whether it is two-headed, its stops or that it has no route, the legs not predicted, its risks by kind and along its route, its route on the map in its colour with numbered stops and the blocks of its wait cycles highlighted, the map fitted to its whole route', async ({
    page,
  }) => {
    const answer = railsAnswer();
    await page.goto(pages.rails);
    await whole(page);
    await openTrains(page);
    await expect(tracks(page)).toHaveCount(answer.tracks.length);
    await expect(routeOutline(page)).toHaveCount(0);
    await expect(routeStops(page)).toHaveCount(0);
    await expect(offRoute(page)).toHaveCount(0);

    const pills = trainsTab(page).locator('.picker > li > button');
    await expect(pills).toHaveCount(33);
    await expect(pills.locator('.name')).toHaveText(theTrainsRisksFirst);
    await expect(pill(page, 'T2 Wrong 1').locator('.risk-count')).toHaveText('4');
    await expect(pill(page, 'T8').locator('.risk-count')).toHaveText('0');
    await expect(pills.first()).toHaveAttribute('aria-expanded', 'false');
    await expect(trainsTab(page).locator('.train')).toHaveCount(0);

    await pill(page, 'T8').click();
    await expect(trainsTab(page).locator('.train h3')).toContainText('T8 · 16 m');
    await expect(trainsTab(page).locator('.badge')).toHaveCount(0);
    await expect(trainsTab(page).locator('.car')).toHaveText(['◀L']);
    await expect(trainsTab(page).locator('.no-route')).toHaveText(
      'One stop, at Train Station 57: it has no route.',
    );

    await pill(page, 'T7').click();
    await expect(trainsTab(page).locator('.unpredictable li')).toHaveText([
      'Train Station 51 → Train Station 50 not predicted: two routes of equal length',
    ]);
    await pill(page, 'A13 Wrong').click();
    await expect(trainsTab(page).locator('.unpredictable li')).toHaveText([
      'Hamburg → Novosibirsk not predicted: no way there',
    ]);
    await expect(trainsTab(page).locator('.risks li')).toHaveText([
      'No path · Hamburg → Novosibirsk · Train station at 2,797, -2,243',
    ]);
    await pill(page, 'A9 Wrong').click();
    await expect(trainsTab(page).locator('.risks li strong')).toHaveText([
      'Station unreachable with signals',
      'Station unreachable with signals',
    ]);
    await pill(page, 'T5 Wrong 1').click();
    await expect(trainsTab(page).locator('.risks li')).toHaveText([
      'Train station on a through line · Train Station 44 → Train Station 42 · Train station at 2,733, -1,142 · held up: T5 Wrong 2',
    ]);
    await pill(page, 'T6 Wrong 1').click();
    await expect(trainsTab(page).locator('.risks li strong')).toHaveText([
      'Invalid locomotive placement',
    ]);

    const twoWrong = pill(page, 'T2 Wrong 1');
    await twoWrong.click();
    await expect(twoWrong).toHaveAttribute('aria-expanded', 'true');
    await expect(pills.first()).toHaveAttribute('aria-expanded', 'false');
    await expect(trainsTab(page).locator('.train')).toHaveCount(1);
    await expect(trainsTab(page).locator('.train h3')).toContainText('T2 Wrong 1 · 80 m');
    await expect(trainsTab(page).locator('.badge')).toHaveText('two-headed');
    const cars = trainsTab(page).locator('.car');
    await expect(cars).toHaveText(['◀L', 'F', 'F', 'F', 'L▶']);
    const widths = await cars.evaluateAll((spans) =>
      spans.map((span) => span.getBoundingClientRect().width),
    );
    expect(new Set(widths).size).toBe(1);
    await expect(trainsTab(page).locator('.stops li')).toHaveText([
      'Train Station 32',
      'Train Station 33',
    ]);
    await expect(trainsTab(page).locator('.no-route')).toHaveCount(0);
    await expect(trainsTab(page).locator('.unpredictable li')).toHaveCount(0);
    await expect(trainsTab(page).locator('.risks li')).toHaveText([
      "Train doesn't fit in a passing lane · Train Station 32 → Train Station 33 · Signal at 2,830, -1,488 · train length: 80 m · room: 52.2 m · trains: T2 Wrong 1, T2 Wrong 2",
      "Train doesn't fit in a passing lane · Train Station 33 → Train Station 32 · Signal at 2,886, -1,482 · train length: 80 m · room: 65.6 m · trains: T2 Wrong 1, T2 Wrong 2",
      'Longer than its platforms · Train Station 33 → Train Station 32 · Train station at 2,764, -1,488 · train length: 80 m · station length: 16 m',
      'Longer than its platforms · Train Station 32 → Train Station 33 · Train station at 2,948, -1,488 · train length: 80 m · station length: 16 m',
    ]);
    await evidence(page, 'trains-tab', trainsTab(page));

    const route = await routeOutline(page).count();
    expect(route).toBeGreaterThan(0);
    const outline = await routeOutline(page).evaluateAll((paths) =>
      paths.map((path) => path.getAttribute('stroke')),
    );
    expect(new Set(outline).size).toBe(1);
    await expect(offRoute(page)).toHaveCount(answer.tracks.length - route);
    await expect(offRoute(page).first()).toHaveAttribute('stroke-opacity', '0.55');
    const onRoute = page.locator('.leaflet-rails-pane path.track:not(.off-route)');
    await expect(onRoute).toHaveCount(route);
    await expect(onRoute.first()).toHaveAttribute('stroke-opacity', '1');
    const insideTheOutline = await onRoute.evaluateAll((paths) =>
      paths.map((path) => path.getAttribute('stroke')),
    );
    expect(insideTheOutline).not.toContain(outline[0]);
    await expect(routeStops(page)).toHaveText(['1', '2']);
    await expect(routeStops(page).first()).toHaveAttribute('title', 'Stop 1: Train Station 32');

    await twoWrong.click();
    await expect(routeOutline(page)).toHaveCount(0);
    await expect(routeStops(page)).toHaveCount(0);
    await expect(offRoute(page)).toHaveCount(0);

    await pill(page, 'A14 Wrong 1').click();
    await expect(trainsTab(page).locator('.risks li strong')).toHaveText([
      'Wait cycle',
      'Wait cycle',
      'Wait cycle',
    ]);
    await expect(trainsTab(page).locator('.risks li').first()).toContainText(
      'Blocks at 2,773, -2,107 · 2 blocks · 2 trains · trains: A14 Wrong 1, A14 Wrong 2',
    );
    await expect(waitCycleOnTheMap(page)).not.toHaveCount(0);
    expect(
      new Set(
        await waitCycleOnTheMap(page).evaluateAll((paths) =>
          paths.map((path) => path.getAttribute('stroke')),
        ),
      ),
    ).toEqual(new Set(['#ffeb3b']));
    await pill(page, 'A14 Wrong 1').click();
    await expect(waitCycleOnTheMap(page)).toHaveCount(0);

    await twoWrong.click();
    await expect(page.locator('.picked-risk-place')).toHaveCount(0);
    await expect(standingCars(page)).toHaveCount(0);
    await trainsTab(page)
      .locator('.risks li')
      .first()
      .getByRole('button', { name: 'Signal at 2,830, -1,488' })
      .click();
    const pickedPlace = page.locator('.picked-risk-place');
    await expect(pickedPlace).toHaveCount(1);
    await expect(async () => {
      const before = await pickedPlace.boundingBox();
      await page.waitForTimeout(LeafletZoomAnimation);
      expect(await pickedPlace.boundingBox()).toEqual(before);
    }).toPass();
    if (!tabLiesOverPage(page)) await expect(pickedPlace).toBeInViewport();
    await expectStandingTrain(page, PassingLaneCars, '28 m of the train sticks out');
    const chosenRisk = trainsTab(page).getByRole('region', { name: 'Chosen train risk' });
    await expect(chosenRisk).toContainText('Signal at 2,830, -1,488');
    await expect(chosenRisk).toContainText('28 m of the train sticks out');
    await expect(chosenRisk.getByRole('link', { name: 'See in 3D' })).toBeVisible();
    await expect(trainsTab(page).getByRole('link', { name: 'See in 3D' })).toHaveCount(1);
    await evidence(page, 'train-risk-picked', trainsTab(page), page.locator('.map'));

    await twoWrong.click();
    const oneWrong = pill(page, 'T1 Wrong 1');
    await oneWrong.click();
    await expect(standingCars(page)).toHaveCount(0);
    await expect(standingTrainLabel(page)).toHaveCount(0);
    await expect(page.locator('.leaflet-rails-pane path.route-stands')).toHaveCount(0);
    await expect(trainsTab(page).locator('.risks li strong')).toHaveText([
      "Train doesn't fit after a path signal",
      'Longer than its platforms',
      'Longer than its platforms',
    ]);
    await trainsTab(page)
      .locator('.risks li')
      .first()
      .getByRole('button', { name: 'Signal at 2,810, -1,739' })
      .click();
    await expectStandingTrain(page, AfterThePathSignalCars, '22 m of the train sticks out');
    if (!tabLiesOverPage(page)) await expect(standingTrainLabel(page)).toBeInViewport();
    await evidence(page, 'train-stands-where-it-does-not-fit', page.locator('.map'));

    await panUntilOutOfView(page, routeOutline(page));
    await oneWrong.click();
    await twoWrong.click();
    await expect(routeOutline(page)).toHaveCount(route);
    await expectWholeRouteInView(page);
    if (phone(page)) {
      await lowerTheSheetAsShrinkingContentDoes(page);
      const shown = await expectWholeRouteInView(page);
      const map = (await page.locator('.map').boundingBox())!;
      const sheet = (await page.locator('app-sidebar').boundingBox())!;
      expect(Math.abs((shown.top + shown.bottom) / 2 - (map.y + sheet.y) / 2)).toBeLessThan(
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
    const map: Record<string, unknown> = JSON.parse(
      JSON.stringify(recordedAnswers[`GET /api/v1/world/snapshots/${snapshot}/map`].body),
    );
    await page.route(`**/api/v1/world/snapshots/${snapshot}/map`, (route) =>
      route.fulfill({
        json: {
          ...map,
          rails: { tracks: [], signals: [], stations: [], bufferStops: [] },
        },
      }),
    );
    await page.route(`**/api/v1/world/snapshots/${snapshot}/rails`, (route) =>
      route.fulfill({
        json: {
          holdsRails: false,
          tracks: [],
          switches: [],
          trains: [],
          trainRisks: [],
          trainRiskKinds: [],
          trainRisksNotCheckedBecause:
            "The snapshot doesn't hold the rails: import the save again to check this.",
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
      "The train risks weren't checked: The snapshot doesn't hold the rails: import the save again to check this.",
    );
  });

  test('offers no rail toggle, rails key, Trains tab or Rail design tab in a world without rails, on the map and in 3D', async ({
    page,
  }) => {
    const tab = (name: string) => page.locator(`app-sidebar nav.rail button[aria-label="${name}"]`);
    await page.goto(`/snapshots/${worldWithoutRails}/map`);
    await whole(page);

    await expect(page.getByRole('button', { name: 'Vehicle path layer' })).toBeVisible();
    await expect(toggle(page)).toHaveCount(0);
    await expect(page.locator('.legend')).not.toContainText('Rails');
    await expect(page.locator('.legend')).not.toContainText('hold the rails');
    await expect(tab('Pipe design')).toBeVisible();
    await expect(tab('Trains')).toHaveCount(0);
    await expect(tab('Rail design')).toHaveCount(0);
    await expect(page.locator('path.vehicle-path').first()).toBeAttached();
    await mapStoppedMoving(page);
    await evidence(
      page,
      'world-without-rails',
      page.locator('.layer-toggles'),
      page.locator('app-sidebar nav.rail'),
    );

    await page.goto(
      `/snapshots/${worldWithoutRails}/area?x0=228000&y0=-178000&x1=246000&y1=-158000`,
    );
    await whole(page);
    await expect(tab('Vehicles')).toBeVisible();
    await expect(tab('Trains')).toHaveCount(0);
    await expect(tab('Rail design')).toHaveCount(0);
  });

  const railWorldsRails = new RegExp(
    `/api/v1/world/snapshots/${railWorld}/(rails|rail-design-risks)$`,
  );

  test('shows the world and its tracks at once while the rails are being worked out, says so in the legend and the Trains and Rail design tabs, and colours the tracks and adds the trains and the rail design risks when they are ready', async ({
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
    expect(await tracks(page).count()).toBeGreaterThan(100);
    await expect(tracks(page).and(page.locator(':not(.neutral):not(.unused)'))).toHaveCount(0);
    await expect(page.locator('.legend')).not.toContainText("doesn't hold the rails");
    await expect(page.locator('.legend .blocks-legend')).toContainText('Blocks: being worked out');
    await evidence(page, 'tracks-before-blocks', page.locator('.map'));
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
    await expect(page.locator('.legend .blocks-legend')).toHaveCount(0);
    await expect(tracks(page).and(page.locator('.neutral'))).toHaveCount(0);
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

  test('says why the rails could not be worked out in the legend and the Trains and Rail design tabs, and still shows the world and its tracks', async ({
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
    expect(await tracks(page).count()).toBeGreaterThan(100);
    await expect(page.locator('.legend .blocks-legend')).toContainText(
      `Blocks: not worked out, ${reason}`,
    );
    await openTrains(page);
    await expect(page.locator('section.trains')).toContainText(
      `The trains' routes and risks couldn't be worked out: ${reason}`,
    );
    await page.locator('app-sidebar nav.rail button[aria-label="Rail design"]').click();
    const railDesign = page.locator('section.rail-design');
    await expect(railDesign).toContainText(
      `The rail design risks couldn't be worked out: ${reason}`,
    );
    await evidence(page, 'rails-failed', railDesign);
  });
});

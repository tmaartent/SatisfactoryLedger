import { Locator, Page } from '@playwright/test';

import { pipes, snapshot } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { evidence, expect, pages, test, touch, whole } from './test';

const tracks = (page: Page) => page.locator('.leaflet-rails-pane path.track');

const hatching = (page: Page) => page.locator('.leaflet-rails-pane path.path-block-hatching');

const signal = (page: Page, kind: 'block' | 'path') =>
  page.locator(`.leaflet-marker-pane .signal.${kind}-signal`);

const toggle = (page: Page) => page.getByRole('button', { name: 'Rail layer' });

const LeafletZoomAnimation = 300;

const LegendGap = 16;

const EmptyCorner = 20;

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
  await page.mouse.click(map.x + map.width - EmptyCorner, map.y + map.height - EmptyCorner);
  await expect(page.locator('.leaflet-tooltip')).toHaveCount(0);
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

test.describe('the rail layer on the world map', () => {
  test('draws every track along its curve, on by default, each block in a colour other than the blocks it meets, path blocks hatched, signals facing their way on the right of the track, and its toggle hides them', async ({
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

    await toggle(page).click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'false');
    await expect(tracks(page)).toHaveCount(0);
    await expect(signal(page, 'path')).toHaveCount(0);
  });

  test('marks each train station with its platforms in their row and their kind, a platform built turned round, buffer stops and switches', async ({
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
      await page.mouse.move(0, 0);
    }
    await page.getByRole('button', { name: 'Zoom in' }).click();
    await page.waitForTimeout(LeafletZoomAnimation);
    await clearOfTheLegendAndTheFocus(page, marker(page, 'platform'));
    await evidence(page, 'rail-markers', page.locator('.map'));

    await toggle(page).click();
    await expect(marker(page, 'train-station')).toHaveCount(0);
    await expect(marker(page, 'switch')).toHaveCount(0);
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
        },
      }),
    );
    await page.goto(pages.map);
    await whole(page);

    await expect(page.locator('.legend')).toContainText("This snapshot doesn't hold the rails");
    await expect(toggle(page)).toHaveCount(0);
    await expect(tracks(page)).toHaveCount(0);
  });
});

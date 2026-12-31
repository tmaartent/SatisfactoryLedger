import { Page } from '@playwright/test';

import { factory, holdBack, pipes, rails, snapshot, trucks } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { mapStoppedMoving } from './map';
import { evidence, expect, phone, tabLiesOverPage, test, whole } from './test';

const answers: Record<string, { body: unknown }> = recorded.answers;

const answerOf = <T>(world: string, path: string): T =>
  JSON.parse(JSON.stringify(answers[`GET /api/v1/world/snapshots/${world}/${path}`].body));

const mapOf = (world: string) => `/snapshots/${world}/map`;

const port = (name: string, x: number, y: number) => ({
  id: `port ${x},${y}`,
  name,
  position: { x, y, z: 100 },
});

const oneDrone = {
  holdsDrones: true,
  drones: [
    {
      id: 'drone of Iron Hub',
      home: port('Iron Hub', 2200, -1300),
      pairedWith: port('Steel Yard', 3000, -2300),
      queueing: null,
      riskIndexes: [],
    },
  ],
  ports: [],
  risks: [],
  riskKinds: [],
  risksNotCheckedBecause: null,
};

const pictureOfGrassAndWater = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 30 30">
  <rect width="30" height="30" fill="#5f8f3f"/>
  <path d="M0 12 Q10 6 16 14 T30 11 V20 Q20 24 12 19 T0 21Z" fill="#3f8fb5"/>
  <circle cx="24" cy="6" r="5" fill="#c2a05a"/>
</svg>`;

async function aMapPicture(page: Page): Promise<void> {
  const corners = { x0: -375_000, y0: -375_000, x1: 425_302, y1: 375_000 };
  await page.route('**/api/v1/catalog/map-art', (route) =>
    route.fulfill({
      json: {
        gameVersion: '1.1',
        tiles: [{ column: 0, row: 0, url: '/api/v1/catalog/map-art/tile', ...corners }],
        ...corners,
      },
    }),
  );
  await page.route('**/api/v1/catalog/map-art/tile', (route) =>
    route.fulfill({ contentType: 'image/svg+xml', body: pictureOfGrassAndWater }),
  );
}

async function theTruckWorldWithRailsAndADrone(page: Page): Promise<void> {
  const world = answerOf<object>(trucks, 'map');
  const { rails: tracks } = answerOf<{ rails: unknown }>(rails, 'map');
  const answersOfTheTruckWorld: Record<string, unknown> = {
    map: { ...world, rails: tracks },
    rails: answerOf(rails, 'rails'),
    'rail-design-risks': answerOf(rails, 'rail-design-risks'),
    drones: oneDrone,
  };
  for (const [path, json] of Object.entries(answersOfTheTruckWorld))
    await page.route(`**/api/v1/world/snapshots/${trucks}/${path}`, (route) =>
      route.fulfill({ json }),
    );
}

const tabButton = (page: Page, label: string) =>
  page.locator(`app-sidebar nav.rail button[aria-label="${label}"]`);

async function open(page: Page, label: string): Promise<void> {
  const button = tabButton(page, label);
  if ((await button.getAttribute('aria-pressed')) !== 'true') await button.click();
  await expect(button).toHaveAttribute('aria-pressed', 'true');
}

async function close(page: Page, label: string): Promise<void> {
  await tabButton(page, label).click();
  await expect(tabButton(page, label)).toHaveAttribute('aria-pressed', 'false');
}

const pane = (page: Page, name: string) => page.locator(`.leaflet-${name}-pane`);

const Faded = '0.15';

async function expectLines(
  page: Page,
  strengths: Record<'rails' | 'rail-marks' | 'vehicle-paths' | 'flight-lines', string>,
): Promise<void> {
  for (const [name, opacity] of Object.entries(strengths))
    await expect(pane(page, name)).toHaveCSS('opacity', opacity);
}

const drawnLines = (page: Page) =>
  page.locator('path.track, path.vehicle-path, path.flight-line, .truck-station, .signal');

const picture = (page: Page) => page.locator('.leaflet-image-layer');

const layerButton = (page: Page, layer: string) =>
  page.getByRole('button', { name: `${layer} layer` });

async function clickTheRailButtonUnder(page: Page, tab: string): Promise<void> {
  const tabCoversTheButton = tabLiesOverPage(page) && !phone(page);
  if (tabCoversTheButton) await close(page, tab);
  await layerButton(page, 'Rail').click();
  if (tabCoversTheButton) await open(page, tab);
}

const legend = (page: Page) => page.locator('.legend .entries');

const StrongerThanTwoCrossingGridLines = 45;

const strengthOnTheCanvas = (page: Page) =>
  page
    .locator('.leaflet-overlay-pane > canvas')
    .first()
    .evaluate((canvas: HTMLCanvasElement, strongerThan) => {
      const { data } = canvas.getContext('2d')!.getImageData(0, 0, canvas.width, canvas.height);
      let strength = 0;
      for (let at = 3; at < data.length; at += 4)
        if (data[at] > strongerThan) strength += data[at] / 255;
      return Math.round(strength);
    }, StrongerThanTwoCrossingGridLines);

test.describe('The open tab decides what the map shows', () => {
  test('fades the other lines and dims the picture under a tab about lines, leaves only buildings under Factories and Arrangements, and brings everything back when the sidebar is closed', async ({
    page,
  }) => {
    test.slow();
    await aMapPicture(page);
    await theTruckWorldWithRailsAndADrone(page);
    await page.goto(mapOf(trucks));
    await whole(page);
    await open(page, 'Info');
    await mapStoppedMoving(page);
    const allShown = { rails: '1', 'rail-marks': '1', 'vehicle-paths': '1', 'flight-lines': '1' };
    const allFaded = {
      rails: Faded,
      'rail-marks': Faded,
      'vehicle-paths': Faded,
      'flight-lines': Faded,
    };
    await expect(page.locator('path.flight-line')).toHaveCount(1);
    await expect(page.locator('path.track').first()).toBeAttached();
    await expectLines(page, allShown);
    await expect(picture(page)).toHaveCSS('filter', 'none');
    const everything = await strengthOnTheCanvas(page);

    await open(page, 'Trains');
    await expectLines(page, { ...allFaded, rails: '1', 'rail-marks': '1' });
    await expect(picture(page)).toHaveCSS('filter', 'saturate(0.35) brightness(0.65)');
    await expect(legend(page)).toContainText('Rails');
    await expect(page.locator('path.freight-platform').first()).toHaveCSS('pointer-events', 'auto');
    await expect(legend(page)).not.toContainText('Vehicle paths');
    expect(await strengthOnTheCanvas(page)).toBe(everything);
    await evidence(page, 'other-lines-faded-under-trains', page.locator('.map'));

    await clickTheRailButtonUnder(page, 'Trains');
    await expectLines(page, allShown);
    await expect(picture(page)).toHaveCSS('filter', 'none');
    await expect(page.locator('path.track')).toHaveCount(0);
    await clickTheRailButtonUnder(page, 'Trains');

    await open(page, 'Vehicles');
    await expectLines(page, { ...allFaded, 'vehicle-paths': '1' });
    const platform = page.locator('path.freight-platform').first();
    await expect(platform).toHaveCSS('pointer-events', 'none');
    await open(page, 'Drones');
    await expectLines(page, { ...allFaded, 'flight-lines': '1' });

    await open(page, 'Unknown supply');
    await expectLines(page, allFaded);
    await expect(layerButton(page, 'Rail')).toBeVisible();
    await expect.poll(() => strengthOnTheCanvas(page)).toBeLessThan(everything);
    await evidence(page, 'all-lines-faded-under-unknown-supply', page.locator('.map'));

    await open(page, 'Unused supply');
    await expect(drawnLines(page)).toHaveCount(0);
    await expect(picture(page)).toHaveCSS('filter', 'saturate(0.35) brightness(0.65)');

    for (const tab of ['Factories', 'Arrangements']) {
      await open(page, tab);
      await expect(drawnLines(page)).toHaveCount(0);
      await expect(page.locator('.layer-toggles')).toHaveCount(0);
      await expect(picture(page)).toHaveCSS('filter', 'none');
      await expect(legend(page)).toContainText('Storage');
      await expect(legend(page)).not.toContainText('Belt');
    }

    await close(page, 'Arrangements');
    await expect(drawnLines(page)).not.toHaveCount(0);
    await expectLines(page, allShown);
    await expect(layerButton(page, 'Rail')).toBeVisible();
    await expect.poll(() => strengthOnTheCanvas(page)).toBeGreaterThan(0);
  });

  test('leaves only the pipes with their pumps and marks under Pipe design, only the buildings under Factories, and only the foundations and nodes under Resource nodes', async ({
    page,
  }) => {
    await aMapPicture(page);
    await page.goto(mapOf(pipes));
    await whole(page);
    await open(page, 'Factories');
    await mapStoppedMoving(page);
    await expect(pane(page, 'foundations')).toHaveCSS('display', 'block');
    await evidence(page, 'only-buildings-under-factories', page.locator('.map'));

    await open(page, 'Pipe design');
    await expect(page.locator('.design-risk').first()).toBeAttached();
    await expect(pane(page, 'foundations')).toHaveCSS('display', 'none');
    await expect(picture(page)).toHaveCSS('filter', 'saturate(0.35) brightness(0.65)');
    await expect(legend(page)).toContainText('Pump, junction, valve');
    await expect(legend(page)).not.toContainText('Provider');
    await expect.poll(() => strengthOnTheCanvas(page)).toBeGreaterThan(0);
    await evidence(page, 'only-pipes-under-pipe-design', page.locator('.map'));

    await open(page, 'Resource nodes');
    await expect.poll(() => strengthOnTheCanvas(page)).toBeGreaterThan(0);
    await page.getByRole('button', { name: 'Hide all' }).click();
    await expect.poll(() => strengthOnTheCanvas(page)).toBe(0);
    await expect(pane(page, 'foundations')).toHaveCSS('display', 'block');
  });

  test('keeps the belts of the highlighted factory under Factories, and no others', async ({
    page,
  }) => {
    const letTheMapIn = await holdBack(page, /\/map$/);
    await page.goto(`${mapOf(snapshot)}?factory=${factory}`);
    await whole(page);
    await open(page, 'Factories');
    expect(await strengthOnTheCanvas(page)).toBe(0);
    await letTheMapIn();
    await expect.poll(() => strengthOnTheCanvas(page)).toBeGreaterThan(0);
    await mapStoppedMoving(page);
    await expect(legend(page)).toContainText('Belt');
    const withItsBelts = await strengthOnTheCanvas(page);
    await evidence(page, 'factory-with-its-own-belts', page.locator('.map'));

    await open(page, 'Arrangements');
    await expect(legend(page)).not.toContainText('Belt');
    await expect.poll(() => strengthOnTheCanvas(page)).toBeLessThan(withItsBelts);
  });
});

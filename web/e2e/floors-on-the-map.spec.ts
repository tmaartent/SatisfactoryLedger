import { Locator, Page } from '@playwright/test';

import { factory } from './api';
import { answerWithFloors, onFloor } from './factory-with-floors';
import { mapStoppedMoving } from './map';
import { evidence, expect, pages, test, touch, whole } from './test';

const smelter = 'Persistent_Level:PersistentLevel.Build_SmelterMk1_C_2147301500';

const liftPanel = (page: Page) => page.getByRole('group', { name: 'Floors' });

const stop = (page: Page, name: string) =>
  liftPanel(page).getByRole('button', { name: `${name},` });

const all = (page: Page) => liftPanel(page).getByRole('button', { name: 'All' });

const press = async (page: Page, button: Locator) =>
  (await touch(page)) ? button.tap() : button.click();

const tab = (page: Page) => page.locator('app-sidebar .tab');

const smelterLabel = (page: Page) =>
  page.locator('.leaflet-tooltip').filter({ hasText: 'Smelter' });

const slabsOn = (page: Page, which: 'others' | 'own') => {
  const canvases = page.locator('.leaflet-foundations-pane canvas');
  return which === 'others' ? canvases.first() : canvases.last();
};

const picture = (canvas: Locator) =>
  canvas.evaluate((drawn: HTMLCanvasElement) => {
    const { data } = drawn.getContext('2d')!.getImageData(0, 0, drawn.width, drawn.height);
    let [painted, sum] = [0, 0];
    for (let at = 0; at < data.length; at += 4) {
      if (data[at + 3] > 0) painted++;
      sum = (sum * 31 + data[at] + data[at + 1] + data[at + 2] + data[at + 3]) % 1_000_003;
    }
    return { painted, sum };
  });

const buildingsAndLines = (page: Page) =>
  picture(page.locator('.leaflet-overlay-pane > canvas').first());

const place = (page: Page) =>
  page.evaluate(() =>
    ['.leaflet-map-pane', '.leaflet-foundations-pane canvas'].map((found) =>
      document.querySelector(found)!.getAttribute('style'),
    ),
  );

async function openTheMap(page: Page, query = ''): Promise<void> {
  await page.goto(`${pages.map}?factory=${factory}${query}`);
  await whole(page);
  await expect(liftPanel(page)).toBeVisible();
  await expect(page.locator('.leaflet-foundations-pane canvas')).toHaveCount(2);
  await mapStoppedMoving(page);
}

async function answerTheFactoriesBeforeTheWorldSoTheHighlightCantMoveTheMapLast(
  page: Page,
): Promise<void> {
  const factories = page.waitForResponse((response) => response.url().endsWith('/factories'));
  await page.route(
    '**/world/snapshots/*/map',
    async (route) => {
      await (await factories).finished();
      await route.fallback();
    },
    { times: 1 },
  );
}

async function openTheMapWithItsSmelterOnFloor3InTheMiddle(page: Page): Promise<void> {
  await answerTheFactoriesBeforeTheWorldSoTheHighlightCantMoveTheMapLast(page);
  await openTheMap(page, `&focus=${onFloor(smelter, 3)}`);
  await showATab(page, false);
  await mapStoppedMoving(page);
}

async function pressTheMiddle(page: Page): Promise<void> {
  const map = (await page.locator('.map').boundingBox())!;
  const [x, y] = [map.x + map.width / 2, map.y + map.height / 2];
  if (await touch(page)) await page.touchscreen.tap(x, y);
  else await page.mouse.click(x, y);
}

async function coversNoButton(page: Page): Promise<void> {
  const panel = (await liftPanel(page).boundingBox())!;
  const beside = page.locator(
    '.map-frame button:not(app-lift-panel button), .leaflet-control-zoom a, app-sidebar',
  );
  for (const one of await beside.all()) {
    const box = await one.boundingBox();
    if (!box) continue;
    const apart =
      box.x >= panel.x + panel.width ||
      box.x + box.width <= panel.x ||
      box.y >= panel.y + panel.height ||
      box.y + box.height <= panel.y;
    expect(apart, `the panel lies over ${await one.innerText()}`).toBe(true);
  }
}

async function showATab(page: Page, open: boolean): Promise<void> {
  if ((await tab(page).isVisible()) !== open)
    await press(page, page.locator('app-sidebar .rail button').first());
  if (!(await touch(page))) await page.mouse.move(0, 0);
  if (open) await expect(tab(page)).toBeVisible();
  else await expect(tab(page)).toBeHidden();
}

test.describe('The floors of a highlighted factory on the map (BR-W16)', () => {
  test('are chosen one at a time in the lift panel, without + or −: the other floors are gone, the rest and the view stay, and the panel lies clear of the buttons and an open tab', async ({
    page,
  }) => {
    await answerWithFloors(page, { floors: 4, metresApart: 12, foundationsAside: 3 });
    await openTheMap(page);
    await showATab(page, false);
    await expect(liftPanel(page).getByRole('button', { name: /Add|Hide/ })).toHaveCount(0);
    await expect(liftPanel(page).locator('.stops [aria-pressed=true]')).toHaveCount(5);
    await coversNoButton(page);
    const [before, slabs, others, buildings] = [
      await place(page),
      await picture(slabsOn(page, 'own')),
      await picture(slabsOn(page, 'others')),
      await buildingsAndLines(page),
    ];

    await press(page, stop(page, 'Floor 3'));

    await expect(liftPanel(page).locator('.stops [aria-pressed=true]')).toHaveText([/^3/]);
    await expect
      .poll(async () => (await picture(slabsOn(page, 'own'))).painted)
      .toBeLessThan(0.8 * slabs.painted);
    await expect
      .poll(async () => (await buildingsAndLines(page)).painted)
      .toBeLessThan(buildings.painted);
    expect(await picture(slabsOn(page, 'others'))).toEqual(others);
    expect(await place(page)).toEqual(before);
    if (!(await touch(page))) await page.mouse.move(0, 0);
    await evidence(page, 'one-floor-on-the-map', page.locator('.map'));

    await showATab(page, true);
    await coversNoButton(page);
    await stop(page, 'Floor 1').scrollIntoViewIfNeeded();
    await press(page, stop(page, 'Floor 1'));
    await expect(liftPanel(page).locator('.stops [aria-pressed=true]')).toHaveText([/^1/]);
    await evidence(page, 'one-floor-on-the-map-beside-a-tab', page.locator('.map'));
    await showATab(page, false);

    await press(page, all(page));
    await expect.poll(() => picture(slabsOn(page, 'own'))).toEqual(slabs);
    await expect
      .poll(async () => (await buildingsAndLines(page)).painted / buildings.painted)
      .toBeCloseTo(1, 2);
    expect(await place(page)).toEqual(before);
  });

  test('take no press while hidden: it goes to the map, which lets go of the factory and its panel; shown, the machine there answers', async ({
    page,
  }) => {
    await answerWithFloors(page, { floors: 4, metresApart: 12, foundationsAside: 3 });
    await openTheMapWithItsSmelterOnFloor3InTheMiddle(page);
    await press(page, stop(page, 'Floor 1'));
    await expect(smelterLabel(page)).toHaveCount(0);

    await pressTheMiddle(page);

    await expect(liftPanel(page)).toHaveCount(0);
    await expect(smelterLabel(page)).toHaveCount(0);
    expect(new URL(page.url()).pathname).toBe(pages.map);

    await openTheMapWithItsSmelterOnFloor3InTheMiddle(page);
    await press(page, stop(page, 'Floor 3'));
    await pressTheMiddle(page);
    if (await touch(page)) await expect(smelterLabel(page)).toHaveCount(1);
    else await expect(page).toHaveURL(new RegExp(pages.factory));
  });

  test('have no panel without a highlight, or with a factory of no floors', async ({ page }) => {
    await page.goto(`${pages.map}?factory=${factory}`);
    await whole(page);
    await expect(page.locator('.leaflet-foundations-pane canvas').first()).toBeVisible();
    await expect(liftPanel(page)).toHaveCount(0);

    await answerWithFloors(page, { floors: 2, metresApart: 12 });
    await page.goto(pages.map);
    await whole(page);
    await expect(page.locator('.leaflet-foundations-pane canvas')).toHaveCount(1);
    await expect(liftPanel(page)).toHaveCount(0);
  });
});

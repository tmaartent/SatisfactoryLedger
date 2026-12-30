import { Page } from '@playwright/test';

import { holdBack } from './api';
import { answerWithFloors } from './factory-with-floors';
import { lit, shotOf } from './scene';
import { evidence, expect, pages, tabLiesOverPage, test, touch, whole } from './test';

const litTop = [178, 187, 197];

const litBuilding = [126, 151, 163];

const scene = (page: Page) => page.locator('.stage canvas');

const overTheScene = (page: Page) => [
  page.locator('.stage > :not(canvas)'),
  page.locator('app-sidebar'),
];

const shown = (page: Page) => shotOf(scene(page), overTheScene(page));

const topsSeen = async (page: Page) => (await lit(page, litTop, overTheScene(page))).count;

const lift = (page: Page) => page.getByRole('group', { name: 'Floors' });

const stop = (page: Page, name: string) => lift(page).getByRole('button', { name });

const slider = (page: Page) => page.getByRole('slider', { name: 'Height cut-off in metres' });

const info = (page: Page) => page.locator('app-sidebar section.tab');

const infoButton = (page: Page) => page.locator('app-sidebar nav.rail button[aria-label="Info"]');

async function showInfo(page: Page, open: boolean): Promise<void> {
  if (((await infoButton(page).getAttribute('aria-pressed')) === 'true') !== open)
    await infoButton(page).click();
  await expect(infoButton(page)).toHaveAttribute('aria-pressed', `${open}`);
}

async function openTheFactory(page: Page): Promise<void> {
  await page.goto(pages.factory);
  await whole(page);
  if (tabLiesOverPage(page)) await showInfo(page, false);
  await scene(page).scrollIntoViewIfNeeded();
}

test.describe('The floors of a factory in 3D (BR-W16)', () => {
  test('are chosen in a lift panel: one alone, the roof, or all, without moving the view; a machine on a hidden floor is no longer picked', async ({
    page,
  }) => {
    await answerWithFloors(page, { floors: 4, metresApart: 12 });
    await openTheFactory(page);

    await expect(slider(page)).toHaveCount(0);
    await expect(lift(page).getByRole('button')).toHaveText([
      'All',
      /Roof\s*89 m/,
      /4\s*77 m/,
      /3\s*65 m/,
      /2\s*53 m/,
      /1\s*41 m/,
    ]);
    const pressed = lift(page).locator('[aria-pressed=true]');
    await expect(pressed).toHaveCount(6);
    await expect.poll(() => topsSeen(page)).toBeGreaterThan(1000);
    await expect.poll(async () => (await shown(page)) === (await shown(page))).toBe(true);
    const everything = await shown(page);

    await stop(page, 'Floor 3').click();
    await expect(pressed).toHaveText([/3\s*65 m/]);
    await expect.poll(() => shown(page)).not.toBe(everything);
    await page.mouse.move(0, 0);
    await evidence(page, 'one-floor-of-a-factory-in-3d', page.locator('.stage'));

    const building = (await lit(page, litBuilding, overTheScene(page), 3)).inside;
    expect(building).not.toBeNull();
    await scene(page).click({ position: building! });
    await showInfo(page, true);
    await expect(
      info(page).getByRole('heading', { name: /Smelter|Constructor|Storage/ }),
    ).toBeVisible();
    if (tabLiesOverPage(page)) await showInfo(page, false);
    await stop(page, 'Floor 2').click();
    await showInfo(page, true);
    await expect(
      info(page).getByRole('heading', { name: /Smelter|Constructor|Storage/ }),
    ).toHaveCount(0);
    if (tabLiesOverPage(page)) await showInfo(page, false);

    await stop(page, 'Roof').click();
    await expect(pressed).toHaveText([/Roof/]);
    await expect.poll(() => topsSeen(page)).toBeGreaterThan(1000);

    await lift(page).getByRole('button', { name: 'All' }).click();
    await expect(pressed).toHaveCount(6);
    await expect.poll(() => shown(page)).toBe(everything);
  });

  test('scroll in the panel when there are many, each large enough to press', async ({ page }) => {
    await answerWithFloors(page, { floors: 16, metresApart: 8 });
    await openTheFactory(page);
    const [stage, panel] = [
      (await page.locator('.stage').boundingBox())!,
      (await lift(page).boundingBox())!,
    ];
    expect(panel.y + panel.height).toBeLessThan(stage.y + stage.height);

    const lowest = stop(page, 'Floor 1,');
    await lowest.scrollIntoViewIfNeeded();
    await lowest.click();
    await expect(lowest).toHaveAttribute('aria-pressed', 'true');
    const { width, height } = (await lowest.boundingBox())!;
    expect(width).toBeGreaterThanOrEqual(84);
    expect(height).toBeGreaterThanOrEqual((await touch(page)) ? 44 : 30);
  });

  test('come in on a view that already works with the height slider, which stays without floors, in an area and when they cannot be loaded', async ({
    page,
  }) => {
    await answerWithFloors(page, { floors: 4, metresApart: 12 });
    const letIn = await holdBack(page, /\/factories$/);
    await openTheFactory(page);
    await expect(slider(page)).toBeVisible();
    await expect(lift(page)).toHaveCount(0);
    await expect.poll(() => topsSeen(page)).toBeGreaterThan(300);
    await letIn();
    await expect(lift(page)).toBeVisible();
    await expect(slider(page)).toHaveCount(0);

    await page.goto(pages.area);
    await whole(page);
    await expect(slider(page)).toBeVisible();
    await expect(lift(page)).toHaveCount(0);

    await page.route(/\/factories$/, (route) =>
      route.fulfill({ status: 500, json: { title: 'No database', status: 500 } }),
    );
    await openTheFactory(page);
    await expect(slider(page)).toBeVisible();
    await expect(lift(page)).toHaveCount(0);
  });
});

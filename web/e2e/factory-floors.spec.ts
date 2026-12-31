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

const LiftRedAtLeast = 150;
const LiftOtherColoursAtMost = 90;
const LiftGreenAndBlueApartAtMost = 15;
const RowsBetweenTwoParts = 4;

const partsOfTheRedLift = async (page: Page): Promise<number[]> =>
  page.evaluate(
    async ({ shot, redAtLeast, othersAtMost, apartAtMost, between }) => {
      const image = new Image();
      image.src = `data:image/png;base64,${shot}`;
      await image.decode();
      const { width, height } = image;
      const picture = Object.assign(document.createElement('canvas'), { width, height });
      const context = picture.getContext('2d')!;
      context.drawImage(image, 0, 0);
      const { data } = context.getImageData(0, 0, width, height);
      const parts: { from: number; to: number }[] = [];
      for (let y = 0; y < height; y++) {
        let inThisRow = 0;
        for (let at = y * width * 4; at < (y + 1) * width * 4; at += 4)
          if (
            data[at] > redAtLeast &&
            data[at + 1] < othersAtMost &&
            data[at + 2] < othersAtMost &&
            Math.abs(data[at + 1] - data[at + 2]) <= apartAtMost
          )
            inThisRow++;
        if (inThisRow < 2) continue;
        const last = parts.at(-1);
        if (last && y - last.to <= between) last.to = y;
        else parts.push({ from: y, to: y });
      }
      return parts.map(({ from, to }) => to - from + 1).filter((rows) => rows > between);
    },
    {
      shot: await shown(page),
      redAtLeast: LiftRedAtLeast,
      othersAtMost: LiftOtherColoursAtMost,
      apartAtMost: LiftGreenAndBlueApartAtMost,
      between: RowsBetweenTwoParts,
    },
  );

const liftPanel = (page: Page) => page.getByRole('group', { name: 'Floors' });

const stop = (page: Page, name: string) =>
  liftPanel(page).getByRole('button', { name: `${name},` });

const add = (page: Page, name: string) =>
  liftPanel(page).getByRole('button', { name: `Add ${name}`, exact: true });

const hide = (page: Page, name: string) =>
  liftPanel(page).getByRole('button', { name: `Hide ${name}`, exact: true });

const stopsShown = (page: Page) => liftPanel(page).locator('.stops [aria-pressed=true]');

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
    await expect(liftPanel(page).locator('.stops [aria-pressed]')).toHaveText([
      /Roof\s*89 m/,
      /4\s*77 m/,
      /3\s*65 m/,
      /2\s*53 m/,
      /1\s*41 m/,
    ]);
    const pressed = liftPanel(page).locator('[aria-pressed=true]');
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

    await liftPanel(page).getByRole('button', { name: 'All' }).click();
    await expect(pressed).toHaveCount(6);
    await expect.poll(() => shown(page)).toBe(everything);
  });

  test('are shown together: + adds the floors up to one, − hides one in the middle, and a mouse drags over several; lines end at each edge', async ({
    page,
  }) => {
    await answerWithFloors(page, { floors: 4, metresApart: 12 });
    await openTheFactory(page);
    await expect.poll(() => topsSeen(page)).toBeGreaterThan(1000);

    await hide(page, 'Roof').click();
    await expect(stopsShown(page)).toHaveText([/^4/, /^3/, /^2/, /^1/]);
    await hide(page, 'Floor 2').click();
    await hide(page, 'Floor 3').click();
    await expect(stopsShown(page)).toHaveText([/^4/, /^1/]);
    await page.mouse.move(0, 0);
    await evidence(page, 'middle-floors-hidden-in-3d', page.locator('.stage'));

    const besideTheHiddenFloors = await partsOfTheRedLift(page);
    expect(besideTheHiddenFloors).toHaveLength(2);
    const alone = [];
    for (const floor of ['Floor 4', 'Floor 1']) {
      await stop(page, floor).click();
      await expect.poll(async () => (await partsOfTheRedLift(page)).length).toBe(1);
      alone.push(...(await partsOfTheRedLift(page)));
    }
    expect(besideTheHiddenFloors).toEqual(alone);
    await add(page, 'Floor 4').click();
    await hide(page, 'Floor 2').click();
    await hide(page, 'Floor 3').click();

    await add(page, 'Floor 2').click();
    await expect(stopsShown(page)).toHaveText([/^4/, /^2/, /^1/]);
    await stop(page, 'Floor 1').click();
    await expect(hide(page, 'Floor 1')).toBeHidden();
    await add(page, 'Floor 3').click();
    await expect(stopsShown(page)).toHaveText([/^3/, /^2/, /^1/]);

    if (await touch(page)) return;
    const middleOf = async (name: string) => {
      const box = (await stop(page, name).boundingBox())!;
      return [box.x + box.width / 2, box.y + box.height / 2] as const;
    };
    await page.mouse.move(...(await middleOf('Floor 4')));
    await page.mouse.down();
    await page.mouse.move(...(await middleOf('Floor 2')), { steps: 6 });
    await expect(stopsShown(page)).toHaveText([/^4/, /^3/, /^2/]);
    await page.mouse.move(...(await middleOf('Floor 3')), { steps: 3 });
    await page.mouse.up();
    await expect(stopsShown(page)).toHaveText([/^4/, /^3/]);

    const [x, y] = await middleOf('Floor 1');
    await page.mouse.move(x, y);
    await page.mouse.down();
    await page.mouse.move(x - 300, y);
    await page.mouse.up();
    await page.mouse.move(...(await middleOf('Floor 2')), { steps: 6 });
    await expect(stopsShown(page)).toHaveText([/^4/, /^3/]);
  });

  test('scroll in the panel when there are many, each large enough to press', async ({ page }) => {
    await answerWithFloors(page, { floors: 16, metresApart: 8 });
    await openTheFactory(page);
    const [stage, panel] = [
      (await page.locator('.stage').boundingBox())!,
      (await liftPanel(page).boundingBox())!,
    ];
    expect(panel.y + panel.height).toBeLessThan(stage.y + stage.height);

    const lowest = stop(page, 'Floor 1');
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
    await expect(liftPanel(page)).toHaveCount(0);
    await expect.poll(() => topsSeen(page)).toBeGreaterThan(300);
    await letIn();
    await expect(liftPanel(page)).toBeVisible();
    await expect(slider(page)).toHaveCount(0);

    await page.goto(pages.area);
    await whole(page);
    await expect(slider(page)).toBeVisible();
    await expect(liftPanel(page)).toHaveCount(0);

    await page.route(/\/factories$/, (route) =>
      route.fulfill({ status: 500, json: { title: 'No database', status: 500 } }),
    );
    await openTheFactory(page);
    await expect(slider(page)).toBeVisible();
    await expect(liftPanel(page)).toHaveCount(0);
  });
});

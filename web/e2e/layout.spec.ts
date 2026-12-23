import { factory } from './api';
import {
  dragOver,
  expect,
  inView,
  noSidewaysScroll,
  pages,
  phone,
  test,
  touch,
  whole,
} from './test';

test.describe('the world map', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(pages.map);
    await expect(page.locator('h1')).toContainText('Development');
    await whole(page);
  });

  test('fits the screen, without sideways scroll', async ({ page }) => {
    await noSidewaysScroll(page);
  });

  test('draws its text and icons in the fonts the app serves itself', async ({ page }) => {
    const fonts = [
      '300 16px Roboto',
      '400 16px Roboto',
      '500 16px Roboto',
      '24px "Material Symbols Outlined"',
    ];
    const faces = await page.evaluate(
      (fonts) =>
        Promise.all(fonts.map(async (font) => (await document.fonts.load(font, 'a')).length)),
      fonts,
    );
    expect(faces, `faces loaded for ${fonts.join(', ')}`).toEqual([1, 1, 1, 1]);
    const logo = page.locator('mat-icon.logo');
    await expect(logo).toHaveClass(/material-symbols-outlined/);
    const box = await logo.boundingBox();
    expect(box).not.toBeNull();
    expect(box!.width, 'the icon, not its name in letters').toBeLessThan(box!.height * 1.5);
  });

  test('starts with the sidebar collapsed on a touch screen, and open with a mouse', async ({
    page,
  }) => {
    await expect(page.locator('app-sidebar section.tab')).toHaveCount((await touch(page)) ? 0 : 1);
  });

  test('keeps the snapshot picker in view, also with the sidebar collapsed', async ({ page }) => {
    if (!(await touch(page)))
      await page.getByRole('button', { name: 'Collapse the sidebar' }).click();
    await expect(page.locator('app-sidebar section.tab')).toHaveCount(0);

    await expect(page.locator('app-snapshot-picker button.current')).toBeVisible();
    await inView(page, 'app-snapshot-picker button.current');
  });

  test('folds the legend on a phone, where it would cover the map', async ({ page }) => {
    const entries = page.locator('.legend .entries');
    if (phone(page)) await expect(entries).toBeHidden();
    else await expect(entries).toBeVisible();
  });

  test('selects an area with the select button on a touch screen, and offers 3D and Arrange in view', async ({
    page,
  }) => {
    test.skip(!(await touch(page)), 'With a mouse, keys select an area: shift or ctrl and drag.');
    await page.locator('button.area-select').tap();
    await dragOver(page, '.leaflet-container', [0.3, 0.3], [0.6, 0.6]);

    await expect(page.locator('.area-choices')).toBeVisible();
    await inView(page, '.area-choices');
    await expect(page.locator('.area-choices button')).toHaveText([/3D/, /Arrange/, /Cancel/]);
  });

  test('keeps the choices for a selected area clear of an open tab on a phone', async ({
    page,
  }) => {
    test.skip(!phone(page), 'Only on a phone does a tab open over the bottom of the map.');
    await page.locator('app-sidebar nav.rail button').first().tap();
    await expect(page.locator('app-sidebar .tab')).toBeVisible();
    await page.locator('button.area-select').tap();
    await dragOver(page, '.leaflet-container', [0.3, 0.3], [0.6, 0.45]);

    await inView(page, '.area-choices');
    await page.locator('.area-choices').getByRole('button', { name: '3D' }).tap();
    await expect(page).toHaveURL(/\/area\?/);
  });

  test('draws the area to arrange with ctrl held, and opens its arrangement', async ({ page }) => {
    test.skip(await touch(page), 'A touch screen has no keys to hold.');
    await dragOver(page, '.leaflet-container', [0.3, 0.3], [0.6, 0.6], ['Control']);

    await expect(page).toHaveURL(/\/arrangement\?/);
  });

  test("shows the snapshot picker's arrow at its right edge", async ({ page }) => {
    test.skip(
      await touch(page),
      'On a touch screen the sidebar starts collapsed, with the picker as an icon.',
    );
    const button = (await page.locator('app-snapshot-picker button.current').boundingBox())!;
    const arrow = (await page
      .locator('app-snapshot-picker button.current mat-icon')
      .last()
      .boundingBox())!;

    expect(button.x + button.width - (arrow.x + arrow.width)).toBeLessThan(24);
  });
});

test.describe('the snapshot picker', () => {
  test('opens the list of snapshots', async ({ page }) => {
    await page.goto(pages.map);
    await whole(page);
    await page.locator('app-snapshot-picker button.current').click();

    await expect(page.locator('.snapshot-list a.snapshot .name')).toHaveText([
      'Truck Test World',
      'Pipe Test World',
      'Development',
      'Train Test World',
    ]);
  });

  test('says so when the list failed to load, and loads it on Try again', async ({ page }) => {
    let failures = 1;
    await page.route('**/api/v1/world/snapshots', (route) =>
      failures-- > 0
        ? route.fulfill({ status: 503, json: { title: 'Service Unavailable', status: 503 } })
        : route.fallback(),
    );
    await page.goto(pages.start);

    const snackBar = page.locator('.mat-mdc-snack-bar-container');
    await expect(snackBar).toContainText("couldn't be loaded");
    await inView(page, '.mat-mdc-snack-bar-container');
    await snackBar.getByRole('button', { name: 'Try again' }).click();

    await expect(snackBar).toBeHidden();
    await expect(page.locator('app-snapshot-picker button.current')).toBeEnabled();
  });
});

test.describe('the 3D view', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(pages.area);
    await expect(page.locator('.stage canvas')).toBeVisible();
    await expect(page.locator('.page-header')).toContainText('5 machines');
    await whole(page);
  });

  test('fits the screen, without sideways scroll', async ({ page }) => {
    await noSidewaysScroll(page);
  });

  test('draws on a canvas as big as its stage, at any pixel ratio', async ({ page }) => {
    const stage = (await page.locator('.stage').boundingBox())!;
    const canvas = (await page.locator('.stage canvas').boundingBox())!;

    expect(Math.abs(canvas.width - stage.width)).toBeLessThanOrEqual(1);
    expect(Math.abs(canvas.height - stage.height)).toBeLessThanOrEqual(1);
  });

  test('folds the legend behind a button on a phone, where it would cover the view, and opens it with that button', async ({
    page,
  }) => {
    const entries = page.locator('.status-legend .entries');
    const toggle = page.locator('.status-legend .legend-toggle');
    if (!phone(page)) {
      await expect(entries).toBeVisible();
      await expect(toggle).toBeHidden();
      return;
    }
    await expect(entries).toBeHidden();
    await expect(toggle).toHaveAttribute('aria-expanded', 'false');

    await toggle.click();
    await expect(entries).toBeVisible();
    await expect(toggle).toHaveAttribute('aria-expanded', 'true');

    await toggle.click();
    await expect(entries).toBeHidden();
  });

  test('has no snapshot picker, since an area belongs to one snapshot', async ({ page }) => {
    await page.waitForTimeout(2500);

    await expect(page.locator('app-snapshot-picker')).toHaveCount(0);
  });

  test('says how to move around with the fingers or the mouse it has', async ({ page }) => {
    const [shown, hidden] = (await touch(page)) ? ['touch', 'mouse'] : ['mouse', 'touch'];

    await expect(page.locator(`.stage .hint .${shown}`)).toBeVisible();
    await expect(page.locator(`.stage .hint .${hidden}`)).toBeHidden();
  });

  test("names in one line what a mouse can click, vehicles only where they are drawn: not in a factory's view", async ({
    page,
  }) => {
    test.skip(await touch(page), 'the hint for fingers names no pieces');
    const hint = page.locator('.stage .hint .mouse');
    const lines = () => hint.evaluate((element) => element.getClientRects().length);

    await expect(hint).toContainText(
      'Click a building, belt, pipe, lift, rail, vehicle path or vehicle to see it.',
    );
    expect(await lines()).toBe(1);

    await page.goto(`${pages.area}&factory=${factory}`);
    await expect(hint).toContainText(
      'Click a building, belt, pipe, lift, rail or vehicle path to see it.',
    );
    expect(await lines()).toBe(1);
  });

  test('starts with the sidebar collapsed on a touch screen, so the view is free', async ({
    page,
  }) => {
    await expect(page.locator('app-sidebar section.tab')).toHaveCount((await touch(page)) ? 0 : 1);
  });
});

import { expect, pages, test, touch, whole } from './test';

test.describe("a factory's building on the map", () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(pages.smelter);
    await expect(page.locator('h1')).toContainText('Development');
    await whole(page);
    const zoomIn = page.getByRole('button', { name: 'Zoom in' });
    for (let times = 0; times < 3; times++)
      await zoomIn.click({ timeout: 3000 }).catch(() => undefined);
    await expect(page.locator('.leaflet-container')).not.toHaveClass(/leaflet-zoom-anim/);
  });

  const label = (page: import('@playwright/test').Page) => page.locator('.leaflet-tooltip').last();

  const middle = async (page: import('@playwright/test').Page) => {
    const map = (await page.locator('.leaflet-container').boundingBox())!;
    return { x: map.width / 2, y: map.height / 2 };
  };

  test('shows on the first tap what it is, and that a second tap opens it', async ({ page }) => {
    test.skip(!(await touch(page)), 'With a mouse, hovering shows it.');
    await page.locator('.leaflet-container').tap({ position: await middle(page) });

    await expect(label(page)).toContainText('Iron Plates');
    await expect(label(page)).toContainText('tap again to open');
    await expect(page).toHaveURL(/\/map/);
  });

  test('opens the factory on a second tap', async ({ page }) => {
    test.skip(!(await touch(page)), 'With a mouse, the first click opens it.');
    await page.locator('.leaflet-container').tap({ position: await middle(page) });
    await expect(label(page)).toContainText('tap again to open');
    await page.locator('.leaflet-container').tap({ position: await middle(page) });

    await expect(page).toHaveURL(/\/factories\//);
    await expect(page.locator('h1')).toContainText('Iron Plates');
  });

  test('opens the factory on a tap on its label', async ({ page }) => {
    test.skip(!(await touch(page)), 'With a mouse, the first click opens it.');
    await page.locator('.leaflet-container').tap({ position: await middle(page) });
    await label(page).tap();

    await expect(page).toHaveURL(/\/factories\//);
  });

  test('opens the factory on a click with a mouse', async ({ page }) => {
    test.skip(await touch(page), 'On a touch screen, the first tap shows it.');
    await page.locator('.leaflet-container').click({ position: await middle(page) });

    await expect(page).toHaveURL(/\/factories\//);
    await expect(page.locator('h1')).toContainText('Iron Plates');
  });
});

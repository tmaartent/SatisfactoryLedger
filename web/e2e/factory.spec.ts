import { mapStoppedMoving } from './map';
import { expect, pages, test, touch, whole } from './test';

const TimeToOpenAPage = 500;

test.describe("a factory's building on the map", () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(pages.smelter);
    await expect(page.locator('h1')).toContainText('Development');
    await whole(page);
    const zoomIn = page.getByRole('button', { name: 'Zoom in' });
    for (let times = 0; times < 3; times++)
      await zoomIn.click({ timeout: 3000 }).catch(() => undefined);
    await mapStoppedMoving(page);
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

  test("stays shut on the click that ends a drag for an area, and opens on the next one's", async ({
    page,
  }) => {
    test.skip(await touch(page), 'With a mouse, shift and ctrl draw an area.');
    const map = (await page.locator('.leaflet-container').boundingBox())!;
    const { x, y } = await middle(page);
    const dragToTheFactory = async (key: string, across: number, down: number) => {
      await page.keyboard.down(key);
      await page.mouse.move(map.x + x + across, map.y + y + down);
      await page.mouse.down();
      await page.mouse.move(map.x + x, map.y + y, { steps: 4 });
      await page.mouse.up();
      await page.keyboard.up(key);
      await page.waitForTimeout(TimeToOpenAPage);
    };

    for (const key of ['Shift', 'Control']) {
      await dragToTheFactory(key, 3, 0);
      await expect(page).toHaveURL(/\/map/);
    }
    await page.locator('.leaflet-container').click({ position: { x, y } });
    await expect(page).toHaveURL(/\/factories\//);

    await page.goBack();
    await mapStoppedMoving(page);
    await dragToTheFactory('Shift', 80, 80);
    await expect(page).toHaveURL(/\/area\?/);
  });

  test('opens the factory on a click with a mouse', async ({ page }) => {
    test.skip(await touch(page), 'On a touch screen, the first tap shows it.');
    await page.locator('.leaflet-container').click({ position: await middle(page) });

    await expect(page).toHaveURL(/\/factories\//);
    await expect(page.locator('h1')).toContainText('Iron Plates');
  });
});

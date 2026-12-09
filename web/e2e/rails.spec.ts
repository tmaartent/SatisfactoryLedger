import { Page } from '@playwright/test';

import { snapshot } from './api';
import { evidence, expect, pages, test, whole } from './test';

const tracks = (page: Page) => page.locator('.leaflet-rails-pane path.track');

const toggle = (page: Page) => page.getByRole('button', { name: 'Rail layer' });

const LeafletZoomAnimation = 300;

const fluidPlatform =
  'Persistent_Level:PersistentLevel.Build_TrainDockingStationLiquid_C_2147380559';

test.describe('the rail layer on the world map', () => {
  test('draws every track along its curve, on by default, each rail network in its own colour, and its toggle hides them', async ({
    page,
  }) => {
    await page.goto(`${pages.pipes}?focus=${fluidPlatform}`);
    await whole(page);

    await expect(tracks(page)).toHaveCount(6);
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'true');
    const colours = await tracks(page).evaluateAll((paths) =>
      paths.map((path) => path.getAttribute('stroke')),
    );
    expect(new Set(colours).size).toBe(3);
    await expect(page.locator('.legend')).toContainText('Track (colour: its rail network)');
    await page.getByRole('button', { name: 'Zoom in' }).click();
    await page.waitForTimeout(LeafletZoomAnimation);
    await evidence(page, 'rail-layer', page.locator('.map'));

    await toggle(page).click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'false');
    await expect(tracks(page)).toHaveCount(0);
  });

  test("says a snapshot imported before rails were read doesn't hold the rails, and draws none", async ({
    page,
  }) => {
    await page.route(`**/api/v1/world/snapshots/${snapshot}/rails`, (route) =>
      route.fulfill({ json: { holdsRails: false, tracks: [] } }),
    );
    await page.goto(pages.map);
    await whole(page);

    await expect(page.locator('.legend')).toContainText("This snapshot doesn't hold the rails");
    await expect(toggle(page)).toHaveCount(0);
    await expect(tracks(page)).toHaveCount(0);
  });
});

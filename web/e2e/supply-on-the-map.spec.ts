import { Page } from '@playwright/test';

import { holdBack, pipes } from './api';
import { mapStoppedMoving } from './map';
import { evidence, expect, test, whole } from './test';

const icons = (page: Page) => page.locator('.supply-marker');
const mergedIcons = (page: Page) => page.getByRole('button', { name: /^\d+ sources of/ });
const singleIcon = (page: Page, source: string) =>
  page.locator('.supply-marker').and(page.getByRole('button', { name: source, exact: true }));

const colours: Record<string, string> = {
  Desc_Water_C: '#4fa8e0',
  Desc_OreCopper_C: '#c97a4a',
  Desc_Stone_C: '#c8bfa8',
  Desc_NitrogenGas_C: '#dfe6ea',
  Desc_FluidCanister_C: '#e0c34f',
};

async function drawnItemIcons(page: Page): Promise<void> {
  await page.route('**/api/v1/catalog/icons', (route) =>
    route.fulfill({ json: { gameVersion: '1.1', descriptors: Object.keys(colours) } }),
  );
  await page.route('**/api/v1/catalog/icons/*', (route) => {
    const colour = colours[new URL(route.request().url()).pathname.split('/').at(-1) ?? ''];
    return route.fulfill({
      contentType: 'image/svg+xml',
      body: `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><path d="M5 1 9 5 5 9 1 5Z" fill="${colour}"/></svg>`,
    });
  });
}

async function open(page: Page, tab: string): Promise<void> {
  const button = page.locator(`app-sidebar nav.rail button[aria-label="${tab}"]`);
  if ((await button.getAttribute('aria-pressed')) !== 'true') await button.click();
  await expect(button).toHaveAttribute('aria-pressed', 'true');
}

test.describe('the sources on the map under the supply tabs', () => {
  test.beforeEach(({ page }) => drawnItemIcons(page));

  test('come once the analysis is in, merge where they overlap, and go with their tab', async ({
    page,
  }) => {
    const letTheAnalysisIn = await holdBack(page, /\/analysis$/);
    await page.goto(`/snapshots/${pipes}/map`);
    await whole(page);
    await open(page, 'Unused supply');
    await expect(page.locator('.legend')).toContainText('Left over');
    await expect(icons(page)).toHaveCount(0);

    await letTheAnalysisIn();
    await expect(icons(page)).not.toHaveCount(0);
    await mapStoppedMoving(page);
    await expect(icons(page).filter({ hasText: 'CO' })).not.toHaveCount(0);
    await expect(mergedIcons(page).first()).toContainText(/\d+ × · [\d.]+\/min/);
    await evidence(page, 'unused-supply-as-icons', page.locator('.legend'));

    await open(page, 'Unknown supply');
    await expect(page.locator('.legend')).toContainText('Stock not known');
    await expect(page.locator('.legend')).not.toContainText('Left over');
    await expect(icons(page)).not.toHaveCount(0);
    await mapStoppedMoving(page);
    await evidence(page, 'unknown-supply-as-icons', page.locator('.legend'));

    await open(page, 'Info');
    await expect(icons(page)).toHaveCount(0);
  });

  test('come apart on a click, and a click on a single one selects it as its row does', async ({
    page,
  }) => {
    await page.goto(`/snapshots/${pipes}/map`);
    await whole(page);
    await open(page, 'Unused supply');
    await mapStoppedMoving(page);
    const water = page.getByRole('button', { name: /sources of Water/ }).first();
    const before = await water.getAttribute('aria-label');

    await water.click();
    await mapStoppedMoving(page);
    await expect(page).not.toHaveURL(/focus=/);
    await expect(page.getByRole('button', { name: before!, exact: true })).toHaveCount(0);
    await expect(singleIcon(page, 'Water Extractor')).not.toHaveCount(0);
    await evidence(page, 'merged-sources-come-apart', page.locator('.map'));

    await singleIcon(page, 'Water Extractor').first().click();
    await expect(page).toHaveURL(/focus=/);
  });
});

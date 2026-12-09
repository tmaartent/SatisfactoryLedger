// PROTOTYPE (#265), throwaway: opens the three rail variants on the recorded answers and saves a screenshot of each
// into docs/prototypes/rail-map/. Not a test. Branch prototype/rail-map only.
//
//   cd web && npx playwright test e2e/rail-map-prototype.spec.ts --project desktop
//
// The map picture isn't in the recorded answers: with the AppHost running, MAP_ART_FROM=http://localhost:4200 takes
// it from there (the rest stays recorded).
import { Page, test } from '@playwright/test';

import recorded from './fixtures/api.json' with { type: 'json' };

const answers: Record<string, { status: number; body: unknown }> = recorded.answers;
const development = '01a25715-02e7-7b34-b0bc-8dec09bb9039';
const out = '../docs/prototypes/rail-map';

async function answer(page: Page): Promise<void> {
  const artFrom = process.env['MAP_ART_FROM'];
  await page.route('**/api/v1/**', async (route) => {
    const url = new URL(route.request().url());
    const recordedAnswer = answers[`${route.request().method()} ${url.pathname}${url.search}`];
    if (recordedAnswer)
      return route.fulfill({ status: recordedAnswer.status, json: recordedAnswer.body });
    if (artFrom && /\/api\/v1\/catalog\/(map-art|icons)/.test(url.pathname)) {
      const response = await route.fetch({ url: `${artFrom}${url.pathname}${url.search}` });
      return route.fulfill({ response });
    }
    return route.fulfill({ status: 404, json: { title: 'Not recorded' } });
  });
}

async function tab(page: Page, label: string): Promise<void> {
  const button = page.locator(`app-sidebar nav.rail button[aria-label="${label}"]`);
  if ((await button.getAttribute('aria-pressed')) !== 'true') await button.click();
}

async function shot(page: Page, name: string): Promise<void> {
  await page.waitForTimeout(1200);
  await page.screenshot({ path: `${out}/${name}.png` });
}

test.use({ viewport: { width: 1600, height: 1000 } });

test('rail variants', async ({ page }) => {
  test.setTimeout(120_000);
  await answer(page);

  await page.goto(`/snapshots/${development}/map?variant=A`);
  await page.locator('.leaflet-container').waitFor();
  await tab(page, 'Trains');
  await shot(page, 'a-layer-view-trains');
  await tab(page, 'Rail design');
  await shot(page, 'a-layer-view-rail-design');
  await page.locator('.rail-tab li button').first().click();
  await shot(page, 'a-layer-view-risk-popup');

  await page.keyboard.press('ArrowRight');
  await page.waitForURL(/variant=B/);
  await tab(page, 'Rail network');
  await shot(page, 'b-block-view');

  await page.locator('app-prototype-switcher button[aria-label="Next variant"]').click();
  await page.waitForURL(/variant=C/);
  await tab(page, 'Trains');
  await shot(page, 'c-train-view-coal-express');
  await page.locator('.picker button', { hasText: 'Copper Run' }).click();
  await shot(page, 'c-train-view-copper-run');
});

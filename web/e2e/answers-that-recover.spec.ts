import { trucks } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { expect, tabLiesOverPage, test, whole } from './test';

const answers: Record<string, { body: unknown }> = recorded.answers;
const snapshot = `/api/v1/world/snapshots/${trucks}`;
const noAnswer = { status: 503, body: '' };

test.describe('a page that waits for the analysis service', () => {
  test('says why the findings are missing after a failed request, and shows them by itself once one succeeds', async ({
    page,
  }) => {
    let connected = false;
    await page.route(`**${snapshot}/analysis`, (route) =>
      connected ? route.fallback() : route.fulfill(noAnswer),
    );
    await page.goto(`/snapshots/${trucks}/map`);
    await whole(page);
    if (tabLiesOverPage(page))
      await page.getByRole('button', { name: 'Info', exact: true }).click();

    const info = page.getByRole('region', { name: 'Info' });
    await expect(info).toContainText("The findings couldn't be loaded: 503");

    connected = true;
    await expect(info.locator('app-findings-summary')).toBeVisible({ timeout: 15_000 });
    await expect(info).not.toContainText("couldn't be loaded");
  });

  test('keeps the vehicles in their tab and on the map when a later request fails', async ({
    page,
  }) => {
    let asked = 0;
    await page.route(`**${snapshot}/vehicles`, (route) => {
      asked++;
      if (asked > 1) return route.fulfill(noAnswer);
      const { body } = answers[`GET ${snapshot}/vehicles`];
      return route.fulfill({ json: Object.assign({}, body, { flowAnalysisPending: true }) });
    });
    await page.goto(`/snapshots/${trucks}/map`);
    await whole(page);
    await page.getByRole('button', { name: 'Vehicles', exact: true }).click();
    const listed = page.getByRole('list', { name: 'Vehicles' }).locator('.vehicle');
    await expect(listed).toHaveCount(28);

    await expect.poll(() => asked, { timeout: 15_000 }).toBeGreaterThan(2);

    await expect(listed).toHaveCount(28);
  });
});

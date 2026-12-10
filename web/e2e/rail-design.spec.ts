import { Page } from '@playwright/test';

import {
  evidence,
  expect,
  noSidewaysScroll,
  pages,
  phone,
  tabLiesOverPage,
  test,
  whole,
} from './test';

const LeafletZoomAnimation = 300;

const tab = (page: Page) => page.locator('section.rail-design');

const kind = (page: Page, title: string) =>
  tab(page)
    .locator('details')
    .filter({ has: page.locator('strong', { hasText: title }) });

test.describe('the Rail design tab (BR-A26)', () => {
  test("lists the rail design risks in order with a chip and count per kind, folds a kind open and highlights the picked risk's track on the map", async ({
    page,
  }) => {
    await page.goto(pages.map);
    await whole(page);
    await page.locator('app-sidebar nav.rail button[aria-label="Rail design"]').click();
    const deadEnd = kind(page, 'A dead end');

    await expect(tab(page).getByRole('heading', { name: 'Stops trains' })).toBeVisible();
    await expect(tab(page).locator('.chip')).toHaveText([
      /A dead end\s*2/,
      /Track ends not joined\s*0/,
    ]);
    await expect(deadEnd.locator('summary')).toContainText('· 2');
    await expect(kind(page, 'Track ends not joined').locator('summary')).toContainText('· 0');
    await expect(page.locator('.picked-risk')).toHaveCount(0);

    await deadEnd.locator('summary strong').click();
    await expect(deadEnd.locator('.about').first()).toContainText(
      'Satisfactory Wiki, Railway: Buffer stop.',
    );
    await expect(deadEnd.locator('li')).toHaveText([
      /Track end at 2,583, -1,908/,
      /Track end at 2,519, -1,908/,
    ]);
    await deadEnd.locator('li button').first().click();
    await expect(deadEnd.locator('li button').first()).toHaveAttribute('aria-pressed', 'true');
    await expect(page.locator('.picked-risk')).toHaveCount(1);
    await expect(page.locator('.picked-risk-place')).toHaveCount(1);
    const place = page.locator('.picked-risk-place');
    await expect(async () => {
      const before = await place.boundingBox();
      await page.waitForTimeout(LeafletZoomAnimation);
      expect(await place.boundingBox()).toEqual(before);
    }).toPass();
    if (!tabLiesOverPage(page)) await expect(place).toBeInViewport();
    if (phone(page)) await noSidewaysScroll(page);
    await evidence(page, 'rail-design-tab', tab(page), page.locator('.map'));
  });
});

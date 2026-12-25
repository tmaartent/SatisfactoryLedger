import { Page } from '@playwright/test';

import { trucks } from './api';
import { evidence, expect, noSidewaysScroll, test, whole } from './test';

const worldsMap = `/snapshots/${trucks}/map`;

const itsDrones = `**/api/v1/world/snapshots/${trucks}/drones`;

const dronesTab = (page: Page) => page.locator('app-sidebar section.drones');

const listed = (page: Page) => dronesTab(page).locator('ul[aria-label="Drones"] > li');

const port = (name: string, x: number, y: number) => ({
  id: `port ${x},${y}`,
  name,
  position: { x, y, z: 100 },
});

const ironHub = port('Iron Hub', 2300, -1400);
const copperOutpost = port('Copper Outpost', 1200, -900);
const nameless = port('', 2900, -2100);

const aFleet = {
  holdsDrones: true,
  drones: [
    {
      id: 'drone of Copper Outpost',
      home: copperOutpost,
      pairedWith: ironHub,
      queueing: { port: ironHub, seconds: 594.96 },
    },
    { id: 'drone of Iron Hub', home: ironHub, pairedWith: nameless, queueing: null },
    { id: 'drone of the nameless port', home: nameless, pairedWith: null, queueing: null },
  ],
  ports: [copperOutpost, ironHub, nameless],
};

async function openDrones(page: Page): Promise<void> {
  await page.goto(worldsMap);
  await whole(page);
  const button = page.locator('app-sidebar nav.rail button[aria-label="Drones"]');
  if ((await button.getAttribute('aria-pressed')) !== 'true') await button.click();
}

test.describe('The Drones tab', () => {
  test('says no drone flies in a world without them, that the drones are being worked out, then lists each flight with where and how long a drone was queueing, why they could not be worked out, and that a snapshot from before drones were read has to be imported again', async ({
    page,
  }) => {
    await openDrones(page);
    await expect(dronesTab(page)).toHaveText('No drone flies between two ports in this snapshot.');

    let ready = false;
    await page.route(itsDrones, (route) =>
      ready
        ? route.fulfill({ json: aFleet })
        : route.fulfill({ status: 202, json: { status: 'pending' } }),
    );
    await openDrones(page);
    await expect(dronesTab(page)).toContainText('being worked out by the analysis service');
    await expect(dronesTab(page).locator('mat-progress-bar')).toBeVisible();

    ready = true;
    await expect(listed(page).locator('.flight')).toHaveText(
      ['Copper Outpost → Iron Hub', 'Iron Hub → Unnamed'],
      { timeout: 10_000 },
    );
    await expect(dronesTab(page).locator('mat-progress-bar')).toHaveCount(0);
    await expect(listed(page).locator('.muted')).toHaveText([
      'Was queueing at Iron Hub for 9 min 55 s',
    ]);
    await noSidewaysScroll(page);
    await evidence(page, 'drones-tab', dronesTab(page));

    const reason = 'Response status code does not indicate success: 500 (Internal Server Error).';
    await page.route(itsDrones, (route) =>
      route.fulfill({
        status: 500,
        json: {
          title: "The drones of this snapshot couldn't be worked out",
          detail: reason,
          status: 500,
          code: 'World.DronesFailed',
        },
      }),
    );
    await openDrones(page);
    await expect(dronesTab(page)).toHaveText(`The drones couldn't be worked out: ${reason}`);

    await page.route(itsDrones, (route) =>
      route.fulfill({ json: { holdsDrones: false, drones: [], ports: [] } }),
    );
    await openDrones(page);
    await expect(dronesTab(page)).toContainText('Import the save again to see them.');
    await expect(listed(page)).toHaveCount(0);
  });
});

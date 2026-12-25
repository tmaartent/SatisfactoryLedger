import { Page } from '@playwright/test';

import { trucks } from './api';
import { clickHalfwayAlong, mapStoppedMoving } from './map';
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

const ironHub = port('Iron Hub', 2640, -1870);
const copperOutpost = port('Copper Outpost', 2620, -1400);
const nameless = port('', 2050, -1700);
const steelYard = port('Steel Yard', 2540, -1700);
const remoteMine = port('Remote Mine', 2040, -1900);

const aFleet = {
  holdsDrones: true,
  drones: [
    {
      id: 'drone of Copper Outpost',
      home: copperOutpost,
      pairedWith: ironHub,
      queueing: { port: ironHub, seconds: 594.96 },
    },
    { id: 'drone of Iron Hub', home: ironHub, pairedWith: steelYard, queueing: null },
    { id: 'drone of Steel Yard', home: steelYard, pairedWith: ironHub, queueing: null },
    {
      id: 'drone of the remote port',
      home: remoteMine,
      pairedWith: nameless,
      queueing: null,
    },
    { id: 'drone of the nameless port', home: nameless, pairedWith: null, queueing: null },
  ],
  ports: [copperOutpost, ironHub, nameless, remoteMine, steelYard],
};

const itsFlights = [
  'Copper Outpost → Iron Hub',
  'Iron Hub → Steel Yard',
  'Steel Yard → Iron Hub',
  'Remote Mine → Unnamed',
];

const backToIronHub = itsFlights.indexOf('Steel Yard → Iron Hub');

const lines = (page: Page, marks = '') => page.locator(`path.flight-line${marks}`);

const arrows = (page: Page) => page.locator('.flight-line-arrow');

const toggle = (page: Page) => page.getByRole('button', { name: 'Flight line layer' });

const chosenRow = (page: Page) => dronesTab(page).locator('button[aria-pressed="true"]');

const endsUnderTheSidebarOrAButton = (page: Page) =>
  lines(page, '.chosen').evaluate((line: SVGPathElement) =>
    [0, line.getTotalLength()].filter((along) => {
      const { x, y } = line.getPointAtLength(along);
      const end = new DOMPoint(x, y).matrixTransform(line.getScreenCTM()!);
      return document.elementFromPoint(end.x, end.y)?.closest('app-sidebar, .layer-toggles');
    }),
  );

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
    await expect(listed(page).locator('.flight')).toHaveText(itsFlights, { timeout: 10_000 });
    await expect(dronesTab(page).locator('mat-progress-bar')).toHaveCount(0);
    await expect(listed(page).locator('.muted')).toHaveText([
      'Was queueing at Iron Hub for 9 min 55 s',
    ]);
    await noSidewaysScroll(page);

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
    await expect(lines(page)).toHaveCount(0);
    await expect(toggle(page)).toHaveCount(0);
  });
});

test.describe('The flight lines on the map', () => {
  test('are drawn thin and white with their arrow, two apart for two ports flying to each other, are chosen from the map and from their row, let go again, and hidden with their button', async ({
    page,
  }) => {
    await page.route(itsDrones, (route) => route.fulfill({ json: aFleet }));
    await page.goto(worldsMap);
    await whole(page);
    await expect(lines(page)).toHaveCount(itsFlights.length);
    await expect(arrows(page)).toHaveCount(itsFlights.length);
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'true');
    for (const line of await lines(page).all()) {
      await expect(line).toHaveAttribute('stroke', '#ffffff');
      await expect(line).toHaveAttribute('stroke-width', '1.5');
    }
    await mapStoppedMoving(page);
    await evidence(page, 'flight-lines', page.locator('.map'));

    await clickHalfwayAlong(page, lines(page).nth(backToIronHub));
    await expect(chosenRow(page)).toHaveText(itsFlights[backToIronHub]);
    await expect(chosenRow(page)).toBeInViewport();
    await expect(lines(page, '.chosen')).toHaveAttribute('stroke', '#ffeb3b');
    await expect(lines(page, '.chosen')).toHaveAttribute('stroke-width', '5');
    await expect(lines(page, ':not(.chosen)[stroke-opacity="0.5"]')).toHaveCount(
      itsFlights.length - 1,
    );
    await mapStoppedMoving(page);
    await expect(lines(page, '.chosen')).toBeInViewport({ ratio: 1 });
    expect(await endsUnderTheSidebarOrAButton(page)).toEqual([]);
    await noSidewaysScroll(page);
    await evidence(page, 'flight-line-chosen', page.locator('.map'), dronesTab(page));

    await chosenRow(page).click();
    await expect(chosenRow(page)).toHaveCount(0);
    await expect(lines(page, '[stroke="#ffffff"][stroke-opacity="0.85"]')).toHaveCount(
      itsFlights.length,
    );

    const itsWay = page.locator('path.flight-line-touch').first();
    const before = await itsWay.boundingBox();
    await listed(page).nth(0).getByRole('button').click();
    await expect(chosenRow(page).locator('.flight')).toHaveText(itsFlights[0]);
    await expect(lines(page, '.chosen')).toHaveCount(1);
    await mapStoppedMoving(page);
    await expect(lines(page, '.chosen')).toBeInViewport({ ratio: 1 });
    expect(await itsWay.boundingBox()).not.toEqual(before);

    await page.getByRole('button', { name: 'Collapse the sidebar' }).click();
    await toggle(page).click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'false');
    await expect(lines(page)).toHaveCount(0);
    await expect(arrows(page)).toHaveCount(0);
    await toggle(page).click();
    await expect(lines(page)).toHaveCount(itsFlights.length);
  });
});

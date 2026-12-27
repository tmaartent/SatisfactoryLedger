import { Locator, Page } from '@playwright/test';

import { trucks } from './api';
import { clickHalfwayAlong, mapStoppedMoving } from './map';
import { evidence, expect, noSidewaysScroll, test, whole } from './test';

const PixelsOffByRounding = 2;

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

const coalValley = port('Coal Valley', 2300, -1450);
const quartzRidge = port('Quartz Ridge', 2060, -1430);

const kind = (kind: string, title: string, summary: string, order = 'stopsTheDrone') => ({
  kind,
  title,
  summary,
  source: 'The drone risks settled for the ledger',
  sourceUrl: 'https://github.com/tmaartent/SatisfactoryLedger/issues/467',
  order,
  count: 1,
  notCheckedBecause: null,
});

const aFleet = {
  holdsDrones: true,
  drones: [
    {
      id: 'drone of Copper Outpost',
      home: copperOutpost,
      pairedWith: ironHub,
      queueing: { port: ironHub, seconds: 594.96 },
      riskIndexes: [3],
    },
    {
      id: 'drone of Iron Hub',
      home: ironHub,
      pairedWith: steelYard,
      queueing: null,
      riskIndexes: [0, 3],
    },
    {
      id: 'drone of Steel Yard',
      home: steelYard,
      pairedWith: ironHub,
      queueing: null,
      riskIndexes: [0, 3],
    },
    {
      id: 'drone of the remote port',
      home: remoteMine,
      pairedWith: nameless,
      queueing: null,
      riskIndexes: [5],
    },
    {
      id: 'drone of Coal Valley',
      home: coalValley,
      pairedWith: copperOutpost,
      queueing: null,
      riskIndexes: [2, 4],
    },
    {
      id: 'drone of Quartz Ridge',
      home: quartzRidge,
      pairedWith: coalValley,
      queueing: null,
      riskIndexes: [],
    },
    {
      id: 'drone of the nameless port',
      home: nameless,
      pairedWith: null,
      queueing: null,
      riskIndexes: [],
    },
  ],
  ports: [
    {
      port: steelYard,
      pairedWith: ironHub,
      flatDistanceMetres: 197.23,
      canRefuel: true,
      basedIndexes: [2],
      flyingInIndexes: [1],
      queueingIndexes: [],
      riskIndexes: [],
    },
    {
      port: nameless,
      pairedWith: null,
      flatDistanceMetres: null,
      canRefuel: false,
      basedIndexes: [6],
      flyingInIndexes: [3],
      queueingIndexes: [],
      riskIndexes: [1],
    },
  ],
  risks: [
    { kind: 'portWithoutPower', port: steelYard, numbers: [] },
    { kind: 'droneWithoutPairing', port: nameless, numbers: [] },
    { kind: 'noFuelAtEitherPort', port: coalValley, numbers: [] },
    {
      kind: 'crowdedPort',
      port: ironHub,
      numbers: [
        { name: 'drones', value: 3, unit: null },
        { name: 'dock busy', value: 137.4, unit: '%' },
      ],
    },
    { kind: 'nothingToCarry', port: coalValley, numbers: [] },
    { kind: 'nothingToCarry', port: remoteMine, numbers: [] },
  ],
  riskKinds: [
    kind(
      'portWithoutPower',
      'Port without power',
      'No power line runs to this drone port, so it docks no drone: not its own, and none that flies there. Connect it to the power grid.',
    ),
    kind(
      'droneWithoutPairing',
      'Drone without a pairing',
      "A drone has its home at this port, but the port isn't paired with another one, so the drone has nowhere to fly to. Pair the port.",
    ),
    kind(
      'noFuelAtEitherPort',
      'No fuel at either port',
      'Neither of the two ports has fuel in its slot or on a belt into its fuel input, so the drone stays home once the energy it has left is used up. Bring fuel to one of them.',
      'stopsItLater',
    ),
    {
      ...kind(
        'crowdedPort',
        'Crowded port',
        'The drones using this port, its own included, need its dock for more time than there is, so they queue there. The times of docking and flying are lowest estimates, so the dock can be busier than this. Pair some of the drones with another port.',
        'delaysOrWastes',
      ),
      notCheckedBecause:
        'Not checked at Coal Valley: no speed is known for the fuel of the drone from Quartz Ridge.\nIf the game file was imported before drone speeds were read, import it and then the save again.',
    },
    kind(
      'nothingToCarry',
      'Nothing to carry',
      'Neither of the two ports has anything to send, in its inventory, or on a belt or in a container on the line into its cargo input, so the drone burns fuel for nothing. Bring cargo to one of them.',
      'delaysOrWastes',
    ),
  ],
  risksNotCheckedBecause: null,
};

const fromBeforeDronesWereRead = {
  ...aFleet,
  holdsDrones: false,
  drones: [],
  ports: [],
  risks: [],
  risksNotCheckedBecause:
    "The snapshot doesn't hold its drones: import the save again to check this.",
};

const itsFlights = [
  'Copper Outpost → Iron Hub',
  'Iron Hub → Steel Yard',
  'Steel Yard → Iron Hub',
  'Remote Mine → Unnamed',
  'Coal Valley → Copper Outpost',
  'Quartz Ridge → Coal Valley',
];

const itsRows = [
  'Iron Hub → Steel Yard',
  'Steel Yard → Iron Hub',
  'Unnamed',
  'Coal Valley → Copper Outpost',
  'Copper Outpost → Iron Hub',
  'Remote Mine → Unnamed',
  'Quartz Ridge → Coal Valley',
];

const itsColours = ['#26c6da', '#ffca28', '#9ccc65', '#f06292', '#9575cd', '#26c6da'];
const ofTheNamelessPort = '#f06292';

const colourOf = (flight: string) => itsColours[itsFlights.indexOf(flight)];

const backToIronHub = itsFlights.indexOf('Steel Yard → Iron Hub');

const lines = (page: Page, marks = '') => page.locator(`path.flight-line${marks}`);

const ring = (page: Page) => page.locator('path.port-without-a-flight');

const liesUnderTheLegend = (shape: Locator) =>
  shape.evaluate((element) => {
    const { x, y, width, height } = element.getBoundingClientRect();
    const onTop = document.elementFromPoint(x + width / 2, y + height / 2);
    return Boolean(onTop?.closest('.legend'));
  });

const arrows = (page: Page) => page.locator('.flight-line-arrow');

const toggle = (page: Page) => page.getByRole('button', { name: 'Flight line layer' });

const rowOf = (page: Page, name: string) =>
  listed(page).nth(itsRows.indexOf(name)).locator('button.row');

const risksOfTheChosenRow = (page: Page) =>
  dronesTab(page).getByRole('list', { name: 'Its risks' }).getByRole('button');

const chosenRisk = (page: Page) =>
  dronesTab(page).getByRole('region', { name: 'Chosen drone risk' });

const chosenRow = (page: Page) => dronesTab(page).locator('button.row[aria-expanded="true"]');

const endsOfTheChosenLine = (page: Page) =>
  lines(page, '.chosen').evaluate((line: SVGPathElement) => {
    const [home, pairedWith] = [0, line.getTotalLength()].map((along) => {
      const { x, y } = line.getPointAtLength(along);
      const end = new DOMPoint(x, y).matrixTransform(line.getScreenCTM()!);
      return { x: end.x, y: end.y };
    });
    return { home, pairedWith };
  });

const endsUnderTheSidebarOrAButton = async (page: Page) =>
  page.evaluate(
    (ends) =>
      ends.filter(({ x, y }) =>
        document.elementFromPoint(x, y)?.closest('app-sidebar, .layer-toggles'),
      ),
    Object.values(await endsOfTheChosenLine(page)),
  );

async function openDrones(page: Page): Promise<void> {
  await page.goto(worldsMap);
  await whole(page);
  const button = page.locator('app-sidebar nav.rail button[aria-label="Drones"]');
  if ((await button.getAttribute('aria-pressed')) !== 'true') await button.click();
}

test.describe('The Drones tab', () => {
  test('says no drone flies in a world without them, that the drones are being worked out, then lists those with a risk first, each with its number of risks and its first one, and where and how long a drone was queueing, why they could not be worked out, and that a snapshot from before drones were read has to be imported again', async ({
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
    await expect(listed(page).locator('.flight')).toHaveText(itsRows, { timeout: 10_000 });
    await expect(dronesTab(page).locator('mat-progress-bar')).toHaveCount(0);
    await expect(listed(page).locator('.risk-count')).toHaveText([
      '2',
      '2',
      '1',
      '2',
      '1',
      '1',
      '0',
    ]);
    await expect(listed(page).locator('.first-risk')).toHaveText([
      'Port without power · Steel Yard',
      'Port without power · Steel Yard',
      'Drone without a pairing · Unnamed',
      'No fuel at either port · Coal Valley',
      'Crowded port · Iron Hub',
      'Nothing to carry · Remote Mine',
    ]);
    await expect(listed(page).locator('.no-flight')).toHaveText(['no flight']);
    await expect(listed(page).locator('.queueing')).toHaveText([
      'Was queueing at Iron Hub for 9 min 55 s',
    ]);
    await dronesTab(page).getByText('Not fully checked: Crowded port').click();
    await expect(dronesTab(page).locator('details li')).toHaveText([
      'Not checked at Coal Valley: no speed is known for the fuel of the drone from Quartz Ridge.',
      'If the game file was imported before drone speeds were read, import it and then the save again.',
    ]);
    await evidence(page, 'drone-risks-not-checked', dronesTab(page));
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

    await page.route(itsDrones, (route) => route.fulfill({ json: fromBeforeDronesWereRead }));
    await openDrones(page);
    await expect(dronesTab(page)).toContainText('Import the save again to see them.');
    await expect(dronesTab(page)).toContainText('Drone risks not checked:');
    await expect(listed(page)).toHaveCount(0);
    await expect(lines(page)).toHaveCount(0);
    await expect(toggle(page)).toHaveCount(0);
  });
});

test.describe('The flight lines on the map', () => {
  test('are drawn each in the colour of its drone, with their arrow, are chosen from the map and from their row, show the port a risk is about, as a port without a flight is shown, are let go again, and hidden with their button', async ({
    page,
  }) => {
    await page.route(itsDrones, (route) => route.fulfill({ json: aFleet }));
    await page.goto(worldsMap);
    await whole(page);
    await expect(lines(page)).toHaveCount(itsFlights.length);
    await expect(arrows(page)).toHaveCount(itsFlights.length);
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'true');
    for (const [index, colour] of itsColours.entries()) {
      await expect(lines(page).nth(index)).toHaveAttribute('stroke', colour);
      await expect(lines(page).nth(index)).toHaveAttribute('stroke-width', '2.5');
    }
    await mapStoppedMoving(page);
    await evidence(page, 'flight-lines', page.locator('.map'));

    await clickHalfwayAlong(page, lines(page).nth(backToIronHub));
    await expect(chosenRow(page).locator('.flight')).toHaveText(itsFlights[backToIronHub]);
    await expect(chosenRow(page)).toBeInViewport();
    await expect(lines(page, '.chosen')).toHaveAttribute('stroke', itsColours[backToIronHub]);
    await expect(lines(page, '.chosen')).toHaveAttribute('stroke-width', '5');
    await expect(lines(page, ':not(.chosen)[stroke-opacity="0.5"]')).toHaveCount(
      itsFlights.length - 1,
    );
    await mapStoppedMoving(page);
    await expect(lines(page, '.chosen')).toBeInViewport({ ratio: 1 });
    expect(await endsUnderTheSidebarOrAButton(page)).toEqual([]);
    await noSidewaysScroll(page);
    await evidence(page, 'flight-line-chosen', page.locator('.map'), dronesTab(page));

    await risksOfTheChosenRow(page).nth(0).click();
    await expect(chosenRisk(page)).toContainText('No power line runs to this drone port');
    await expect(chosenRisk(page).getByRole('link')).toHaveCount(0);
    await expect(lines(page, '.chosen')).toHaveCount(1);
    await mapStoppedMoving(page);
    const { home: steelYardInFocus } = await endsOfTheChosenLine(page);
    await risksOfTheChosenRow(page).nth(1).click();
    await expect(chosenRisk(page)).toContainText('so they queue there');
    await mapStoppedMoving(page);
    const { pairedWith: ironHubInFocus } = await endsOfTheChosenLine(page);
    expect(
      Math.hypot(ironHubInFocus.x - steelYardInFocus.x, ironHubInFocus.y - steelYardInFocus.y),
    ).toBeLessThan(PixelsOffByRounding);

    await rowOf(page, 'Copper Outpost → Iron Hub').click();
    await expect(lines(page, '.chosen')).toHaveAttribute(
      'stroke',
      colourOf('Copper Outpost → Iron Hub'),
    );
    await risksOfTheChosenRow(page).click();
    await expect(chosenRisk(page)).toContainText('so they queue there');
    await expect(chosenRisk(page).getByText('3 drones')).toBeVisible();
    await expect(chosenRisk(page).getByText('dock busy: 137.4 %')).toBeVisible();
    await noSidewaysScroll(page);
    await mapStoppedMoving(page);
    await evidence(page, 'drone-crowded-port', page.locator('.map'), dronesTab(page));

    await rowOf(page, 'Coal Valley → Copper Outpost').click();
    await expect(lines(page, '.chosen')).toHaveAttribute(
      'stroke',
      colourOf('Coal Valley → Copper Outpost'),
    );
    await risksOfTheChosenRow(page).nth(0).click();
    await expect(chosenRisk(page)).toContainText('Stops it later');
    await expect(chosenRisk(page)).toContainText('stays home once the energy it has left');
    await risksOfTheChosenRow(page).nth(1).click();
    await expect(chosenRisk(page)).toContainText('Delays or wastes');
    await expect(chosenRisk(page)).toContainText('burns fuel for nothing');
    await expect(chosenRisk(page).getByRole('heading')).toBeInViewport({ ratio: 1 });
    await noSidewaysScroll(page);
    await mapStoppedMoving(page);
    await evidence(page, 'drone-risks-of-a-flight', page.locator('.map'), dronesTab(page));

    await rowOf(page, 'Unnamed').click();
    await expect(chosenRisk(page)).toHaveCount(0);
    await risksOfTheChosenRow(page).click();
    await expect(chosenRisk(page)).toContainText("the port isn't paired with another one");
    await expect(chosenRisk(page).getByRole('heading')).toBeInViewport({ ratio: 1 });
    await expect(lines(page, '.chosen')).toHaveCount(0);
    await expect(ring(page)).toHaveAttribute('stroke', ofTheNamelessPort);
    await mapStoppedMoving(page);
    await expect(ring(page)).toBeInViewport({ ratio: 1 });
    expect(await liesUnderTheLegend(ring(page))).toBe(false);
    await noSidewaysScroll(page);
    await evidence(page, 'drone-risk-of-a-port', page.locator('.map'), dronesTab(page));
    await chosenRisk(page).getByRole('button', { name: 'Clear' }).click();
    await expect(chosenRisk(page)).toHaveCount(0);
    await expect(ring(page)).toHaveCount(1);

    await chosenRow(page).click();
    await expect(chosenRow(page)).toHaveCount(0);
    await expect(ring(page)).toHaveCount(0);
    await expect(lines(page, '[stroke-opacity="0.85"]')).toHaveCount(itsFlights.length);

    const withoutARisk = 'Quartz Ridge → Coal Valley';
    const itsWay = page.locator('path.flight-line-touch').nth(itsFlights.indexOf(withoutARisk));
    const before = await itsWay.boundingBox();
    await rowOf(page, withoutARisk).click();
    await expect(chosenRow(page).locator('.flight')).toHaveText(withoutARisk);
    await expect(dronesTab(page)).toContainText('No drone risks found.');
    await expect(lines(page, '.chosen')).toHaveAttribute('stroke', colourOf(withoutARisk));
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

    await toggle(page).click();
    await expect(lines(page)).toHaveCount(0);
    await page.locator('app-sidebar nav.rail button[aria-label="Drones"]').click();
    await dronesTab(page).locator('button.row').first().click();
    await risksOfTheChosenRow(page).first().click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'true');
    await expect(lines(page)).toHaveCount(itsFlights.length);
  });
});

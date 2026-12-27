import { Page } from '@playwright/test';

import { factory, trucks } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { evidence, expect, pages, phone, tabLiesOverPage, test, touch, whole } from './test';
import { expectInTheMiddleOfTheSeenPart, lit, pointAtTheLitRisk } from './scene';

const areaAroundB2sCrossingsAndTheHalfBuiltNetwork = `/snapshots/${trucks}/area?x0=228000&y0=-178000&x1=246000&y1=-158000`;

const areaAroundAStationWhereNoVehicleRefuels = `/snapshots/${trucks}/area?x0=237000&y0=-161500&x1=240700&y1=-158000`;

const areaWhereTwoTrucksStoodStuck = `/snapshots/${trucks}/area?x0=234000&y0=-170500&x1=239500&y1=-165000`;

const mapAnswer = `GET /api/v1/world/snapshots/${trucks}/map`;

const vehiclesAnswer = `GET /api/v1/world/snapshots/${trucks}/vehicles`;

const answers: Record<string, { body: unknown }> = recorded.answers;

interface RecordedPath {
  id: string;
  unused: boolean;
  legacy: boolean;
  condition: string;
  curve: { location: { x: number; y: number } }[];
  verdicts: { virtualLengthMetres: number }[];
}

const litPath = [49, 162, 255];

const litLegacyPath = [155, 122, 214];

const litUnusedPath = [45, 94, 139];

const litCrossing = [79, 231, 107];

const litPickedPath = [255, 255, 255];

const litPickedRisk = [255, 235, 59];

const litTruck = [255, 211, 42];

const litTruckStation = [180, 74, 197];

function mapWithTheLongestPlainPathMadeLegacy(): { vehiclePaths: RecordedPath[] } {
  const map: { vehiclePaths: RecordedPath[] } = JSON.parse(JSON.stringify(answers[mapAnswer].body));
  const inArea = (path: RecordedPath) =>
    path.curve.some(({ location: { x, y } }) => x > 2280 && x < 2460 && y > -1780 && y < -1580);
  const [longest] = map.vehiclePaths
    .filter((path) => inArea(path) && path.condition === 'connected' && !path.unused)
    .sort((a, b) => b.verdicts[0].virtualLengthMetres - a.verdicts[0].virtualLengthMetres);
  longest.legacy = true;
  return map;
}

async function openLegend(page: Page): Promise<void> {
  if (phone(page)) await page.locator('.status-legend .legend-toggle').click();
  await expect(page.locator('.status-legend .entries')).toBeVisible();
}

const masks = (page: Page) => [
  page.locator('.stage > :not(canvas)'),
  page.locator('app-sidebar'),
  page.locator('app-sidebar .tab'),
];

const vehiclePathInfo = (page: Page) => page.getByRole('region', { name: 'Vehicle path' });

const vehiclesTab = (page: Page) => page.locator('app-sidebar section.vehicles');

const chosenVehicle = (page: Page) =>
  vehiclesTab(page).getByRole('region', { name: 'Chosen vehicle' });

async function placeInside(page: Page, colour: number[], reach: number) {
  const find = async () => (await lit(page, colour, masks(page), reach)).inside;
  await expect.poll(find).not.toBeNull();
  return (await find())!;
}

test.describe('the vehicle paths in the 3D view of an area', () => {
  test('draws the paths lying in the area as flat ribbons, in the colour of their condition, marking legacy paths and an unused network as on the map, with their key in the legend; a pressed path lights up white and shows in the Info panel, and the Vehicles tab lists the vehicles of the area, drawing the route of the chosen one and saying when it stood outside the area', async ({
    page,
  }) => {
    await page.route(`**/api/v1/world/snapshots/${trucks}/map`, (route) =>
      route.fulfill({ json: mapWithTheLongestPlainPathMadeLegacy() }),
    );
    await page.goto(areaAroundB2sCrossingsAndTheHalfBuiltNetwork);
    await whole(page);

    await openLegend(page);
    const keys = page.locator('.status-legend .vehicle-path-key');
    await expect(keys).toHaveText([
      'Vehicle path connected at both ends',
      'Intersecting vehicle path',
      'Legacy path (made from a route recorded before 1.2)',
      'Path on an unused vehicle path network (no vehicle stops on it)',
    ]);
    await expect
      .poll(async () => (await lit(page, litPath, masks(page))).count)
      .toBeGreaterThan(300);
    await evidence(page, 'vehicle-paths-in-3d', page.locator('.stage'), keys.first());

    if (phone(page)) {
      await page.locator('.status-legend .legend-toggle').click();
      await expect(page.locator('.status-legend .entries')).toBeHidden();
    }
    expect((await lit(page, litLegacyPath, masks(page))).count).toBeGreaterThan(30);
    expect((await lit(page, litUnusedPath, masks(page))).count).toBeGreaterThan(30);
    const { inside: onThePath } = await lit(page, litPath, masks(page), 1);
    expect(onThePath).not.toBeNull();
    await page.locator('.stage canvas').click({ position: onThePath! });
    const info = vehiclePathInfo(page);
    await expect(info).toBeVisible();
    await expect(info).toContainText('Vehicles that can drive it: ');
    await expect(info).toContainText(/Average length: \d+\.\d m/);
    const viewUncovered = !tabLiesOverPage(page);
    if (viewUncovered) {
      await expect
        .poll(async () => (await lit(page, litPickedPath, masks(page))).count)
        .toBeGreaterThan(50);
      await evidence(page, 'vehicle-path-in-3d-info', page.locator('.stage'), info);
    } else await evidence(page, 'vehicle-path-in-3d-info', info);

    await page.locator('app-sidebar nav.rail button[aria-label="Vehicles"]').click();
    const tab = vehiclesTab(page);
    const listed = tab.locator('ul[aria-label="Vehicles"] > li');
    const ofTheArea = vehiclesOfTheArea();
    expect(ofTheArea.length).toBeGreaterThan(0);
    expect(ofTheArea.length).toBeLessThan(recordedFleet().length);
    await expect(listed).toHaveCount(ofTheArea.length);
    const names = await listed.locator('.name').allInnerTexts();
    expect([...names].sort()).toEqual(ofTheArea.map(nameShown).sort());
    const counts = (await listed.locator('.risk-count').allInnerTexts()).map(Number);
    const withARisk = counts.filter((count) => count > 0).length;
    expect(withARisk).toBeGreaterThan(0);
    expect(counts.slice(withARisk).every((count) => count === 0)).toBe(true);
    const { name } = ofTheArea.find((vehicle) => vehicle.name !== '')!;
    const row = listed.nth(names.indexOf(name));
    const colour = rgbOf(await row.evaluate((li) => li.style.getPropertyValue('--vehicle')));
    const litInColour = async () => (await lit(page, colour, masks(page))).count;
    await row.locator('button.vehicle').click();
    const chosen = chosenVehicle(page);
    await expect(chosen.getByRole('heading', { level: 3 })).toContainText(name);
    await expect(chosen).toContainText('Route length');
    let withRoute = 0;
    if (viewUncovered) {
      await expect.poll(litInColour).toBeGreaterThan(300);
      withRoute = await litInColour();
      await evidence(page, 'vehicle-route-in-3d', page.locator('.stage'), chosen);
    }

    await row.locator('button.vehicle').click();
    await expect(chosen).toHaveCount(0);
    if (viewUncovered) await expect.poll(litInColour).toBeLessThan(withRoute - 300);

    const outside = listed.filter({ hasText: 'Unable to reach station' });
    const itsColour = rgbOf(await outside.evaluate((li) => li.style.getPropertyValue('--vehicle')));
    const litInItsColour = async () => (await lit(page, itsColour, masks(page))).count;
    const withoutItsRoute = await litInItsColour();
    await outside.locator('button.vehicle').click();
    const itStoodOutside = chosen.getByText('Stood outside this area when the game was saved');
    await itStoodOutside.scrollIntoViewIfNeeded();
    await expect(itStoodOutside).toBeInViewport({ ratio: 0.99 });
    await expect.poll(litInItsColour).toBeGreaterThan(withoutItsRoute + 300);
    await evidence(page, 'vehicle-that-stood-outside', chosen);
  });

  test('lists in the Info panel the vehicles whose route drives over a pressed path, and a name pressed there selects its vehicle in the Vehicles tab', async ({
    page,
  }) => {
    const info = vehiclePathInfo(page);

    await page.goto(areaWhereTwoTrucksStoodStuck);
    await whole(page);
    await page
      .locator('.stage canvas')
      .click({ position: await placeInside(page, litCrossing, 4) });
    const names = info.getByRole('list', { name: 'Vehicles whose route drives here' });
    await expect(names.locator('.name').first()).toBeVisible();
    await expect(info).toContainText(/Average length: \d+\.\d m/);
    const last = names.getByRole('button').last();
    await last.scrollIntoViewIfNeeded();
    await expect(last).toBeInViewport({ ratio: 0.99 });
    await evidence(page, 'vehicles-of-a-path-in-3d', page.locator('.stage'), last);
    await last.click({ trial: true });
    await page.getByRole('button', { name: 'Collapse the sidebar' }).click({ trial: true });
    const nameInTheCard = await last.locator('.name').innerText();
    await last.click();
    const selectedRow = vehiclesTab(page).locator('button.vehicle[aria-expanded="true"]');
    await expect(selectedRow.locator('.name')).toHaveText(nameInTheCard);
    await expect(selectedRow).toBeInViewport();
    await expect(chosenVehicle(page).getByRole('heading', { level: 3 })).toContainText(
      nameInTheCard,
    );
  });

  test('draws a vehicle that stood in the area, and pressing it selects it in the Vehicles tab; a pressed truck station shows in the Info panel whether vehicles refuel there', async ({
    page,
  }) => {
    const itsRow = vehiclesTab(page).locator('button.vehicle', { hasText: 'B1 WRONG LOOP 2' });
    const chosen = chosenVehicle(page);
    const onTheTruck = () => placeInside(page, litTruck, 1);

    await page.goto(areaWhereTwoTrucksStoodStuck);
    await whole(page);
    const itsPlace = await onTheTruck();
    await evidence(page, 'vehicles-in-3d', page.locator('.stage'));
    if (!(await touch(page))) {
      await page.locator('.stage canvas').hover({ position: itsPlace });
      const text = page.locator('.stage').getByRole('tooltip');
      await expect(text).toContainText('B1 WRONG LOOP 2');
      await expect(text).toContainText('Truck');
      await expect(text).toContainText('Vehicle has spent too long waiting for a junction');
      await expect(text).toContainText('Stood here when the game was saved');
      await evidence(page, 'vehicle-text-in-3d', text);
    }
    await page.locator('.stage canvas').click({ position: itsPlace });
    await expect(itsRow).toHaveAttribute('aria-expanded', 'true');
    await expect(itsRow).toBeInViewport();
    await expect(chosen).toContainText('Stood in this area when the game was saved');
    await expect
      .poll(async () => (await lit(page, litPickedRisk, masks(page))).count)
      .toBeGreaterThan(20);
    await evidence(page, 'chosen-vehicle-in-3d', page.locator('.stage'), chosen);
    await page.locator('.stage canvas').click({ position: await onTheTruck() });
    await expect(itsRow).toHaveAttribute('aria-expanded', 'true');

    await page.goto(areaAroundAStationWhereNoVehicleRefuels);
    await whole(page);
    const station = await lit(page, litTruckStation, masks(page));
    expect(station.inside).not.toBeNull();
    await page.locator('.stage canvas').click({ position: station.inside! });
    const stationInfo = page.locator('app-sidebar').filter({ hasText: 'No vehicle refuels here' });
    await expect(stationInfo).toContainText('Truck Station');
    await expect(stationInfo).toContainText(
      'No vehicle refuels here: its Packaged Ionized Fuel burns nothing',
    );
    await expect(stationInfo).toContainText('Fuel in its slot: Packaged Ionized Fuel');
    await expect(stationInfo).toContainText(/Held at the save: /);
    await evidence(page, 'truck-station-in-3d-info', stationInfo);
  });

  test("See in 3D on the map opens the area around the chosen vehicle path design risk, also on an unused network, with it chosen in the Path design tab that lists the area's risks only, lit and framed, its card shown by hover or tap, also once the link is reloaded", async ({
    page,
  }) => {
    const deadEnd = 'Path node at 2,378, -1,556: paths only leave';
    const risks = recordedPathDesignRisks();
    risks.risks.find((risk) => risk.way === 'onlyLeave')!.unused = true;
    await page.route(`**${pathDesignRisksPath}`, (route) => route.fulfill({ json: risks }));
    const tabButton = page.locator('app-sidebar nav.rail button[aria-label="Path design"]');
    const tab = page.locator('app-sidebar section.path-design');
    const chosen = tab.getByRole('region', { name: 'Chosen vehicle path design risk' });
    const seeIn3d = tab.getByRole('link', { name: 'See in 3D' });

    await page.goto(`/snapshots/${trucks}/map`);
    await whole(page);
    await tabButton.click();
    await expect(tab.locator('summary')).toHaveText([/Station off the paths/, /Dead end/]);
    await expect(seeIn3d).toHaveCount(0);
    await tab.getByRole('checkbox', { name: /^Unused vehicle path networks too/ }).check();
    await tab.locator('summary strong', { hasText: 'Dead end' }).click();
    await tab.getByRole('button', { name: deadEnd }).click();
    await seeIn3d.click();
    await expect(page).toHaveURL(
      /\/area\?x0=\d+&y0=-\d+&x1=\d+&y1=-\d+&pathDesign=deadEnd&at=Persistent_Level/,
    );

    const expectChosenAndLit = async () => {
      await whole(page);
      await expect.poll(async () => (await lit(page, litPickedRisk)).count).toBeGreaterThan(300);
      if (tabLiesOverPage(page)) await tabButton.click();
      await expect(chosen.getByRole('heading', { name: 'Dead end' })).toBeVisible();
      await expect(chosen).toContainText('Stops vehicles');
      await expect(chosen).toContainText(deadEnd);
      await expect(tab.locator('summary')).toHaveText([
        /Station off the paths\s*· 0/,
        /Dead end\s*· 1/,
      ]);
      await expect(tab.getByRole('checkbox', { name: 'Show Dead end' })).toBeChecked();
      await expect(seeIn3d).toHaveCount(0);
    };
    await expectChosenAndLit();
    if (phone(page)) await expectInTheMiddleOfTheSeenPart(page, litPickedRisk);
    await evidence(page, 'path-design-risk-in-3d', page.locator('.stage'), chosen, tab);

    await page.reload();
    await expectChosenAndLit();

    if (tabLiesOverPage(page)) {
      await tabButton.click();
      await expect(tab).toBeHidden();
    }
    await pointAtTheLitRisk(page, litPickedRisk, async (card) => {
      await expect(card).toContainText('Stops vehicles');
      await expect(card).toContainText('Dead end');
      await expect(card).toContainText(deadEnd);
      await evidence(page, 'path-design-card-in-3d', card);
    });
  });

  test("names a vehicle in the empty Info tab only where vehicles are drawn: not in a factory's view", async ({
    page,
  }) => {
    test.skip(await touch(page), 'the sidebar starts collapsed on a touch screen');
    const info = page.locator('app-sidebar section.tab');

    await page.goto(pages.area);
    await expect(info).toContainText(
      'a rail piece or a vehicle path to see what it is; a vehicle to see its route.',
    );

    await page.goto(`${pages.area}&factory=${factory}`);
    await expect(info).toContainText('a rail piece or a vehicle path to see what it is.');
  });

  test('says in the Vehicles tab why a kind of vehicle risk was not checked, or not in full', async ({
    page,
  }) => {
    const pending = 'Not checked: the flow analysis is still being worked out.';
    const fleet: { vehicleRiskKinds: { kind: string; notCheckedBecause: string | null }[] } =
      JSON.parse(JSON.stringify(answers[vehiclesAnswer].body));
    for (const kind of fleet.vehicleRiskKinds)
      kind.notCheckedBecause = kind.kind === 'fuelStopCantKeepUp' ? pending : null;
    await page.route(`**/api/v1/world/snapshots/${trucks}/vehicles`, (route) =>
      route.fulfill({ json: fleet }),
    );

    await page.goto(areaAroundB2sCrossingsAndTheHalfBuiltNetwork);
    await whole(page);
    await page.locator('app-sidebar nav.rail button[aria-label="Vehicles"]').click();

    const notChecked = page.locator('app-sidebar section.vehicles app-kinds-not-checked');
    await notChecked.locator('summary').click();
    await expect(notChecked.locator('p')).toHaveText(["Fuel stop can't keep up"]);
    await expect(notChecked.locator('li')).toHaveText([pending]);
  });

  test('See in 3D on the map opens the area around the chosen vehicle risk, with its vehicle and the risk chosen in the Vehicles tab, lit and framed, the route of each vehicle it concerns in its own colour, its card shown by hover or tap, also once the link is reloaded', async ({
    page,
  }) => {
    const tabButton = page.locator('app-sidebar nav.rail button[aria-label="Vehicles"]');
    const tab = page.locator('app-sidebar section.vehicles');
    const vehicle = tab.locator('button.vehicle', { hasText: 'B1 WRONG LOOP 2' });
    const chosen = tab.getByRole('region', { name: 'Chosen vehicle risk' });
    const seeIn3d = tab.getByRole('link', { name: 'See in 3D' });

    await page.goto(`/snapshots/${trucks}/map`);
    await whole(page);
    await tabButton.click();
    await vehicle.click();
    await expect(seeIn3d).toHaveCount(0);
    await tab.locator('ol.risks button.place').click();
    await expect(seeIn3d).toBeVisible();
    await expect(chosen.getByRole('link', { name: 'See in 3D' })).toBeVisible();
    await seeIn3d.scrollIntoViewIfNeeded();
    await evidence(page, 'vehicle-risk-see-in-3d', seeIn3d, tab.locator('ol.risks'));
    await seeIn3d.click();
    await expect(page).toHaveURL(
      /\/area\?x0=\d+&y0=-\d+&x1=\d+&y1=-\d+&vehicleRisk=waitCycleAtIntersections&at=.+&vehicle=/,
    );

    const expectChosenAndLit = async () => {
      await whole(page);
      await expect.poll(async () => (await lit(page, litPickedRisk)).count).toBeGreaterThan(100);
      if (tabLiesOverPage(page)) await tabButton.click();
      await expect(vehicle).toHaveAttribute('aria-expanded', 'true');
      await expect(
        chosen.getByRole('heading', { name: 'Wait cycle at intersections' }),
      ).toBeVisible();
      await expect(chosen.getByRole('list', { name: 'Vehicles it concerns' })).toContainText(
        'B1 WRONG LOOP 2',
      );
      await expect(seeIn3d).toHaveCount(0);
    };
    await expectChosenAndLit();
    if (phone(page)) await expectInTheMiddleOfTheSeenPart(page, litPickedRisk);
    const colours = await chosen
      .locator('ul .swatch')
      .evaluateAll((swatches) =>
        swatches.map((swatch) =>
          getComputedStyle(swatch).backgroundColor.match(/\d+/g)!.map(Number),
        ),
      );
    expect(colours).toHaveLength(2);
    if (!tabLiesOverPage(page))
      for (const colour of colours)
        await expect
          .poll(async () => (await lit(page, colour, masks(page))).count)
          .toBeGreaterThan(100);
    await evidence(page, 'vehicle-risk-in-3d', page.locator('.stage'), chosen);

    await page.reload();
    await expectChosenAndLit();

    if (tabLiesOverPage(page)) {
      await tabButton.click();
      await expect(tab).toBeHidden();
    }
    await pointAtTheLitRisk(page, litPickedRisk, async (card) => {
      await expect(card).toContainText('Stops the vehicle later, or can lock');
      await expect(card).toContainText('Wait cycle at intersections');
      await expect(card).toContainText('B1 WRONG LOOP 2');
      await evidence(page, 'vehicle-risk-card-in-3d', card);
    });
  });
});

const pathDesignRisksPath = `/api/v1/world/snapshots/${trucks}/vehicle-path-design-risks`;

const recordedPathDesignRisks = (): { risks: { unused: boolean; way: string | null }[] } =>
  JSON.parse(JSON.stringify(answers[`GET ${pathDesignRisksPath}`].body));

interface RecordedVehicle {
  id: string;
  name: string;
  legs: { paths: string[] }[];
}

const recordedFleet = (): RecordedVehicle[] =>
  JSON.parse(JSON.stringify(answers[vehiclesAnswer].body)).vehicles;

function vehiclesOfTheArea(): RecordedVehicle[] {
  const inArea = new Set(
    recordedPaths()
      .filter((path) =>
        path.curve.some(({ location: { x, y } }) => x > 2280 && x < 2460 && y > -1780 && y < -1580),
      )
      .map((path) => path.id),
  );
  const stoodThere = new Set(
    recordedSavedPlaces()
      .filter(({ place: { x, y } }) => x > 2280 && x < 2460 && y > -1780 && y < -1580)
      .map(({ id }) => id),
  );
  return recordedFleet().filter(
    (vehicle) =>
      stoodThere.has(vehicle.id) ||
      vehicle.legs.some((leg) => leg.paths.some((path) => inArea.has(path))),
  );
}

const recordedSavedPlaces = (): { id: string; place: { x: number; y: number } }[] =>
  JSON.parse(JSON.stringify(answers[mapAnswer].body)).vehicles;

function recordedPaths(): RecordedPath[] {
  return JSON.parse(JSON.stringify(answers[mapAnswer].body)).vehiclePaths;
}

const nameShown = (vehicle: RecordedVehicle) => vehicle.name || 'Unnamed';

const rgbOf = (hex: string) => [1, 3, 5].map((at) => parseInt(hex.trim().slice(at, at + 2), 16));

import { Page } from '@playwright/test';

import { trucks } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { evidence, expect, phone, tabLiesOverPage, test, whole } from './test';
import { lit } from './scene';

const areaAroundB2sCrossingsAndTheHalfBuiltNetwork = `/snapshots/${trucks}/area?x0=228000&y0=-178000&x1=246000&y1=-158000`;

const areaAroundAStationWhereNoVehicleRefuels = `/snapshots/${trucks}/area?x0=237000&y0=-161500&x1=240700&y1=-158000`;

const mapAnswer = `GET /api/v1/world/snapshots/${trucks}/map`;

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

const litPickedPath = [255, 255, 255];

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

const masks = (page: Page) => [page.locator('.stage > :not(canvas)'), page.locator('app-sidebar')];

test.describe('the vehicle paths in the 3D view of an area', () => {
  test('draws the paths lying in the area as flat ribbons, in the colour of their condition, marking legacy paths and an unused network as on the map, with their key in the legend; a pressed path lights up white and shows in the Info panel, and a pressed truck station with whether vehicles refuel there', async ({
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
    const { inside } = await lit(page, litPath, masks(page), 1);
    expect(inside).not.toBeNull();
    await page.locator('.stage canvas').click({ position: inside! });
    const info = page.getByRole('region', { name: 'Vehicle path' });
    await expect(info).toBeVisible();
    await expect(info).toContainText('Vehicles that can drive it: ');
    await expect(info).toContainText(/Average length: \d+\.\d m/);
    const viewUncovered = !tabLiesOverPage(page);
    if (viewUncovered) {
      await expect
        .poll(async () => (await lit(page, litPickedPath, masks(page))).count)
        .toBeGreaterThan(100);
      await evidence(page, 'vehicle-path-in-3d-info', page.locator('.stage'), info);
    } else await evidence(page, 'vehicle-path-in-3d-info', info);

    await page.locator('app-sidebar nav.rail button[aria-label="Vehicles"]').click();
    const tab = page.locator('app-sidebar section.vehicles');
    const listed = tab.locator('ul[aria-label="Vehicles"] > li');
    const passingThrough = vehiclesPassingThroughTheArea();
    expect(passingThrough.length).toBeGreaterThan(0);
    expect(passingThrough.length).toBeLessThan(recordedFleet().length);
    await expect(listed.locator('.name')).toHaveText(passingThrough.map(nameShown));
    const named = passingThrough.findIndex((vehicle) => vehicle.name !== '');
    const row = listed.nth(named);
    const colour = rgbOf(await row.evaluate((li) => li.style.getPropertyValue('--vehicle')));
    const litInColour = async () => (await lit(page, colour, masks(page))).count;
    await row.locator('button.vehicle').click();
    const chosen = tab.getByRole('region', { name: 'Chosen vehicle' });
    await expect(chosen.getByRole('heading', { level: 3 })).toContainText(
      passingThrough[named].name,
    );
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
});

interface RecordedVehicle {
  name: string;
  legs: { paths: string[] }[];
}

const recordedFleet = (): RecordedVehicle[] =>
  JSON.parse(JSON.stringify(answers[`GET /api/v1/world/snapshots/${trucks}/vehicles`].body))
    .vehicles;

function vehiclesPassingThroughTheArea(): RecordedVehicle[] {
  const inArea = new Set(
    recordedPaths()
      .filter((path) =>
        path.curve.some(({ location: { x, y } }) => x > 2280 && x < 2460 && y > -1780 && y < -1580),
      )
      .map((path) => path.id),
  );
  return recordedFleet().filter((vehicle) =>
    vehicle.legs.some((leg) => leg.paths.some((path) => inArea.has(path))),
  );
}

function recordedPaths(): RecordedPath[] {
  return JSON.parse(JSON.stringify(answers[mapAnswer].body)).vehiclePaths;
}

const nameShown = (vehicle: RecordedVehicle) => vehicle.name || 'Unnamed';

const rgbOf = (hex: string) => [1, 3, 5].map((at) => parseInt(hex.trim().slice(at, at + 2), 16));

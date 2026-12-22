import { Locator, Page } from '@playwright/test';

import { trucks } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { evidence, expect, pages, tabLiesOverPage, test, touch, whole } from './test';
import {
  clearOfTheLegendAndTheFocus,
  LeafletZoomAnimation,
  mapStoppedMoving,
  zoomAllTheWayOut,
  zoomIn,
} from './map';

const truckWorld = `/snapshots/${trucks}/map`;

const paths = (page: Page, marks = '') =>
  page.locator(`.leaflet-vehicle-paths-pane path.vehicle-path${marks}`);

const wayMarks = (page: Page) => page.locator('.leaflet-vehicle-paths-pane .vehicle-path-way');

const toggle = (page: Page) => page.getByRole('button', { name: 'Vehicle path layer' });

const info = (page: Page) => page.getByRole('region', { name: 'Vehicle path' });

const stations = (page: Page, marks = '') =>
  page.locator(`.leaflet-vehicle-paths-pane .truck-station${marks}`);

const stationInfo = (page: Page) => page.getByRole('region', { name: 'Truck station' });

interface RecordedPath {
  id: string;
  unused: boolean;
  legacy: boolean;
  intersection: boolean;
}

const answers: Record<string, { body: unknown }> = recorded.answers;

interface RecordedStation {
  id: string;
  name: string;
  unloads: boolean;
  fluid: boolean;
  refuelling: string;
}

function recordedMap(): { vehiclePaths: RecordedPath[]; truckStations: RecordedStation[] } {
  return JSON.parse(JSON.stringify(answers[`GET /api/v1/world/snapshots/${trucks}/map`].body));
}

const vehiclePaths = (): RecordedPath[] => recordedMap().vehiclePaths;

const truckStations = (): RecordedStation[] => recordedMap().truckStations;

const truckWorldsVehicles = `**/api/v1/world/snapshots/${trucks}/vehicles`;

const vehiclesTab = (page: Page) => page.locator('section.vehicles');

const listed = (page: Page) => vehiclesTab(page).locator('ul[aria-label="Vehicles"] > li');

async function openVehicles(page: Page): Promise<void> {
  const button = page.locator('app-sidebar nav.rail button[aria-label="Vehicles"]');
  if ((await button.getAttribute('aria-pressed')) !== 'true') await button.click();
}

interface RecordedVehicle {
  name: string;
  error: string | null;
  legs: { paths: string[]; problem: string | null }[];
}

const recordedFleet = (): RecordedVehicle[] =>
  JSON.parse(JSON.stringify(answers[`GET /api/v1/world/snapshots/${trucks}/vehicles`].body))
    .vehicles;

const vehicleButton = (page: Page, index: number) =>
  listed(page).nth(index).locator('button.vehicle');

const chosenVehicle = (page: Page) => page.getByRole('region', { name: 'Chosen vehicle' });

const routeOutline = (page: Page) => page.locator('.leaflet-vehicle-paths-pane path.route-outline');

const routeStops = (page: Page, marks = '') =>
  page.locator(`.leaflet-vehicle-paths-pane .route-stop${marks}`);

const MostZoomSteps = 8;

const LeafletKeyboardPan = 80;

async function aboveTheLegend(page: Page, shown: Locator): Promise<void> {
  const map = (await page.locator('.map').boundingBox())!;
  const at = (await shown.boundingBox())!;
  const steps = Math.round((at.y + at.height / 2 - (map.y + map.height / 4)) / LeafletKeyboardPan);
  await page.locator('.leaflet-container').focus();
  for (let step = 0; step < steps; step++) await page.keyboard.press('ArrowDown');
  await mapStoppedMoving(page);
}

async function toThe(page: Page, shown: Locator, fill: number, fromAfar = true): Promise<void> {
  const map = (await page.locator('.map').boundingBox())!;
  const box = () =>
    shown.evaluateAll((drawn) => {
      const boxes = drawn
        .map((path) => path.getBoundingClientRect())
        .filter((box) => box.width > 0 || box.height > 0);
      const [left, top] = [
        Math.min(...boxes.map((b) => b.left)),
        Math.min(...boxes.map((b) => b.top)),
      ];
      const [right, bottom] = [
        Math.max(...boxes.map((b) => b.right)),
        Math.max(...boxes.map((b) => b.bottom)),
      ];
      return {
        x: (left + right) / 2,
        y: (top + bottom) / 2,
        height: bottom - top,
        width: right - left,
      };
    });
  if (fromAfar) await zoomAllTheWayOut(page);
  await mapStoppedMoving(page);
  for (let zoom = 0; zoom < MostZoomSteps; zoom++) {
    const at = await box();
    const [x, y] = [map.x + map.width / 2, map.y + map.height / 2];
    await page.mouse.move(x, y);
    await page.mouse.down();
    await page.mouse.move(2 * x - at.x, 2 * y - at.y, { steps: 5 });
    await page.waitForTimeout(LeafletZoomAnimation);
    await page.mouse.up();
    await mapStoppedMoving(page);
    if (at.height * fill > map.height || at.width * fill > map.width) break;
    await zoomIn(page);
    await mapStoppedMoving(page);
  }
}

const B2Crossing = 'Persistent_Level:PersistentLevel.Build_VehiclePath_Universal_C_2147103200';

test.describe('the vehicle path layer on the world map', () => {
  test('draws every vehicle path in one neutral colour with the way it runs, intersections hatched, an unused network dashed and muted, truck stations as L and U markers, its toggle beside the rails, a fuel mark where a vehicle refuels, a clicked path and a clicked station in the Info panel with the fuel it hands out and the vehicles that stop there, and the toggle hides them', async ({
    page,
  }) => {
    const shapes = vehiclePaths();
    const inIntersections = shapes.filter((path) => path.intersection);
    await page.goto(truckWorld);
    await whole(page);

    await expect(paths(page)).toHaveCount(shapes.length);
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'true');
    await expect(paths(page, '.path').first()).toHaveAttribute('stroke', '#d7ccc8');
    await expect(paths(page, '.intersection')).toHaveCount(inIntersections.length);
    await expect(
      page.locator('.leaflet-vehicle-paths-pane path.intersection-hatching'),
    ).toHaveCount(inIntersections.length);
    const unused = shapes.filter((path) => path.unused).length;
    expect(unused).toBeGreaterThan(0);
    await expect(paths(page, '.unused')).toHaveCount(unused);
    await expect(paths(page, '.unused').first()).toHaveAttribute('stroke-dasharray', '4 4');
    await expect(paths(page, '.legacy')).toHaveCount(0);
    await expect(page.locator('.legend')).toContainText('Vehicle path, with the way it runs');
    await expect(page.locator('.legend')).toContainText('Intersection (hatched)');
    await expect(page.locator('.legend')).toContainText(
      'Path on an unused vehicle path network (no vehicle stops on it)',
    );
    const recordedStations = truckStations();
    await expect(stations(page)).toHaveCount(recordedStations.length);
    await expect(stations(page, '.fluid')).toHaveCount(
      recordedStations.filter((station) => station.fluid).length,
    );
    await expect(stations(page).filter({ hasText: 'U' })).toHaveCount(
      recordedStations.filter((station) => station.unloads).length,
    );
    await expect(page.locator('.legend')).toContainText('Truck station: L loads, U unloads');
    await expect(page.locator('.legend')).toContainText('Fluid truck station: L loads, U unloads');
    await expect(stations(page, '.refuels')).toHaveCount(
      recordedStations.filter((station) => station.refuelling === 'known').length,
    );
    await expect(page.locator('.legend')).toContainText('Fuel mark: a vehicle refuels here');
    await expect(page.locator('.legend .vehicle-paths-legend')).toHaveText(
      /^189 vehicle paths and 51 truck stations in \d+ vehicle path networks, 3 unused$/,
    );
    await toThe(page, paths(page), 2);
    await page.getByRole('heading', { name: 'Truck Test World' }).hover();
    await expect(page.locator('.leaflet-tooltip')).toHaveCount(0);
    await evidence(page, 'vehicle-path-layer', page.locator('.map'));

    const crossing = paths(page, '.intersection').nth(
      inIntersections.findIndex((path) => path.id === B2Crossing),
    );
    await toThe(page, crossing, 8, false);
    await expect(wayMarks(page)).toHaveCount(shapes.length);
    const onIt = await crossing.evaluate((path: SVGPathElement) => {
      const middle = path.getPointAtLength(path.getTotalLength() / 2);
      const screen = new DOMPoint(middle.x, middle.y).matrixTransform(path.getScreenCTM()!);
      return { x: screen.x, y: screen.y };
    });
    await page.mouse.click(onIt.x, onIt.y);
    await expect(info(page)).toBeVisible();
    await expect(info(page).getByRole('heading')).toHaveText('Universal vehicle path');
    await expect(info(page)).toContainText(/Vehicle path network \d+ of \d+/);
    await expect(info(page).getByRole('table')).toContainText('Truck');
    await expect(info(page).getByRole('table')).toContainText('can drive it');
    await expect(info(page).getByRole('table')).toContainText(/\d+\.\d\d m/);
    await expect(page.locator('.leaflet-vehicle-paths-pane path.picked-vehicle-path')).toHaveCount(
      1,
    );
    await evidence(page, 'vehicle-path-info', info(page));

    await info(page).getByRole('button', { name: 'Clear' }).click();
    await expect(info(page)).toHaveCount(0);
    if (tabLiesOverPage(page))
      await page.locator('app-sidebar nav.rail button[aria-label="Info"]').click();

    const io = page.locator('.leaflet-vehicle-paths-pane [title^="IO "] .truck-station');
    const ioOut = page.locator('.leaflet-vehicle-paths-pane [title="IO OUT"] .truck-station');
    await toThe(page, io, 3);
    await ioOut.click();
    await expect(stationInfo(page).getByRole('heading')).toHaveText('IO OUT');
    await expect(stationInfo(page)).toContainText('Unloads · Solid');
    await expect(ioOut).toHaveClass(/refuels/);
    await expect(stationInfo(page).locator('.station-fuel')).toHaveText(
      /^Hands out \d+(\.\d+)? Packaged Ionized Fuel a minute$/,
    );
    await expect(stationInfo(page).getByRole('listitem')).toHaveText(['IO']);
    await expect(stationInfo(page)).toContainText(/Vehicle path network \d+ of \d+/);
    await expect(stations(page, '.picked')).toHaveCount(1);
    await evidence(page, 'truck-station-info', stationInfo(page));

    await stationInfo(page).getByRole('button', { name: 'Clear' }).click();
    await expect(stationInfo(page)).toHaveCount(0);
    if (tabLiesOverPage(page))
      await page.locator('app-sidebar nav.rail button[aria-label="Info"]').click();

    const ioInMarker = page.locator('.leaflet-vehicle-paths-pane [title="IO IN"]');
    await aboveTheLegend(page, ioInMarker);
    const ioInBox = (await ioInMarker.boundingBox())!;
    await toggle(page).click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'false');
    await expect(paths(page)).toHaveCount(0);
    await expect(stations(page)).toHaveCount(0);

    if (!(await touch(page))) {
      await page.mouse.move(ioInBox.x + ioInBox.width / 2, ioInBox.y + ioInBox.height / 2);
      const tooltip = page.locator('.leaflet-tooltip').last();
      await expect(tooltip).toContainText('Vehicles burn Packaged Ionized Fuel 0/min · gets 0');
      await evidence(page, 'truck-station-tooltip', tooltip);
    }
  });

  test('says the vehicles are being worked out in the Vehicles tab, then lists the fleet with each vehicles swatch, kind, name and the games error as a red icon in its wording', async ({
    page,
  }) => {
    let ready = false;
    await page.route(truckWorldsVehicles, (route) =>
      ready ? route.fallback() : route.fulfill({ status: 202, json: { status: 'pending' } }),
    );
    await page.goto(truckWorld);
    await whole(page);
    await openVehicles(page);

    await expect(vehiclesTab(page)).toContainText('being worked out by the analysis service');
    await expect(vehiclesTab(page).locator('mat-progress-bar')).toBeVisible();

    ready = true;
    const fleet = recordedFleet();
    await expect(listed(page)).toHaveCount(fleet.length, { timeout: 10_000 });
    expect(fleet).toHaveLength(28);
    await expect(vehiclesTab(page).locator('mat-progress-bar')).toHaveCount(0);
    const f1 = listed(page).filter({ has: page.locator('.name').getByText('f1', { exact: true }) });
    await expect(f1.locator('.kind')).toHaveText('Truck');
    await expect(f1.locator('.swatch')).toBeVisible();
    await expect(f1.locator('.error')).toHaveCount(0);
    await expect(listed(page).locator('.kind', { hasText: 'Fluid truck' })).toHaveCount(2);
    await expect(listed(page).locator('.kind', { hasText: 'Factory cart' })).toHaveCount(1);
    await expect(listed(page).locator('.error')).toHaveCount(
      fleet.filter((vehicle) => vehicle.error).length,
    );
    await expect(
      listed(page).locator('.error', { hasText: 'Unable to reach station' }),
    ).toHaveCount(2);
    await expect(listed(page).locator('.error mat-icon').first()).toHaveText('error');
    await expect(listed(page).locator('.error').first()).toHaveCSS('color', 'rgb(229, 57, 53)');
    const e1Wrong = listed(page).filter({ has: page.getByText('E1 Wrong', { exact: true }) });
    await expect(e1Wrong.locator('.error')).toContainText('Too few stations');
    await expect(listed(page).locator('.name', { hasText: 'Unnamed' }).first()).toBeVisible();
    await evidence(page, 'vehicles-tab', vehiclesTab(page));

    const io = fleet.findIndex((vehicle) => vehicle.name === 'IO');
    const ioRoute = new Set(fleet[io].legs.flatMap((leg) => leg.paths)).size;
    await vehicleButton(page, io).click();
    await expect(routeOutline(page)).toHaveCount(ioRoute);
    await expect(paths(page, ':not(.off-route)')).toHaveCount(ioRoute);
    await expect(paths(page, '.off-route')).toHaveCount(vehiclePaths().length - ioRoute);
    await expect(routeStops(page)).toHaveCount(2);
    await expect(routeStops(page, '[title="Stop 1: IO IN"]')).toHaveCount(1);
    await expect(routeStops(page, '[title="Stop 2: IO OUT"]')).toHaveCount(1);
    await expect(routeOutline(page).first()).toHaveAttribute('stroke', /^#/);
    const details = chosenVehicle(page);
    await expect(details.locator('ol.stops li')).toHaveText(['IO IN', 'IO OUT']);
    await expect(details).toContainText('Route length');
    await expect(details).toContainText('204.1 m');
    await expect(details).toContainText('49.4 s');
    await expect(details).toContainText('Packaged Ionized Fuel');
    await expect(details.locator('.refuels-at')).toContainText('IO OUT, which hands out');
    await mapStoppedMoving(page);
    await expect(routeOutline(page).first()).toBeInViewport();
    if (!tabLiesOverPage(page)) await clearOfTheLegendAndTheFocus(page, routeOutline(page));
    await evidence(page, 'vehicle-route', details, page.locator('.map'));

    const e2Wrong = fleet.findIndex(
      (vehicle) => vehicle.legs.length === 2 && vehicle.legs.some((leg) => leg.problem === 'noWay'),
    );
    await vehicleButton(page, e2Wrong).click();
    await expect(vehicleButton(page, io)).toHaveAttribute('aria-expanded', 'false');
    await expect(details).toContainText('E2 Wrong Out → E2 Wrong In: no way there');
    await expect(details).toContainText('not known: a leg has no predicted way');
    await expect(details.locator('.error')).toContainText('Unable to reach station');
    await expect(routeOutline(page)).toHaveCount(1);

    await vehicleButton(page, e2Wrong).click();
    await expect(details).toHaveCount(0);
    await expect(routeOutline(page)).toHaveCount(0);
    await expect(paths(page, '.off-route')).toHaveCount(0);

    await vehicleButton(page, io).click();
    await expect(routeOutline(page)).toHaveCount(ioRoute);
    await details.getByRole('button', { name: 'Clear' }).click();
    await expect(details).toHaveCount(0);
    await expect(routeOutline(page)).toHaveCount(0);
    await expect(routeStops(page)).toHaveCount(0);
  });

  test('says why the vehicles could not be worked out, and that a snapshot imported before vehicle paths had its vehicles not read', async ({
    page,
  }) => {
    const reason = 'Response status code does not indicate success: 500 (Internal Server Error).';
    let answer: 'failed' | 'notRead' = 'failed';
    await page.route(truckWorldsVehicles, (route) =>
      answer === 'failed'
        ? route.fulfill({
            status: 500,
            json: {
              title: "The vehicles of this snapshot couldn't be worked out",
              detail: reason,
              status: 500,
              code: 'World.VehiclesFailed',
            },
          })
        : route.fulfill({ json: { holdsVehiclePaths: false, vehicles: [] } }),
    );
    await page.goto(truckWorld);
    await whole(page);
    await openVehicles(page);

    await expect(vehiclesTab(page)).toContainText(`The vehicles couldn't be worked out: ${reason}`);
    await expect(listed(page)).toHaveCount(0);

    answer = 'notRead';
    await page.reload();
    await whole(page);
    await openVehicles(page);

    await expect(vehiclesTab(page)).toContainText("This snapshot's vehicles weren't read");
    await expect(listed(page)).toHaveCount(0);
  });

  test('shows no vehicle path layer or toggle for a snapshot without vehicle paths', async ({
    page,
  }) => {
    await page.goto(pages.rails);
    await whole(page);

    await expect(page.getByRole('button', { name: 'Rail layer' })).toBeVisible();
    await expect(toggle(page)).toHaveCount(0);
    await expect(paths(page)).toHaveCount(0);
    await expect(page.locator('.legend')).not.toContainText('Vehicle path');
  });
});

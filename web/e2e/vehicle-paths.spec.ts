import { Locator, Page } from '@playwright/test';

import { trucks } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { evidence, expect, pages, tabLiesOverPage, test, whole } from './test';
import { LeafletZoomAnimation, mapStoppedMoving, zoomAllTheWayOut, zoomIn } from './map';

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

const MostZoomSteps = 8;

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

    await toggle(page).click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'false');
    await expect(paths(page)).toHaveCount(0);
    await expect(stations(page)).toHaveCount(0);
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

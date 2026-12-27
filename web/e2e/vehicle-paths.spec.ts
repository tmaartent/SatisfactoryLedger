import { Locator, Page } from '@playwright/test';

import { holdBack, trucks } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { evidence, expect, pages, tabLiesOverPage, test, touch, whole } from './test';
import {
  clearOfTheLegendAndTheFocus,
  clickHalfwayAlong,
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

const stations = (page: Page, marks = '') =>
  page.locator(`.leaflet-vehicle-paths-pane .truck-station${marks}`);

const vehiclesOnTheMap = (page: Page, marks = '') =>
  page.locator(`.leaflet-vehicle-paths-pane .vehicle-marker${marks}`);

const tooltip = (page: Page) => page.locator('.leaflet-tooltip.vehicle-tooltip');

const pathPopup = (page: Page) => page.locator('.vehicle-path-popup');

interface RecordedPath {
  id: string;
  unused: boolean;
  legacy: boolean;
  condition: 'connected' | 'intersecting' | 'looseEnd' | 'invalid';
}

const answers: Record<string, { body: unknown }> = recorded.answers;

interface RecordedStation {
  id: string;
  name: string;
  place: { x: number; y: number; z: number };
  unloads: boolean;
  fluid: boolean;
  refuelling: string;
}

function recordedMap(): {
  vehiclePaths: RecordedPath[];
  truckStations: RecordedStation[];
  vehicles: { id: string }[];
} {
  return JSON.parse(JSON.stringify(answers[`GET /api/v1/world/snapshots/${trucks}/map`].body));
}

const vehiclePaths = (): RecordedPath[] => recordedMap().vehiclePaths;

const truckStations = (): RecordedStation[] => recordedMap().truckStations;

const truckWorldsVehicles = `**/api/v1/world/snapshots/${trucks}/vehicles`;

const truckWorldsAnalysis = `**/api/v1/world/snapshots/${trucks}/analysis`;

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
  id: string;
  stops: { node: string; station: string | null }[];
  riskIndexes: number[];
}

interface RecordedVehicles {
  vehicles: RecordedVehicle[];
  vehicleRisks: { kind: string; vehicles: string[] }[];
  vehicleRiskKinds: { kind: string; count: number; notCheckedBecause: string | null }[];
}

const recordedVehicles = (): RecordedVehicles =>
  JSON.parse(JSON.stringify(answers[`GET /api/v1/world/snapshots/${trucks}/vehicles`].body));

const recordedFleet = (): RecordedVehicle[] => recordedVehicles().vehicles;

function withAFuelStopThatCantKeepUp(): RecordedVehicles {
  const answer = recordedVehicles();
  const io = answer.vehicles.find(({ name }) => name === 'IO')!;
  const station = truckStations().find(({ name }) => name === 'IO IN')!;
  const risk = {
    kind: 'fuelStopCantKeepUp',
    vehicles: [io.id],
    sitsAt: station.id,
    from: null,
    stop: io.stops.find((stop) => stop.station === station.id)!,
    routeStops: [],
    position: station.place,
    numbers: [
      { name: 'needed', value: 0.062, unit: 'items/min' },
      { name: 'the belts could bring', value: 0.05, unit: 'items/min' },
    ],
    fluidStation: null,
    waits: [],
    docking: [],
    heldUp: [],
    fuelStop: {
      fuel: 'Desc_PackagedIonizedFuel_C',
      shares: [{ vehicle: io.id, perMinute: 0.062 }],
    },
  };
  io.riskIndexes = [answer.vehicleRisks.push(risk) - 1];
  answer.vehicleRiskKinds.find(({ kind }) => kind === risk.kind)!.count = 1;
  return answer;
}

const pathsOf = (vehicle: RecordedVehicle) => new Set(vehicle.legs.flatMap((leg) => leg.paths));

const theFleetRisksFirst = [
  ['E1 Wrong', '2'],
  ['Unnamed', '1'],
  ['Unnamed', '1'],
  ['B3 Through', '2'],
  ['f1', '1'],
  ['Unnamed', '3'],
  ['B1 WRONG LOOP 2', '1'],
  ['Unnamed', '1'],
  ['b3 sll', '1'],
  ['B1 RIGHT LOOP 1', '0'],
  ['B1 RIGHT LOOP 2', '0'],
  ['E1', '0'],
  ['E2 WRONG TRACTOR', '0'],
  ['IO', '0'],
  ['R1', '0'],
  ['r2', '0'],
  ['T1 Truck path', '0'],
  ['v1', '0'],
  ...Array.from({ length: 10 }, () => ['Unnamed', '0']),
];

const vehicleButton = (page: Page, name: string) =>
  listed(page)
    .filter({ has: page.locator('.name').getByText(name, { exact: true }) })
    .locator('button.vehicle');

const chosenVehicle = (page: Page) => page.getByRole('region', { name: 'Chosen vehicle' });

const chosenVehicleRisk = (page: Page) => page.getByRole('region', { name: 'Chosen vehicle risk' });

const routeOutline = (page: Page) => page.locator('.leaflet-vehicle-paths-pane path.route-outline');

const routeStops = (page: Page, marks = '') =>
  page.locator(`.leaflet-vehicle-paths-pane .route-stop${marks}`);

const pathDesignTab = (page: Page) => page.locator('section.path-design');

const pathDesignKind = (page: Page, title: string) =>
  pathDesignTab(page)
    .locator('details')
    .filter({ has: page.locator('strong', { hasText: title }) });

const riskMarks = (page: Page, title: RegExp) =>
  page.locator('.design-risk').and(page.getByTitle(title));

const chosenRisk = (page: Page) =>
  page.getByRole('region', { name: 'Chosen vehicle path design risk' });

const pathDesignRisksPath = `/api/v1/world/snapshots/${trucks}/vehicle-path-design-risks`;

interface RecordedPathDesignRisks {
  risks: { kind: string; unused: boolean; way: string | null }[];
}

const recordedPathDesignRisks = (): RecordedPathDesignRisks =>
  JSON.parse(JSON.stringify(answers[`GET ${pathDesignRisksPath}`].body));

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

const UnnamedBesideB1WrongLoop2 = 'Persistent_Level:PersistentLevel.BP_Truck_C_2146887078';

const OnTheRouteOfB1WrongLoop2 =
  'Persistent_Level:PersistentLevel.Build_VehiclePath_Universal_C_2147041270';

const WholeButForHalfAPixel = 0.99;

const press = async (page: Page, shown: Locator) =>
  (await touch(page)) ? shown.tap() : shown.click();

async function clearOfTheTab(page: Page, shown: Locator): Promise<void> {
  const tab = (await page.locator('app-sidebar .tab').boundingBox())!;
  const boxes = await shown.evaluateAll((drawn) =>
    drawn.map((path) => path.getBoundingClientRect()).map(({ right, bottom }) => [right, bottom]),
  );
  expect(boxes.length).toBeGreaterThan(0);
  for (const [right, bottom] of boxes) expect(right <= tab.x || bottom <= tab.y).toBe(true);
}

const LeafletClickTolerance = 3;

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
    if (Math.abs(x - at.x) + Math.abs(y - at.y) > LeafletClickTolerance) {
      await page.mouse.move(x, y);
      await page.mouse.down();
      await page.mouse.move(2 * x - at.x, 2 * y - at.y, { steps: 5 });
      await page.waitForTimeout(LeafletZoomAnimation);
      await page.mouse.up();
      await mapStoppedMoving(page);
    }
    if (at.height * fill > map.height || at.width * fill > map.width) break;
    await zoomIn(page);
    await mapStoppedMoving(page);
  }
}

const B2Crossing = 'Persistent_Level:PersistentLevel.Build_VehiclePath_Universal_C_2147103200';

test.describe('the vehicle path layer on the world map', () => {
  test('draws every vehicle path in the games colour for its condition with the way it runs, an unused network dashed and faded, truck stations as L and U markers only when zoomed in, its toggle beside the rails, a fuel mark where a vehicle refuels, a clicked path highlighted with its facts and the vehicles whose route drives over it in a popup, a clicked station outlined with its facts in a tooltip, and the toggle hides them', async ({
    page,
  }) => {
    const shapes = vehiclePaths();
    const inIntersections = shapes.filter((path) => path.condition === 'intersecting');
    let analysed = false;
    await page.route(truckWorldsAnalysis, (route) =>
      analysed ? route.fallback() : route.fulfill({ status: 202, json: { status: 'pending' } }),
    );
    await page.goto(truckWorld);
    await whole(page);

    await expect(paths(page)).toHaveCount(shapes.length);
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'true');
    for (const [condition, colour] of [
      ['connected', '#2f9bff'],
      ['intersecting', '#4cd964'],
      ['looseEnd', '#ffd60a'],
    ]) {
      const used = shapes.filter((path) => path.condition === condition && !path.unused);
      expect(used.length).toBeGreaterThan(0);
      await expect(paths(page, `.${condition}[stroke="${colour}"]`)).toHaveCount(used.length);
    }
    const unused = shapes.filter((path) => path.unused).length;
    expect(unused).toBeGreaterThan(0);
    await expect(paths(page, '.unused')).toHaveCount(unused);
    await expect(paths(page, '.unused').first()).toHaveAttribute('stroke-dasharray', '4 4');
    await expect(paths(page, '.legacy')).toHaveCount(0);
    await expect(page.locator('.legend')).toContainText('Vehicle path connected at both ends');
    await expect(page.locator('.legend')).toContainText('Intersecting vehicle path');
    await expect(page.locator('.legend')).toContainText('Vehicle path with a loose end');
    await expect(page.locator('.legend')).toContainText(
      'Path on an unused vehicle path network (no vehicle stops on it)',
    );
    await expect(page.locator('.legend .vehicle-paths-legend')).toHaveText(
      /^189 vehicle paths and 51 truck stations in \d+ vehicle path networks, 3 unused$/,
    );
    await page.getByRole('heading', { name: 'Truck Test World' }).hover();
    await expect(page.locator('.leaflet-tooltip')).toHaveCount(0);
    await evidence(page, 'vehicle-path-layer', page.locator('.map'));

    await zoomAllTheWayOut(page);
    await expect(stations(page)).toHaveCount(0);
    const crossing = paths(page, '.intersecting').nth(
      inIntersections.findIndex((path) => path.id === B2Crossing),
    );
    await toThe(page, crossing, 8);
    await expect(wayMarks(page)).toHaveCount(shapes.length);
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
    await clickHalfwayAlong(page, crossing);
    await expect(pathPopup(page)).toHaveCSS('opacity', '1');
    await expect(pathPopup(page)).toContainText('Universal vehicle path');
    await expect(pathPopup(page)).toContainText(/Vehicles that can drive it: .*Truck/);
    await expect(pathPopup(page)).toContainText(/Average length: \d+\.\d m/);
    const overIt = recordedFleet().filter((vehicle) => pathsOf(vehicle).has(B2Crossing));
    expect(overIt.length).toBeGreaterThan(1);
    await expect(pathPopup(page).locator('li .name')).toHaveText(
      overIt.map(({ name }) => name || 'Unnamed'),
    );
    await mapStoppedMoving(page);
    await expect(pathPopup(page)).toBeInViewport({ ratio: 1 });
    await expect(vehiclesTab(page)).toHaveCount(0);
    await expect(page.locator('.leaflet-vehicle-paths-pane path.picked-vehicle-path')).toHaveCount(
      1,
    );
    await expect(crossing).toHaveCSS('outline-style', 'none');
    await evidence(page, 'vehicle-path-info', page.locator('.map'), pathPopup(page));
    await pathPopup(page).getByRole('button', { name: 'Unnamed' }).last().click({ trial: true });
    await press(page, pathPopup(page).locator('.leaflet-popup-close-button'));
    await expect(pathPopup(page)).toHaveCount(0);

    const io = stations(page, '[aria-label^="IO "]');
    const ioOut = stations(page, '[aria-label="IO OUT"]');
    const iosFirstPath = recordedFleet().find((vehicle) => vehicle.name === 'IO')!.legs[0].paths[0];
    await toThe(page, paths(page).nth(shapes.findIndex((path) => path.id === iosFirstPath)), 8);
    await toThe(page, io, 3, false);
    await aboveTheLegend(page, ioOut);
    await ioOut.click();
    await expect(tooltip(page)).toHaveCount(1);
    await expect(tooltip(page)).toContainText('IO OUT');
    await expect(tooltip(page)).toContainText('Unloads Iron Ore · Solid');
    await expect(ioOut).toHaveClass(/refuels/);
    await expect(tooltip(page)).toContainText(
      /Hands out \d+(\.\d+)? Packaged Ionized Fuel a minute/,
    );
    await expect(tooltip(page)).toContainText('Vehicles that stop here: IO');
    await expect(stations(page, '.picked')).toHaveCount(1);
    await expect(page.locator('.leaflet-vehicle-paths-pane path.picked-vehicle-path')).toHaveCount(
      0,
    );

    const analysis = page.waitForResponse(
      (response) => response.url().endsWith('/analysis') && response.status() === 200,
    );
    analysed = true;
    await analysis;
    await expect(
      tooltip(page).filter({ hasText: 'Vehicles burn Packaged Ionized Fuel 0/min · gets 0' }),
    ).toBeVisible();
    await expect(tooltip(page)).toHaveCount(1);
    await expect(tooltip(page)).toContainText('IO OUT');
    await expect(tooltip(page)).not.toContainText('Hands out');
    await expect(stations(page, '.picked')).toHaveCount(1);
    await evidence(page, 'truck-station-info', page.locator('.map'), tooltip(page));

    const ioInMarker = stations(page, '[aria-label="IO IN"]');
    await aboveTheLegend(page, ioInMarker);
    const ioInBox = (await ioInMarker.boundingBox())!;
    await toggle(page).click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'false');
    await expect(paths(page)).toHaveCount(0);
    await expect(stations(page)).toHaveCount(0);

    if (!(await touch(page))) {
      await page.mouse.move(ioInBox.x + ioInBox.width / 2, ioInBox.y + ioInBox.height / 2);
      const building = page.locator('.leaflet-tooltip').last();
      await expect(building).toContainText('Vehicles burn Packaged Ionized Fuel 0/min · gets 0');
      await expect(building).toContainText('Fuel in its slot: Packaged Ionized Fuel');
      await expect(building).toContainText('Loads Iron Ore · Solid');
      await evidence(page, 'truck-station-tooltip', building);
    }
  });

  test('shows every vehicle where it stood when the game was saved, smaller when zoomed out, with a red mark on the ones with an error, one at a truck station beside the stations mark with both to click, its facts in a tooltip, selects the one clicked in the Vehicles tab with the others faded, or the one whose name is clicked in the popup of a path, and hides them with the vehicle paths', async ({
    page,
  }) => {
    await page.goto(truckWorld);
    await whole(page);
    await zoomAllTheWayOut(page);

    await expect(vehiclesOnTheMap(page)).toHaveCount(28);
    await expect(vehiclesOnTheMap(page, '.with-error')).toHaveCount(5);
    const atAStation = vehiclesOnTheMap(page, '[aria-label="B1 WRONG LOOP 2"]');
    const widthFromAfar = (await atAStation.boundingBox())!.width;

    const itsFirstPath = recordedFleet().find((vehicle) => vehicle.name === 'B1 WRONG LOOP 2')!
      .legs[0].paths[0];
    await toThe(
      page,
      paths(page).nth(vehiclePaths().findIndex((path) => path.id === itsFirstPath)),
      8,
    );
    await toThe(page, atAStation, Infinity, false);
    expect((await atAStation.boundingBox())!.width).toBeGreaterThan(widthFromAfar);
    const itsStation = stations(page, '[aria-label="B1 WRONG IN LOOP 2"]');
    await itsStation.click();
    await expect(itsStation).toHaveClass(/picked/);
    await atAStation.hover();
    await expect(tooltip(page)).toHaveCount(1);
    await expect(tooltip(page)).toContainText('B1 WRONG LOOP 2');
    await expect(tooltip(page)).toContainText('Truck');
    await expect(tooltip(page)).toContainText('Vehicle has spent too long waiting for a junction');
    await expect(tooltip(page)).toContainText('Stood here when the game was saved');
    const facts = (await tooltip(page).boundingBox())!;
    expect(facts.y + facts.height).toBeLessThanOrEqual((await atAStation.boundingBox())!.y);
    await evidence(page, 'vehicle-at-its-saved-place', page.locator('.map'), tooltip(page));

    const fleet = recordedFleet();
    const itself = fleet.find((vehicle) => vehicle.name === 'B1 WRONG LOOP 2')!;
    const itsRow = vehicleButton(page, itself.name);
    await expect(vehiclesTab(page)).toHaveCount(0);
    await press(page, atAStation);
    await expect(itsRow).toHaveAttribute('aria-expanded', 'true');
    await expect(itsRow).toBeInViewport({ ratio: WholeButForHalfAPixel });
    await expect(chosenVehicle(page)).toContainText('B1 WRONG LOOP 2');
    await expect(chosenVehicle(page)).toContainText(
      'Its marker shows where it stood when the game was saved',
    );
    await expect(atAStation).toHaveClass(/chosen/);
    await expect(vehiclesOnTheMap(page, '.faded')).toHaveCount(27);
    await expect(routeOutline(page)).toHaveCount(pathsOf(itself).size);
    await mapStoppedMoving(page);
    await clearOfTheTab(page, routeOutline(page));
    if (!tabLiesOverPage(page)) await clearOfTheLegendAndTheFocus(page, atAStation);
    if (await touch(page)) await expect(tooltip(page)).toHaveCount(0);
    await evidence(page, 'vehicle-selected-on-the-map', page.locator('.map'), vehiclesTab(page));

    await press(page, atAStation);
    await expect(itsRow).toHaveAttribute('aria-expanded', 'true');
    await mapStoppedMoving(page);

    const beside = vehiclesOnTheMap(page).nth(
      recordedMap().vehicles.findIndex((vehicle) => vehicle.id === UnnamedBesideB1WrongLoop2),
    );
    const besidesRow = vehiclesTab(page).locator('button.vehicle[aria-expanded="true"]');
    await page.locator('app-sidebar nav.rail button[aria-label="Path design"]').click();
    await expect(pathDesignTab(page)).toBeVisible();
    await expect(vehiclesTab(page)).toHaveCount(0);
    await press(page, beside);
    await expect(beside).toHaveClass(/chosen/);
    await expect(besidesRow.locator('.name')).toHaveText('Unnamed');
    await expect(besidesRow).toBeInViewport({ ratio: WholeButForHalfAPixel });
    await expect(itsRow).toHaveAttribute('aria-expanded', 'false');
    await expect(atAStation).toHaveClass(/faded/);

    const collapse = page.getByRole('button', { name: 'Collapse the sidebar' });
    await collapse.click();
    const onItsRoute = paths(page).nth(
      vehiclePaths().findIndex((path) => path.id === OnTheRouteOfB1WrongLoop2),
    );
    await toThe(page, onItsRoute, 4, false);
    await clickHalfwayAlong(page, onItsRoute);
    await expect(pathPopup(page)).toHaveCSS('opacity', '1');
    await expect(vehiclesTab(page)).toHaveCount(0);
    await mapStoppedMoving(page);
    await press(page, pathPopup(page).getByRole('button', { name: 'B1 WRONG LOOP 2' }));
    await expect(itsRow).toHaveAttribute('aria-expanded', 'true');
    await expect(itsRow).toBeInViewport({ ratio: WholeButForHalfAPixel });
    await expect(atAStation).toHaveClass(/chosen/);
    await expect(pathPopup(page)).toHaveCount(0);

    await collapse.click();
    await toggle(page).click();
    await expect(vehiclesOnTheMap(page)).toHaveCount(0);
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
    await expect(e1Wrong.locator('.risk-count')).toHaveText('2');
    await expect(listed(page).locator('.name')).toHaveText(
      theFleetRisksFirst.map(([name]) => name),
    );
    await expect(listed(page).locator('.risk-count')).toHaveText(
      theFleetRisksFirst.map(([, risks]) => risks),
    );
    await expect(listed(page).locator('.name', { hasText: 'Unnamed' }).first()).toBeVisible();
    await evidence(page, 'vehicles-tab', vehiclesTab(page));

    const ioRoute = pathsOf(fleet.find((vehicle) => vehicle.name === 'IO')!).size;
    await vehicleButton(page, 'IO').click();
    await expect(routeOutline(page)).toHaveCount(ioRoute);
    await expect(paths(page, ':not(.off-route)')).toHaveCount(ioRoute);
    await expect(paths(page, '.off-route')).toHaveCount(vehiclePaths().length - ioRoute);
    await expect(routeStops(page)).toHaveCount(2);
    await expect(routeStops(page, '[title="Stop 1: IO IN"]')).toHaveCount(1);
    await expect(routeStops(page, '[title="Stop 2: IO OUT"]')).toHaveCount(1);
    await expect(routeOutline(page).first()).toHaveAttribute('stroke', /^#/);
    const details = chosenVehicle(page);
    await expect(details.locator('ol.stops li')).toHaveText(['IO IN', 'IO OUT']);
    await expect(details).toContainText('No vehicle risks found.');
    await expect(details).toContainText('Route length');
    await expect(details).toContainText('204.1 m');
    await expect(details).toContainText('49.4 s');
    await expect(details).toContainText('Packaged Ionized Fuel');
    await expect(details.locator('.refuels-at')).toContainText('IO OUT, which hands out');
    await mapStoppedMoving(page);
    await expect(routeOutline(page).first()).toBeInViewport();
    if (!tabLiesOverPage(page)) await clearOfTheLegendAndTheFocus(page, routeOutline(page));
    await evidence(page, 'vehicle-route', details, page.locator('.map'));

    await listed(page)
      .filter({ hasText: 'Unable to reach station' })
      .last()
      .locator('button.vehicle')
      .click();
    await expect(vehicleButton(page, 'IO')).toHaveAttribute('aria-expanded', 'false');
    await expect(details).toContainText('E2 Wrong Out → E2 Wrong In: no way there');
    await expect(details).toContainText('not known: a leg has no predicted way');
    await expect(details.locator('.error')).toContainText('Unable to reach station');
    await expect(routeOutline(page)).toHaveCount(1);

    await expect(details.locator('ol.risks li')).toHaveText([
      /Station unreachable · E2 Wrong Out → E2 Wrong In · \s*E2 Wrong In at -?[\d,]+, -?[\d,]+/,
    ]);
    await details.locator('ol.risks button.place').click();
    await expect(chosenVehicleRisk(page)).toContainText('Stops the vehicle');
    await expect(
      chosenVehicleRisk(page).getByRole('heading', { name: 'Station unreachable' }),
    ).toBeVisible();
    await expect(chosenVehicleRisk(page)).toContainText('no way leads from the stop before');
    await expect(chosenVehicleRisk(page)).toContainText(/E2 Wrong In at -?[\d,]+, -?[\d,]+/);
    await expect(
      chosenVehicleRisk(page).locator('ul[aria-label="Vehicles it concerns"] li'),
    ).toHaveCount(1);
    await expect(chosenVehicleRisk(page).getByRole('link', { name: 'See in 3D' })).toBeVisible();
    await expect(vehiclesTab(page).getByRole('link', { name: 'See in 3D' })).toHaveCount(1);
    await expect(page.locator('path.picked-risk-place')).toHaveCount(1);
    await expect(routeOutline(page)).toHaveCount(1);
    await expect(routeOutline(page)).not.toHaveClass(/dashed/);
    await mapStoppedMoving(page);
    await expect(page.locator('path.picked-risk-place')).toBeInViewport();
    await chosenVehicleRisk(page).scrollIntoViewIfNeeded();
    await evidence(page, 'vehicle-risk', chosenVehicleRisk(page), page.locator('.map'));

    await chosenVehicleRisk(page).getByRole('button', { name: 'Clear' }).click();
    await expect(chosenVehicleRisk(page)).toHaveCount(0);
    await expect(page.locator('path.picked-risk-place')).toHaveCount(0);

    const b1Loop2 = fleet.find((vehicle) => vehicle.name === 'B1 WRONG LOOP 2')!;
    const waitCycle = recordedVehicles().vehicleRisks.find(
      ({ kind, vehicles }) => kind === 'waitCycleAtIntersections' && vehicles.includes(b1Loop2.id),
    )!;
    const lockedWithIt = fleet.find(
      ({ id }) => id !== b1Loop2.id && waitCycle.vehicles.includes(id),
    )!;
    await vehicleButton(page, b1Loop2.name).click();
    await expect(details.locator('.error')).toContainText('waiting for a junction');
    await expect(details.locator('ol.risks li')).toHaveText([
      /Wait cycle at intersections · .*, which waits for .*2 stops · 2 vehicles · vehicles: /,
    ]);
    await details.locator('ol.risks button.place').click();
    await expect(chosenVehicleRisk(page)).toContainText('Stops the vehicle later, or can lock');
    await expect(chosenVehicleRisk(page)).toContainText(
      'Unnamed at B1 WRONG OUT LOOP 1 waits for B1 WRONG LOOP 2 at B1 WRONG IN LOOP 2, which waits for Unnamed at B1 WRONG OUT LOOP 1',
    );
    await expect(
      chosenVehicleRisk(page).locator('ul[aria-label="Vehicles it concerns"] li'),
    ).toHaveCount(2);
    await expect(routeOutline(page)).toHaveCount(
      pathsOf(b1Loop2).size + pathsOf(lockedWithIt).size,
    );
    await expect(page.locator('path.route-outline:not(.dashed)')).toHaveCount(0);
    await mapStoppedMoving(page);
    await expect(page.locator('path.picked-risk-place')).toBeInViewport();
    await chosenVehicleRisk(page).scrollIntoViewIfNeeded();
    await evidence(page, 'vehicle-wait-cycle', chosenVehicleRisk(page), page.locator('.map'));

    await vehicleButton(page, 'f1').click();
    await expect(details.locator('ol.risks li')).toHaveText([
      /No fuel on the route · fuel: Coal; stops: f1 coal fuel limited, far off station · \s*f1 coal fuel limited at .*2 stops/,
    ]);
    await details.locator('ol.risks button.place').click();
    await expect(chosenVehicleRisk(page)).toContainText('Stops the vehicle');
    await expect(chosenVehicleRisk(page)).toContainText('Out of fuel');
    await mapStoppedMoving(page);
    await expect(page.locator('path.picked-risk-place')).toBeInViewport();
    await chosenVehicleRisk(page).scrollIntoViewIfNeeded();
    await evidence(page, 'vehicle-no-fuel', chosenVehicleRisk(page), page.locator('.map'));

    await vehicleButton(page, 'B3 Through').click();
    await expect(details.locator('ol.risks li')).toHaveText([
      /No fuel on the route/,
      /Station on a through path · docking there: b3 sll; held up: B3 Through · \s*B3 2 at /,
    ]);
    await details.locator('ol.risks button.place').last().click();
    await expect(chosenVehicleRisk(page)).toContainText('Delays the vehicle');
    await expect(
      chosenVehicleRisk(page).locator('ul[aria-label="Vehicles it concerns"] li'),
    ).toHaveCount(2);

    await vehicleButton(page, 'B3 Through').click();
    await expect(details).toHaveCount(0);
    await expect(routeOutline(page)).toHaveCount(0);
    await expect(paths(page, '.off-route')).toHaveCount(0);
    await expect(routeStops(page)).toHaveCount(0);

    const letTheMapIn = await holdBack(page, new RegExp(`/snapshots/${trucks}/map$`));
    await page.goto(truckWorld);
    await openVehicles(page);
    await vehicleButton(page, 'IO').click();
    await expect(details.locator('ol.stops li')).toHaveText(['IO IN', 'IO OUT']);
    await expect(details.locator('.refuels-at')).toContainText('IO OUT');
    await expect(details).not.toContainText('hands out');
    await details.locator('ol.stops').scrollIntoViewIfNeeded();
    await evidence(page, 'vehicle-stops-before-the-map', details);
    await letTheMapIn();
    await expect(details.locator('.refuels-at')).toContainText('IO OUT, which hands out');
    await expect(details.locator('ol.stops li')).toHaveText(['IO IN', 'IO OUT']);
  });

  test('says why the vehicles could not be worked out, that a snapshot imported before vehicle paths had its vehicles not read, that one imported before saved places shows where they stood after importing the save again, that legacy paths and vehicles whose stops hold unknown fuel were skipped, that the fuel stops wait for the flow analysis, and at which fuel stop the belts bring too little', async ({
    page,
  }) => {
    const reason = 'Response status code does not indicate success: 500 (Internal Server Error).';
    const skipped =
      "1 legacy path on the vehicles' routes was skipped: the game doesn't work out its intersections.";
    const withALegacyPath = recordedVehicles();
    withALegacyPath.vehicleRiskKinds.find(
      ({ kind }) => kind === 'waitCycleAtIntersections',
    )!.notCheckedBecause = skipped;
    const fuelNotKnown =
      "1 vehicle was skipped: the snapshot doesn't hold the fuel at one of its stops. Import the save again to check it.";
    withALegacyPath.vehicleRiskKinds.find(
      ({ kind }) => kind === 'noFuelOnTheRoute',
    )!.notCheckedBecause = fuelNotKnown;
    const flowPending = 'Not checked: the flow analysis is still being worked out.';
    withALegacyPath.vehicleRiskKinds.find(
      ({ kind }) => kind === 'fuelStopCantKeepUp',
    )!.notCheckedBecause = flowPending;
    const short = withAFuelStopThatCantKeepUp();
    const importAgain = 'Import the save again to see where the vehicles stood on the map.';
    let answer: 'failed' | 'notRead' | 'legacyPath' | 'short' = 'failed';
    await page.route(truckWorldsVehicles, (route) => {
      if (answer === 'short') return route.fulfill({ json: short });
      if (answer === 'legacyPath') return route.fulfill({ json: withALegacyPath });
      return answer === 'failed'
        ? route.fulfill({
            status: 500,
            json: {
              title: "The vehicles of this snapshot couldn't be worked out",
              detail: reason,
              status: 500,
              code: 'World.VehiclesFailed',
            },
          })
        : route.fulfill({
            json: {
              holdsVehiclePaths: false,
              vehicles: [],
              vehicleRisks: [],
              vehicleRiskKinds: [],
              vehicleRisksNotCheckedBecause:
                "The snapshot doesn't hold the vehicle paths: import the save again to check this.",
              flowAnalysisPending: false,
            },
          });
    });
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
    await expect(vehiclesTab(page)).toContainText(
      "Vehicle risks not checked: The snapshot doesn't hold the vehicle paths",
    );
    await expect(listed(page)).toHaveCount(0);

    answer = 'legacyPath';
    await page.reload();
    await whole(page);
    await openVehicles(page);

    const notChecked = vehiclesTab(page).locator('app-kinds-not-checked');
    await expect(notChecked.getByText(flowPending)).toBeHidden();
    await notChecked.locator('summary').click();
    await expect(notChecked.locator('p')).toHaveText([
      'No fuel on the route',
      "Fuel stop can't keep up",
      'Wait cycle at intersections',
    ]);
    await expect(notChecked.locator('li')).toHaveText([fuelNotKnown, flowPending, skipped]);
    await expect(listed(page)).toHaveCount(withALegacyPath.vehicles.length);
    await expect(vehiclesOnTheMap(page)).toHaveCount(28);
    await expect(vehiclesTab(page)).not.toContainText(importAgain);

    const truckWorldsMap = `**/api/v1/world/snapshots/${trucks}/map`;
    await page.route(truckWorldsMap, (route) =>
      route.fulfill({ json: { ...recordedMap(), vehicles: [], holdsSavedPlaces: false } }),
    );
    await page.reload();
    await whole(page);
    await openVehicles(page);

    await expect(vehiclesTab(page)).toContainText(importAgain);
    await expect(listed(page)).toHaveCount(28);
    await expect(paths(page)).toHaveCount(vehiclePaths().length);
    await expect(vehiclesOnTheMap(page)).toHaveCount(0);
    await page.unroute(truckWorldsMap);

    answer = 'short';
    await page.reload();
    await whole(page);
    await openVehicles(page);

    await expect(notChecked.locator('summary')).toHaveText(
      "Not fully checked: Fuel stop can't keep up",
    );
    await expect(notChecked.locator('li')).toHaveText([
      /^Not checked at B1 WRONG IN LOOP 1/,
      "Not checked at E2 Wrong In: a vehicle that stops there has a leg that can't be predicted.",
    ]);
    await vehicleButton(page, 'IO').click();
    await expect(chosenVehicle(page).locator('ol.risks li')).toHaveText([
      /Fuel stop can't keep up · Packaged Ionized Fuel: needed 0\.06\/min, the belts could bring 0\.05\/min; shares: IO 0\.06\/min · \s*IO IN at /,
    ]);
    await chosenVehicle(page).locator('ol.risks button.place').click();
    await expect(chosenVehicleRisk(page)).toContainText('Stops the vehicle later, or can lock');
    await expect(chosenVehicleRisk(page)).toContainText('need more fuel a minute');
    await mapStoppedMoving(page);
    await expect(page.locator('path.picked-risk-place')).toBeInViewport();
    await chosenVehicleRisk(page).scrollIntoViewIfNeeded();
    await evidence(page, 'vehicle-fuel-stop', chosenVehicleRisk(page), page.locator('.map'));
  });

  test('lists the vehicle path design risks in the Path design tab with a count per kind, marks each on the map while its kind is ticked, says the chosen ones order, title, summary and place at the top, lights its path with a ring at its place, lets go of it when its kind is unticked, and offers the ones on unused networks', async ({
    page,
  }) => {
    const risks = recordedPathDesignRisks();
    risks.risks.find((risk) => risk.way === 'onlyLeave')!.unused = true;
    await page.route(`**${pathDesignRisksPath}`, (route) => route.fulfill({ json: risks }));
    await page.goto(truckWorld);
    await whole(page);
    await expect(paths(page).first()).toBeAttached();
    await expect(page.locator('.design-risk')).toHaveCount(0);
    await page.locator('app-sidebar nav.rail button[aria-label="Path design"]').click();

    const tab = pathDesignTab(page);
    const offThePaths = pathDesignKind(page, 'Station off the paths');
    const deadEnd = pathDesignKind(page, 'Dead end');
    await expect(tab.locator('h3')).toHaveText(['Stops vehicles']);
    await expect(tab.locator('summary')).toHaveText([
      /Station off the paths\s*· 2/,
      /Dead end\s*· 2/,
    ]);
    await expect(riskMarks(page, /^Path node at/)).toHaveCount(2);
    await expect(riskMarks(page, /^(Not connected station|E1 BUILT BEFORE) at/)).toHaveCount(2);

    await offThePaths.locator('summary strong').click();
    await expect(offThePaths.locator('li')).toHaveText([
      /Not connected station at -?[\d,]+, -?[\d,]+.*22(\.\d)? m/s,
      /E1 BUILT BEFORE at -?[\d,]+, -?[\d,]+.*15(\.\d)? m/s,
    ]);
    await tab.getByRole('checkbox', { name: 'Unused vehicle path networks too (1 more)' }).check();
    await expect(deadEnd.locator('summary')).toHaveText(/Dead end\s*· 3/);
    await expect(riskMarks(page, /^Path node at/)).toHaveCount(3);

    await deadEnd.locator('summary strong').click();
    await deadEnd.locator('li button').first().click();
    await expect(chosenRisk(page)).toContainText('Stops vehicles');
    await expect(chosenRisk(page).getByRole('heading', { name: 'Dead end' })).toBeVisible();
    await expect(chosenRisk(page)).toContainText(
      /Path node at -?[\d,]+, -?[\d,]+: paths only arrive/,
    );
    await expect(page.locator('path.picked-risk')).toHaveCount(1);
    await expect(page.locator('path.picked-risk-place')).toHaveCount(1);
    await mapStoppedMoving(page);
    await expect(page.locator('path.picked-risk-place')).toBeInViewport();
    await chosenRisk(page).scrollIntoViewIfNeeded();
    await evidence(page, 'path-design-tab', tab, page.locator('.map'));

    await deadEnd.getByRole('checkbox', { name: 'Show Dead end' }).uncheck();
    await expect(riskMarks(page, /^Path node at/)).toHaveCount(0);
    await expect(riskMarks(page, /^(Not connected station|E1 BUILT BEFORE) at/)).toHaveCount(2);
    await expect(chosenRisk(page)).toHaveCount(0);
    await expect(page.locator('path.picked-risk')).toHaveCount(0);
    await expect(page.locator('path.picked-risk-place')).toHaveCount(0);

    await deadEnd.locator('li button').first().click();
    await expect(deadEnd.getByRole('checkbox', { name: 'Show Dead end' })).toBeChecked();
    await expect(page.locator('path.picked-risk')).toHaveCount(1);
    await expect(riskMarks(page, /^Path node at/)).toHaveCount(3);

    await offThePaths.locator('li button').first().click();
    await expect(chosenRisk(page)).toContainText('Not connected station at');
    await expect(page.locator('path.picked-risk')).toHaveCount(0);
    await expect(page.locator('path.picked-risk-place')).toHaveCount(1);
    await chosenRisk(page).getByRole('button', { name: 'Clear' }).click();
    await expect(page.locator('path.picked-risk-place')).toHaveCount(0);

    await page.getByRole('button', { name: 'Collapse the sidebar' }).click();
    await toggle(page).click();
    await expect(paths(page)).toHaveCount(0);
    await page.locator('app-sidebar nav.rail button[aria-label="Path design"]').click();
    await offThePaths.locator('summary strong').click();
    await offThePaths.locator('li button').first().click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'true');
    await expect(paths(page)).not.toHaveCount(0);
  });

  test('shows no vehicle path layer or toggle for a snapshot without vehicle paths', async ({
    page,
  }) => {
    await page.goto(pages.rails);
    await whole(page);

    await expect(page.getByRole('button', { name: 'Rail layer' })).toBeVisible();
    await expect(toggle(page)).toHaveCount(0);
    await expect(page.locator('app-sidebar button[aria-label="Path design"]')).toHaveCount(0);
    await expect(paths(page)).toHaveCount(0);
    await expect(page.locator('.legend')).not.toContainText('Vehicle path');
  });
});

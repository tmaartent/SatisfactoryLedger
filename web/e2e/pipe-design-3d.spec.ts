import { Locator, Page } from '@playwright/test';

import { snapshot } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { mapStoppedMoving, zoomIn } from './map';
import {
  evidence,
  expect,
  noSidewaysScroll,
  pages,
  phone,
  tabLiesOverPage,
  test,
  touch,
  whole,
} from './test';

const feedPipeGreen = [0x7c, 0xb3, 0x42];

const feedPipeGreenFocused = [190, 217, 161];

const bottleneckRed = [0xef, 0x53, 0x50, 0xff];

const ColourTolerance = 12;

const LegendClear = 20;

const BeltHitTries = [0, -0.5, 0.5, -1, 1];

const looseBelt = 'Persistent_Level:PersistentLevel.Build_ConveyorBeltMk6_C_2147274025';

const HalfTheBeltClearOfTheMachine = 15;

const colourLeftOf = (page: Page, x: number, y: number) =>
  page
    .locator('.leaflet-overlay-pane > canvas')
    .first()
    .evaluate(
      (canvas: HTMLCanvasElement, [x, y]) => {
        const shown = canvas.getBoundingClientRect();
        const scale = canvas.width / shown.width;
        const { data } = canvas
          .getContext('2d')!
          .getImageData((x - shown.x) * scale, (y - shown.y) * scale, 1, 1);
        return [...data];
      },
      [x - HalfTheBeltClearOfTheMachine, y],
    );

const tab = (page: Page) => page.locator('app-pipe-risks-tab');

const kind = (page: Page, title: string) =>
  tab(page)
    .locator('details')
    .filter({ has: page.locator('summary strong', { hasText: title }) });

const found = (page: Page) => tab(page).locator('details:not(.quiet)');

async function open(page: Page, label: string): Promise<void> {
  const button = page.locator(`app-sidebar nav.rail button[aria-label="${label}"]`);
  if ((await button.getAttribute('aria-pressed')) !== 'true') await button.click();
}

async function litPixels(page: Page, colour: number[]): Promise<number> {
  const shot = (await page.locator('.stage canvas').screenshot()).toString('base64');
  return page.evaluate(
    async ({ shot, colour: [red, green, blue], tolerance }) => {
      const image = await createImageBitmap(
        await (await fetch(`data:image/png;base64,${shot}`)).blob(),
      );
      const canvas = new OffscreenCanvas(image.width, image.height);
      const context = canvas.getContext('2d')!;
      context.drawImage(image, 0, 0);
      const { data } = context.getImageData(0, 0, image.width, image.height);
      let lit = 0;
      for (let at = 0; at < data.length; at += 4) {
        const apart = Math.max(
          Math.abs(data[at] - red),
          Math.abs(data[at + 1] - green),
          Math.abs(data[at + 2] - blue),
        );
        if (apart <= tolerance) lit++;
      }
      return lit;
    },
    { shot, colour, tolerance: ColourTolerance },
  );
}

const needlessGrey = [0x90, 0xa4, 0xae];

const needlessGreyFocused = [200, 210, 215];

const lit = (page: Page) => litPixels(page, feedPipeGreen);

const litNeedless = (page: Page) => litPixels(page, needlessGrey);

const litNeedlessFocused = (page: Page) => litPixels(page, needlessGreyFocused);

const withANeedlessPump = (at: { x: number; y: number; z: number }) => {
  const body = recordedDesignRisks();
  body.risks.push({
    kind: 'pumpThatLiftsNothing',
    piece: 'Persistent_Level:PersistentLevel.Build_WaterPump_C_2147271168',
    pieceClassName: 'Build_WaterPump_C',
    position: at,
    machines: [],
    unused: false,
    numbers: [{ name: 'room left without it', value: 8, unit: 'm' }],
    placement: null,
  });
  return body;
};

const litFocused = (page: Page) => litPixels(page, feedPipeGreenFocused);

const railButton = (page: Page, label: string) =>
  page.locator(`app-sidebar nav.rail button[aria-label="${label}"]`);

const viewUncovered = (page: Page) => !tabLiesOverPage(page);

const designRisksTile = (page: Page) =>
  page.locator('app-findings-summary mat-card').filter({ hasText: /design risks?$/ });

const designRisks = `/api/v1/world/snapshots/${snapshot}/design-risks`;

function recordedDesignRisks(): {
  kinds: { kind: string; notCheckedBecause: string | null }[];
  risks: {
    kind: string;
    piece: string;
    position: { x: number; y: number; z: number };
    unused: boolean;
    [more: string]: unknown;
  }[];
} {
  const answers: Record<string, { body: unknown }> = recorded.answers;
  return JSON.parse(JSON.stringify(answers[`GET ${designRisks}`].body));
}

const shortDarkRed = [0xb7, 0x1c, 0x1c];

const shortDarkRedFocused = [219, 142, 142];

const litShort = (page: Page) => litPixels(page, shortDarkRed);

const litShortFocused = (page: Page) => litPixels(page, shortDarkRedFocused);

async function orangePixels(page: Page): Promise<{ across: number; down: number }[]> {
  const shot = (await page.locator('.stage canvas').screenshot()).toString('base64');
  return page.evaluate(async (shot) => {
    const image = await createImageBitmap(
      await (await fetch(`data:image/png;base64,${shot}`)).blob(),
    );
    const canvas = new OffscreenCanvas(image.width, image.height);
    const context = canvas.getContext('2d')!;
    context.drawImage(image, 0, 0);
    const { data } = context.getImageData(0, 0, image.width, image.height);
    const orange: { across: number; down: number }[] = [];
    for (let at = 0; at < data.length; at += 4) {
      const [red, green, blue] = [data[at], data[at + 1], data[at + 2]];
      if (red < 60 || !(red > green && green > blue)) continue;
      const hue = (60 * (green - blue)) / (red - blue);
      if (hue >= 25 && hue <= 45 && (red - blue) / red > 0.6) {
        const pixel = at / 4;
        orange.push({
          across: (pixel % image.width) / image.width,
          down: Math.floor(pixel / image.width) / image.height,
        });
      }
    }
    return orange;
  }, shot);
}

async function orangeish(page: Page): Promise<number> {
  return (await orangePixels(page)).length;
}

const feedPipePiece = 'Persistent_Level:PersistentLevel.Build_PipelineMK2_NoIndicator_C_2147257019';

const map = `/api/v1/world/snapshots/${snapshot}/map`;

function withTheFeedPipeShort(): unknown {
  const answers: Record<string, { body: unknown }> = recorded.answers;
  const body: { conveyors: { id: string; headLift?: unknown }[] } = JSON.parse(
    JSON.stringify(answers[`GET ${map}`].body),
  );
  body.conveyors.find((conveyor) => conveyor.id === feedPipePiece)!.headLift = {
    status: 'shortOfHeadLift',
    metres: 4,
  };
  return body;
}

function withTheFeedPipeShortOfHeadLift(): ReturnType<typeof recordedDesignRisks> {
  const body = recordedDesignRisks();
  const feedPipe = body.risks.find((risk) => risk.piece === feedPipePiece)!;
  Object.assign(feedPipe, {
    kind: 'shortOfHeadLift',
    numbers: [{ name: 'how far short', value: 4, unit: 'm' }],
  });
  return body;
}

test.describe('the Pipe design tab in the 3D view (BR-A24, BR-A25)', () => {
  test("lists the kinds standing in the area one row each, opens one, lights up its pieces in the kind's colour, frames a risk's piece on a click and clears them when unticked or closed", async ({
    page,
  }) => {
    await page.goto(pages.area);
    await expect(page.locator('.page-header')).toContainText('5 machines');
    await expect(page.locator('.stage canvas')).toBeVisible();
    const before = viewUncovered(page) ? await lit(page) : 0;
    const beforeFocused = viewUncovered(page) ? await litFocused(page) : 0;
    await open(page, 'Pipe design');
    const feedPipe = kind(page, 'A feed pipe below the input');

    await expect(found(page)).toHaveCount(1);
    await expect(feedPipe.locator('summary')).toContainText('· 1');
    await expect(feedPipe.locator('.dot')).toHaveCSS('background-color', 'rgb(124, 179, 66)');
    await expect(kind(page, 'A pump without power')).toHaveClass(/quiet/);
    await expect(kind(page, 'A pump without power').locator('summary')).toContainText('· 0');
    await expect(tab(page).locator('.unused')).toHaveCount(0);
    if (viewUncovered(page)) await expect.poll(() => lit(page)).toBeGreaterThan(before + 50);
    if (phone(page)) await noSidewaysScroll(page);

    await feedPipe.locator('summary strong').click();
    await expect(feedPipe.locator('.about').first()).toContainText('Pipeline Manual, p. 13.');
    await expect(feedPipe.locator('li')).toContainText('Clean Pipeline Mk.2');
    await expect(feedPipe.locator('li')).toContainText('dips below the input: 2 m');
    await expect(feedPipe.locator('li')).toContainText('Packager');
    await evidence(page, 'pipe-design-kind-in-3d', tab(page));

    await feedPipe.getByRole('checkbox').uncheck();
    if (viewUncovered(page)) await expect.poll(() => lit(page)).toBeLessThanOrEqual(before);
    await feedPipe.getByRole('checkbox').check();
    if (viewUncovered(page)) await expect.poll(() => lit(page)).toBeGreaterThan(before + 50);
    const litFromAfar = viewUncovered(page) ? await lit(page) : 0;

    const risk = feedPipe.getByRole('button', { name: /Clean Pipeline Mk\.2/ });
    await risk.click();
    await expect(risk).toHaveAttribute('aria-pressed', 'true');
    await expect(railButton(page, 'Pipe design')).toHaveAttribute('aria-pressed', 'true');
    if (viewUncovered(page))
      await expect.poll(() => litFocused(page)).toBeGreaterThan(3 * litFromAfar);
    const chosenRisk = tab(page).getByRole('region', { name: 'Chosen pipe design risk' });
    await expect(chosenRisk.getByRole('heading')).toHaveText('A feed pipe below the input');
    await expect(chosenRisk).toContainText('Works badly');
    await expect(chosenRisk).toContainText('runs more than 1 m below their inputs');
    await expect(chosenRisk).toContainText('Clean Pipeline Mk.2');
    await expect(chosenRisk).toContainText('dips below the input: 2 m');
    await expect(chosenRisk.getByRole('link', { name: 'See in 3D' })).toHaveCount(0);
    await evidence(page, 'risk-framed-in-3d', page.locator('.stage'), tab(page));

    if (viewUncovered(page)) {
      const view = (await page.locator('.stage canvas').boundingBox())!;
      await page
        .locator('.stage canvas')
        .click({ position: { x: view.width * 0.56, y: view.height * 0.56 } });
      await expect(railButton(page, 'Pipe design')).toHaveAttribute('aria-pressed', 'true');
    }

    await open(page, 'Info');
    if (viewUncovered(page)) {
      await expect.poll(() => lit(page)).toBeLessThanOrEqual(before);
      await expect.poll(() => litFocused(page)).toBeLessThanOrEqual(beforeFocused);
    }
  });

  test("shows on a factory's page only the risks standing in its area, and the kinds not checked with their reason", async ({
    page,
  }) => {
    const body = recordedDesignRisks();
    body.kinds.find((one) => one.kind === 'bufferOnAGasLine')!.notCheckedBecause =
      "The snapshot doesn't say which fluids are gases: import the save again to check this.";
    await page.route(`**${designRisks}`, (route) => route.fulfill({ json: body }));
    await page.goto(pages.factory);
    await expect(page.locator('h1')).toContainText('Iron Plates');
    await expect(designRisksTile(page)).toContainText('0 design risks');
    await expect(designRisksTile(page)).toHaveCSS('border-style', 'dashed');
    await expect(designRisksTile(page)).not.toHaveAttribute('role', 'button');
    await open(page, 'Pipe design');
    const gasLine = kind(page, 'A fluid buffer on a gas line');

    await expect(tab(page)).toContainText(
      "Nothing was found in the kinds that were checked. 1 kind wasn't checked.",
    );
    await expect(found(page)).toHaveCount(0);
    await expect(kind(page, 'A feed pipe below the input').locator('summary')).toContainText('· 0');
    await expect(gasLine.locator('summary')).toContainText('· not checked');
    await gasLine.locator('summary strong').click();
    await expect(gasLine).toContainText("The snapshot doesn't say which fluids are gases");
    await evidence(page, 'pipe-design-in-a-factory', tab(page));
  });

  test("says on a factory's tile and Pipe design tab while the design risks are worked out, then counts on the tile those its tab lists, an unconnected one once the tab shows them, and opens the tab", async ({
    page,
  }) => {
    const body = recordedDesignRisks();
    const betweenTheSmelters = { x: 2522, y: -1976, z: 41 };
    const feedPipe = body.risks.find((risk) => risk.kind === 'feedPipeBelowTheInput')!;
    feedPipe.position = betweenTheSmelters;
    body.risks.push({ ...feedPipe, piece: `${feedPipe.piece}1`, unused: true });
    let ready = false;
    await page.route(`**${designRisks}`, (route) =>
      route.fulfill(ready ? { json: body } : { status: 202, json: { status: 'pending' } }),
    );
    await page.goto(pages.factory);
    await expect(page.locator('h1')).toContainText('Iron Plates');

    const pendingTile = page
      .locator('app-findings-summary mat-card')
      .filter({ hasText: 'design risks being worked out' });
    await expect(pendingTile).toContainText('…');
    await expect(pendingTile).not.toHaveAttribute('role', 'button');
    await evidence(page, 'design-risks-being-worked-out', page.locator('app-findings-summary'));
    await open(page, 'Pipe design');
    await expect(page.locator('app-sidebar')).toContainText(
      'The analysis service is working out the pipe design risks.',
    );
    await railButton(page, 'Pipe design').click();

    ready = true;
    await expect(designRisksTile(page)).toContainText('1 design risk', { timeout: 10_000 });
    await expect(pendingTile).toHaveCount(0);
    await expect(designRisksTile(page)).toHaveCSS('border-style', 'solid');
    await evidence(page, 'design-risks-tile', page.locator('app-findings-summary'));

    await designRisksTile(page).click();
    const row = kind(page, 'A feed pipe below the input');
    const unconnected = tab(page).getByLabel(
      'Show 1 more on unconnected networks (no machine on them yet)',
    );
    await expect(tab(page)).toBeVisible();
    await expect(found(page)).toHaveCount(1);
    await expect(row.locator('summary')).toContainText('· 1');
    await expect(unconnected).not.toBeChecked();

    await unconnected.check();
    await expect(row.locator('summary')).toContainText('· 2');
    await row.locator('summary strong').click();
    await expect(row.locator('li', { hasText: '· unconnected' })).toHaveCount(1);
    await expect(designRisksTile(page)).toContainText('2 design risks');
  });

  test("says on a factory's tile and Pipe design tab that the design risks couldn't be worked out, and why", async ({
    page,
  }) => {
    await page.route(`**${designRisks}`, (route) =>
      route.fulfill({
        status: 500,
        json: {
          title: "The pipes of this snapshot couldn't be worked out",
          status: 500,
          detail: 'A pipe ran uphill forever',
          code: 'World.PipesFailed',
        },
      }),
    );
    await page.goto(pages.factory);
    await expect(page.locator('h1')).toContainText('Iron Plates');

    const failedTile = page
      .locator('app-findings-summary mat-card')
      .filter({ hasText: "design risks couldn't be worked out" });
    await expect(failedTile).toContainText('?');
    await expect(failedTile).not.toHaveAttribute('role', 'button');
    await open(page, 'Pipe design');
    await expect(page.locator('app-sidebar')).toContainText(
      "The pipe design risks couldn't be worked out: A pipe ran uphill forever",
    );
  });

  test('lists a needless kind under the last heading, lights it up in its calmer colour, frames its part on a click without leaving the tab (BR-A25)', async ({
    page,
  }) => {
    const insideTheArea = { x: 2439.6549, y: -1941.5029, z: 19.1073 };
    await page.route(`**${designRisks}`, (route) =>
      route.fulfill({ json: withANeedlessPump(insideTheArea) }),
    );
    await page.goto(pages.area);
    await expect(page.locator('.page-header')).toContainText('5 machines');
    await expect(page.locator('.stage canvas')).toBeVisible();
    const before = viewUncovered(page) ? await litNeedless(page) : 0;
    const beforeFocused = viewUncovered(page) ? await litNeedlessFocused(page) : 0;
    await open(page, 'Pipe design');
    const pump = kind(page, 'A pump that lifts nothing');

    await expect(tab(page).getByRole('heading')).toHaveText([
      'Stops the flow',
      'Can stop a machine later',
      'Works badly',
      'Needless',
    ]);
    await expect(found(page)).toHaveCount(2);
    await expect(found(page).last().locator('summary strong')).toHaveText(
      'A pump that lifts nothing',
    );
    await expect(pump.locator('summary')).toContainText('· 1');
    await expect(pump.locator('.dot')).toHaveCSS('background-color', 'rgb(144, 164, 174)');
    await expect(kind(page, 'A pump on a gas line')).toHaveClass(/quiet/);
    if (viewUncovered(page))
      await expect.poll(() => litNeedless(page)).toBeGreaterThan(before + 50);
    if (phone(page)) await noSidewaysScroll(page);
    await evidence(page, 'pipe-design-in-3d', tab(page));

    await pump.locator('summary strong').click();
    await expect(pump.locator('.about').first()).toContainText('Pipeline Manual, p. 7.');
    await expect(pump.locator('li')).toContainText('room left without it: 8 m');

    await pump.getByRole('checkbox').uncheck();
    if (viewUncovered(page)) await expect.poll(() => litNeedless(page)).toBeLessThanOrEqual(before);
    await pump.getByRole('checkbox').check();
    if (viewUncovered(page))
      await expect.poll(() => litNeedless(page)).toBeGreaterThan(before + 50);
    const litFromAfar = viewUncovered(page) ? (await litNeedless(page)) - before : 0;

    const part = pump.getByRole('button', { name: /Water Extractor/ });
    await part.click();
    await expect(part).toHaveAttribute('aria-pressed', 'true');
    await expect(railButton(page, 'Pipe design')).toHaveAttribute('aria-pressed', 'true');
    if (viewUncovered(page))
      await expect
        .poll(() => litNeedlessFocused(page))
        .toBeGreaterThan(Math.max(beforeFocused + 50, 1.5 * litFromAfar));

    await open(page, 'Info');
    if (viewUncovered(page))
      await expect.poll(() => litNeedlessFocused(page)).toBeLessThanOrEqual(beforeFocused);
  });

  test("counts a needless part on a factory's design risks tile and lists it on its tab (BR-A25)", async ({
    page,
  }) => {
    const betweenTheSmelters = { x: 2522, y: -1976, z: 41 };
    await page.route(`**${designRisks}`, (route) =>
      route.fulfill({ json: withANeedlessPump(betweenTheSmelters) }),
    );
    await page.goto(pages.factory);
    await expect(page.locator('h1')).toContainText('Iron Plates');

    await expect(designRisksTile(page)).toContainText('1 design risk');
    await open(page, 'Pipe design');
    await expect(found(page)).toHaveCount(1);
    await expect(kind(page, 'A pump that lifts nothing').locator('summary')).toContainText('· 1');
  });

  test('lists a pipe short of head lift in its colour, frames it on a click, and leaves its orange tube when unticked', async ({
    page,
  }) => {
    await page.route(`**${map}`, (route) => route.fulfill({ json: withTheFeedPipeShort() }));
    await page.route(`**${designRisks}`, (route) =>
      route.fulfill({ json: withTheFeedPipeShortOfHeadLift() }),
    );
    await page.goto(pages.area);
    await expect(page.locator('.page-header')).toContainText('5 machines');
    await expect(page.locator('.stage canvas')).toBeVisible();
    const before = viewUncovered(page) ? await litShort(page) : 0;
    await open(page, 'Pipe design');
    const row = kind(page, 'Short of head lift');

    await expect(found(page)).toHaveCount(1);
    await expect(row.locator('summary')).toContainText('· 1');
    await expect(row.locator('.dot')).toHaveCSS('background-color', 'rgb(183, 28, 28)');
    if (viewUncovered(page)) await expect.poll(() => litShort(page)).toBeGreaterThan(before + 50);
    await row.locator('summary strong').click();
    await expect(row.locator('.about').first()).toContainText('Pipeline Manual, p. 5.');
    await expect(row.locator('li')).toContainText('how far short: 4 m');
    const litFromAfar = viewUncovered(page) ? await litShort(page) : 0;

    const part = row.getByRole('button', { name: /Clean Pipeline Mk\.2/ });
    await part.click();
    await expect(part).toHaveAttribute('aria-pressed', 'true');
    if (viewUncovered(page))
      await expect.poll(() => litShortFocused(page)).toBeGreaterThan(3 * litFromAfar);

    const orangeUnderTheHighlight = viewUncovered(page) ? await orangeish(page) : 0;

    await row.getByRole('checkbox').uncheck();
    if (viewUncovered(page)) {
      await expect.poll(() => litShortFocused(page)).toBe(0);
      await expect.poll(() => orangeish(page)).toBeGreaterThan(orangeUnderTheHighlight + 50);
      const orange = await orangePixels(page);
      const onTheTube = orange[Math.floor(orange.length / 2)];
      const view = (await page.locator('.stage canvas').boundingBox())!;
      await page.locator('.stage canvas').click({
        position: { x: view.width * onTheTube.across, y: view.height * onTheTube.down },
      });
      await open(page, 'Info');
      await expect(page.locator('app-sidebar')).toContainText(
        'Head lift: 4 m short: fluid may not get across',
      );
    }
  });

  test('See in 3D on the map opens the area around a chosen pipe design risk with it framed in its tab, and around a belt with a loose end with it selected in the Info panel', async ({
    page,
  }) => {
    const seeIn3d = (around: Locator) => around.getByRole('link', { name: 'See in 3D' });

    await page.goto(pages.map);
    await whole(page);
    await open(page, 'Pipe design');
    const mapTab = page.locator('section.pipe-design');
    const feedPipe = mapTab
      .locator('details')
      .filter({ has: page.locator('summary strong', { hasText: 'A feed pipe below the input' }) });
    await feedPipe.locator('summary strong').click();
    const part = feedPipe.locator('li a', { hasText: 'Clean Pipeline Mk.2' });
    await part.click();
    await expect(part).toHaveAttribute('aria-current', 'true');
    const chosen = mapTab.getByRole('region', { name: 'Chosen pipe design risk' });
    await expect(chosen).toContainText('A feed pipe below the input');
    await expect(chosen).toContainText('Clean Pipeline Mk.2');
    await expect(chosen).toContainText('dips below the input: 2 m');
    await seeIn3d(chosen).click();

    await expect(page).toHaveURL(
      /\/area\?x0=\d+&y0=-\d+&x1=\d+&y1=-\d+&pipeDesign=feedPipeBelowTheInput&piece=.+2147257019/,
    );
    await expect(page.locator('.stage canvas')).toBeVisible();
    if (viewUncovered(page)) await expect.poll(() => litFocused(page)).toBeGreaterThan(300);
    if (tabLiesOverPage(page)) await open(page, 'Pipe design');
    await expect(
      kind(page, 'A feed pipe below the input').getByRole('button', {
        name: /Clean Pipeline Mk\.2/,
      }),
    ).toHaveAttribute('aria-pressed', 'true');
    await evidence(page, 'see-in-3d-pipe-design', page.locator('.stage'), tab(page));

    await page.goto(`${pages.map}?focus=${looseBelt}`);
    await whole(page);
    await mapStoppedMoving(page);
    const popup = page.locator('.leaflet-popup');
    const map = (await page.locator('.leaflet-container').boundingBox())!;
    const [x, y] = [map.x + map.width / 2, map.y + map.height / 2];
    await zoomIn(page);
    await zoomIn(page);
    await mapStoppedMoving(page);
    await expect.poll(() => colourLeftOf(page, x, y)).toEqual(bottleneckRed);
    await expect(page.locator('.legend')).toContainText('Bottleneck or loose end');
    for (const across of BeltHitTries) {
      await page.mouse.click(x, y + across);
      if (await popup.isVisible()) break;
    }
    if (!(await touch(page))) await page.mouse.move(x, map.y + map.height - LegendClear);
    await expect(popup).toHaveCSS('opacity', '1');
    await expect(page.locator('.leaflet-tooltip')).toHaveCount(0);
    await expect(popup).toContainText('Conveyor Belt Mk.6');
    await expect(popup).toContainText('One end connected to nothing');
    await evidence(page, 'loose-end-popup', popup);
    await seeIn3d(popup).click();

    await expect(page).toHaveURL(/\/area\?x0=\d+&y0=-\d+&x1=\d+&y1=-\d+&select=.+2147274025/);
    await expect(page.locator('.stage canvas')).toBeVisible();
    if (tabLiesOverPage(page)) await open(page, 'Info');
    const info = page.locator('app-sidebar').getByText('One end connected to nothing');
    await expect(info).toBeVisible();
    await evidence(page, 'see-in-3d-loose-end', page.locator('.stage'), info);
  });
});

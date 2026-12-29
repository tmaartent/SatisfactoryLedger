import { Locator, Page } from '@playwright/test';

import { holdBack, pipes, snapshot } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import {
  evidence,
  expect,
  inView,
  noSidewaysScroll,
  pages,
  phone,
  tabLiesOverPage,
  test,
  touch,
  whole,
} from './test';
import { mapStoppedMoving } from './map';

const pumpWithoutPower = 'Persistent_Level:PersistentLevel.Build_PipelinePump_C_2147177183';

const shortPipeConnectedAtBothEnds = 'Build_PipelineMK2_C_2146429506';

const tab = (page: Page) => page.locator('section.pipe-design');

const kind = (page: Page, title: string) =>
  tab(page)
    .locator('details')
    .filter({ has: page.locator('strong', { hasText: title }) });

const markers = (page: Page, title?: string) =>
  page.locator(title ? `.design-risk[title="${title}"]` : '.design-risk');

async function popupOpens(page: Page, title: string): Promise<Locator> {
  const popup = page.locator('.leaflet-popup', { hasText: title });
  await expect(popup).toHaveCSS('opacity', '1');
  return popup;
}

async function open(page: Page, label: string): Promise<void> {
  const button = page.locator(`app-sidebar nav.rail button[aria-label="${label}"]`);
  if ((await button.getAttribute('aria-pressed')) !== 'true') await button.click();
}

async function openPipeDesign(page: Page, path: string): Promise<void> {
  await page.goto(path);
  await whole(page);
  await open(page, 'Pipe design');
  await expect(tab(page).locator('details').first()).toBeVisible();
}

async function uncoverTheMap(page: Page): Promise<void> {
  if (tabLiesOverPage(page) && !phone(page))
    await page.getByRole('button', { name: 'Collapse the sidebar' }).click();
}

async function placeOnTheMap(page: Page, marker: Locator): Promise<{ x: number; y: number }> {
  const [at, around] = [(await marker.boundingBox())!, (await page.locator('.map').boundingBox())!];
  return { x: at.x - around.x, y: at.y - around.y };
}

const LeafletInertiaWindow = 100;

async function panUntilAt(
  page: Page,
  marker: Locator,
  there: { x: number; y: number },
): Promise<void> {
  await expect(async () => {
    const now = (await marker.boundingBox())!;
    if (Math.hypot(now.x - there.x, now.y - there.y) < 2) return;
    const map = (await page.locator('.map').boundingBox())!;
    const [x, y] = [map.x + map.width / 4, map.y + map.height / 4];
    await page.mouse.move(x, y);
    await page.mouse.down();
    await page.mouse.move(x + there.x - now.x, y + there.y - now.y, { steps: 8 });
    await page.waitForTimeout(LeafletInertiaWindow);
    await page.mouse.up();
    const moved = (await marker.boundingBox())!;
    expect(Math.hypot(moved.x - there.x, moved.y - there.y)).toBeLessThan(2);
  }).toPass();
}

async function nearest(page: Page, to: Locator, title: string): Promise<Locator> {
  const from = (await to.boundingBox())!;
  const all = markers(page, title);
  let best = 0;
  let distance = Infinity;
  for (let at = 0; at < (await all.count()); at++) {
    const box = await all.nth(at).boundingBox();
    if (!box) continue;
    const apart = Math.hypot(box.x - from.x, box.y - from.y);
    if (apart < distance) [best, distance] = [at, apart];
  }
  return all.nth(best);
}

const headLiftOrange = [0xff, 0xa7, 0x26];

const ColourTolerance = 12;

const FocusRing = 40;

async function orangeAtTheFocus(page: Page): Promise<number> {
  const map = (await page.locator('.leaflet-container').boundingBox())!;
  const shot = (
    await page.screenshot({
      clip: {
        x: map.x + map.width / 2 - FocusRing / 2,
        y: map.y + map.height / 2 - FocusRing / 2,
        width: FocusRing,
        height: FocusRing,
      },
    })
  ).toString('base64');
  return page.evaluate(
    async ({ shot, colour: [red, green, blue], tolerance }) => {
      const image = await createImageBitmap(
        await (await fetch(`data:image/png;base64,${shot}`)).blob(),
      );
      const canvas = document.createElement('canvas');
      canvas.width = image.width;
      canvas.height = image.height;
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
    { shot, colour: headLiftOrange, tolerance: ColourTolerance },
  );
}

const pipeId = (name: string) => `Persistent_Level:PersistentLevel.${name}`;

const kindsUnderTheirOrder = [
  'Stops the flow',
  'Short of head lift',
  'A pump without power',
  'A pump built backwards',
  'Can stop a machine later',
  'Near the limit',
  'A secondary output not at the bottom',
  'A secondary output fed back',
  'Works badly',
  'A valve built backwards',
  'A split with an unlimited branch',
  'A full line with no loop back',
  'A feed pipe below the input',
  'Machines past a heap are served last',
  'A buffer too high to fill',
  'Buffers in a row',
  'A fluid buffer on a gas line',
  'Needless',
  'A pump that lifts nothing',
  'A pump on a gas line',
];

test.describe('the Pipe design tab (BR-A24, BR-A25)', () => {
  test("lists the kinds in their fixed order under its headings, what stops the flow first and the needless ones last, shows the unconnected networks' on the toggle, folds a kind open, focuses the map on its piece with the risk's order and summary on its card, and brings it back there on a second tap", async ({
    page,
  }) => {
    await openPipeDesign(page, pages.pipes);
    const pump = kind(page, 'A pump without power');
    const feedPipe = kind(page, 'A feed pipe below the input');
    const heap = kind(page, 'Machines past a heap are served last');
    const liftsNothing = kind(page, 'A pump that lifts nothing');
    const unconnected = tab(page).getByLabel(
      'Show 1 more on unconnected networks (no machine on them yet)',
    );

    await expect(pump.locator('summary')).toContainText('· 1');
    await expect(feedPipe.locator('summary')).toContainText('· 45');
    await expect(heap.locator('summary')).toContainText('· 2');
    await expect(liftsNothing.locator('summary')).toContainText('· 1');
    await expect(kind(page, 'A pump on a gas line').locator('summary')).toContainText('· 0');
    await expect(tab(page).locator('h3, summary strong')).toHaveText(kindsUnderTheirOrder);
    await expect(tab(page).locator('summary .dot')).toHaveCount(16);
    await expect(markers(page)).toHaveCount(74);
    await expect(unconnected).not.toBeChecked();
    if (phone(page)) await noSidewaysScroll(page);
    await evidence(page, 'pipe-design-tab', tab(page));

    await unconnected.check();
    await expect(feedPipe.locator('summary')).toContainText('· 46');
    await expect(markers(page)).toHaveCount(75);
    await feedPipe.locator('summary strong').click();
    await expect(feedPipe.locator('li', { hasText: '· unconnected' })).toHaveCount(1);
    await feedPipe.locator('summary strong').click();
    await unconnected.uncheck();
    await expect(feedPipe.locator('summary')).toContainText('· 45');
    await expect(markers(page)).toHaveCount(74);

    await liftsNothing.locator('summary strong').click();
    await expect(liftsNothing.locator('.about').first()).toContainText('Pipeline Manual, p. 7.');
    await expect(liftsNothing.locator('li')).toContainText('room left without it: 8 m');
    await expect(liftsNothing.locator('li a')).toHaveAttribute(
      'href',
      /focus=.*Build_PipelinePump_C_2147107337/,
    );
    await liftsNothing.locator('summary strong').click();

    await pump.locator('summary strong').click();
    await expect(pump.locator('.about').first()).toBeVisible();
    await expect(pump.locator('.about').first()).toContainText('Pipeline Manual, pp. 5, 7.');
    await expect(pump.locator('li')).toContainText('1 pipe only unpowered pumps lift');
    await evidence(page, 'kind-folds', tab(page));

    await pump.locator('li a').click();
    await expect.poll(() => new URL(page.url()).searchParams.get('focus')).toBe(pumpWithoutPower);
    const chosen = tab(page).getByRole('region', { name: 'Chosen pipe design risk' });
    await expect(chosen).toContainText('Stops the flow');
    await expect(chosen.getByRole('heading')).toHaveText('A pump without power');
    await expect(chosen).toContainText('An unpowered pump lifts nothing');
    await expect(chosen).toBeInViewport();
    await chosen.getByText('Stops the flow').scrollIntoViewIfNeeded();
    await mapStoppedMoving(page);
    await evidence(page, 'risk-focus', page.locator('.map'), chosen);

    const marker = markers(page, 'A pump without power');
    await expect(page.locator('.leaflet-tooltip')).toContainText('Pipeline Pump Mk.1');
    await mapStoppedMoving(page);
    const focused = await placeOnTheMap(page, marker);

    const before = (await marker.boundingBox())!;
    await panUntilAt(page, marker, { x: before.x + 60, y: before.y + 40 });
    expect(await placeOnTheMap(page, marker)).not.toEqual(focused);
    const sheet = page.locator('app-sidebar');
    if (phone(page)) {
      await sheet.getByRole('button', { name: 'Full height' }).click();
      await expect(sheet.getByRole('button', { name: 'Half height' })).toBeVisible();
    }
    await pump.locator('li a').click();

    if (phone(page)) await expect(sheet.getByRole('button', { name: 'Full height' })).toBeVisible();
    await mapStoppedMoving(page);
    const again = await placeOnTheMap(page, marker);
    expect(Math.abs(again.x - focused.x)).toBeLessThanOrEqual(1);
    expect(Math.abs(again.y - focused.y)).toBeLessThanOrEqual(1);
  });

  test('greys out the kinds with no risks and those not checked, with the reason, each in its place under its order', async ({
    page,
  }) => {
    const designRisks = `/api/v1/world/snapshots/${snapshot}/design-risks`;
    const answers: Record<string, { body: unknown }> = recorded.answers;
    const body: { kinds: { kind: string }[] } = JSON.parse(
      JSON.stringify(answers[`GET ${designRisks}`].body),
    );
    const buffers = body.kinds.find((one) => one.kind === 'buffersInARow')!;
    Object.assign(buffers, {
      notCheckedBecause:
        "The snapshot doesn't say which fluids are gases: import the save again to check this.",
    });
    await page.route(`**${designRisks}`, (route) => route.fulfill({ json: body }));
    await openPipeDesign(page, pages.map);
    const quiet = tab(page).locator('details.quiet');
    const notChecked = kind(page, 'Buffers in a row');

    await expect(quiet).toHaveCount(14);
    await expect(notChecked).toHaveClass(/quiet/);
    await expect(notChecked.locator('summary')).toHaveText(/Buffers in a row\s*· not checked/);
    await expect(tab(page).locator('h3, summary strong')).toHaveText(kindsUnderTheirOrder);
    await notChecked.locator('summary strong').click();
    await expect(notChecked).toContainText("doesn't say which fluids are gases");
    await evidence(page, 'kinds-greyed', tab(page));
  });

  test("puts a marker per risk on the map in its kind's colour, without an unticked kind's, a needless kind's in a calmer colour and gone when unticked, only while the tab is open", async ({
    page,
  }) => {
    await openPipeDesign(page, pages.pipes);
    const dot = kind(page, 'A pump without power').locator('summary .dot');
    const colour = await dot.evaluate((element) => getComputedStyle(element).backgroundColor);
    const feedPipe = kind(page, 'A feed pipe below the input').getByLabel(
      'Show A feed pipe below the input',
    );
    const heap = 'Machines past a heap are served last';
    const heapColour = await kind(page, heap)
      .locator('summary .dot')
      .evaluate((element) => getComputedStyle(element).backgroundColor);
    const calmColour = await kind(page, 'A pump that lifts nothing')
      .locator('summary .dot')
      .evaluate((element) => getComputedStyle(element).backgroundColor);

    await feedPipe.uncheck();
    await expect(markers(page, 'A feed pipe below the input')).toHaveCount(0);
    await expect(markers(page)).toHaveCount(29);
    await feedPipe.check();
    const liftsNothing = kind(page, 'A pump that lifts nothing').getByLabel(
      'Show A pump that lifts nothing',
    );
    await liftsNothing.uncheck();
    await expect(markers(page, 'A pump that lifts nothing')).toHaveCount(0);
    await expect(markers(page)).toHaveCount(73);
    await liftsNothing.check();
    await uncoverTheMap(page);

    await expect(markers(page)).toHaveCount(74);
    await expect(markers(page, 'A pump that lifts nothing').locator('span')).toHaveCSS(
      'background-color',
      calmColour,
    );
    await expect(markers(page, 'A pump without power').locator('span')).toHaveCSS(
      'background-color',
      colour,
    );
    expect(heapColour).not.toBe(colour);
    await expect(markers(page, heap)).toHaveCount(2);
    await expect(markers(page, heap).first().locator('span')).toHaveCSS(
      'background-color',
      heapColour,
    );
    await evidence(page, 'risk-markers', page.locator('.map'));
    await open(page, 'Info');
    await expect(markers(page)).toHaveCount(0);
  });

  test("opens a marker's popup with the kind, the piece, the machines and the numbers, on Enter too but not while an area is being chosen, and sets two risks on one pipe side by side", async ({
    page,
  }) => {
    await openPipeDesign(page, `${pages.pipes}?focus=${pumpWithoutPower}`);
    await uncoverTheMap(page);
    const pump = markers(page, 'A pump without power');
    const pipe = await nearest(page, pump, 'A feed pipe below the input');
    const [one, other] = [(await pump.boundingBox())!, (await pipe.boundingBox())!];

    expect(Math.hypot(one.x - other.x, one.y - other.y)).toBeGreaterThanOrEqual(one.width);
    await pump.click();
    const popup = await popupOpens(page, 'A pump without power');
    await expect(() => inView(page, '.leaflet-popup-content')).toPass();
    await expect(popup).toContainText('Pipeline Pump Mk.1');
    await expect(popup).toContainText('Water Extractor');
    await expect(popup).toContainText('1 pipe only unpowered pumps lift');
    await evidence(page, 'risk-popup', popup);

    const closeThePopup = async () => {
      await page.locator('.leaflet-popup-close-button').click();
      await expect(page.locator('.leaflet-popup')).toHaveCount(0);
    };
    await closeThePopup();
    if (await touch(page)) {
      const chooseAnArea = page.getByRole('button', { name: 'Select an area' });
      await chooseAnArea.click();
      await pump.press('Enter');
      await expect(page.locator('.leaflet-popup')).toHaveCount(0);
      await chooseAnArea.click();
      await pump.press('Enter');
      await popupOpens(page, 'A pump without power');
      await closeThePopup();
    }
    await panUntilAt(page, pump, one);
    await pipe.click();
    await evidence(
      page,
      'two-risks-one-pipe',
      await popupOpens(page, 'A feed pipe below the input'),
    );
  });

  test('lists a pipe short of head lift in its colour, focuses the map on its piece, and hides its markers but not the orange tube when unticked', async ({
    page,
  }) => {
    await openPipeDesign(page, pages.pipes);
    const short = kind(page, 'Short of head lift');

    await expect(short.locator('summary')).toContainText('· 10');
    await expect(short.locator('summary .dot')).toHaveCSS('background-color', 'rgb(183, 28, 28)');
    await expect(markers(page, 'Short of head lift')).toHaveCount(10);
    await expect(markers(page, 'Short of head lift').first().locator('span')).toHaveCSS(
      'background-color',
      'rgb(183, 28, 28)',
    );
    await short.locator('summary strong').click();
    await expect(short.locator('.about').first()).toContainText('Pipeline Manual, p. 5.');
    const part = short
      .locator('li')
      .filter({ has: page.locator(`a[href*="${shortPipeConnectedAtBothEnds}"]`) });
    await expect(part).toContainText('how far short: 4 m');
    await evidence(page, 'short-of-head-lift', tab(page));

    await part.locator('a').click();
    await expect
      .poll(() => new URL(page.url()).searchParams.get('focus'))
      .toBe(pipeId(shortPipeConnectedAtBothEnds));
    await short.getByLabel('Show Short of head lift').uncheck();
    await expect(markers(page, 'Short of head lift')).toHaveCount(0);
    await expect(markers(page)).toHaveCount(64);
    await uncoverTheMap(page);
    if (!phone(page)) await expect.poll(() => orangeAtTheFocus(page)).toBeGreaterThan(0);
    await expect(markers(page, 'Short of head lift')).toHaveCount(0);
  });
});

test.describe("a pipe's head lift status on the map (BR-A22)", () => {
  test('says in its tooltip whether it is within head lift, near the limit or short of it, still once the analysis comes in, and draws only a short one orange', async ({
    page,
  }) => {
    const tooltip = page.locator('.leaflet-tooltip', { hasText: 'Head lift' }).last();

    await page.goto(`${pages.pipes}?focus=${pipeId('Build_PipelineMK2_C_2147442984')}`);
    await expect(tooltip).toContainText('Head lift: 10 m to spare');
    expect(await orangeAtTheFocus(page)).toBe(0);

    const letTheAnalysisIn = await holdBack(page, /\/analysis$/);
    await page.goto(`${pages.pipes}?focus=${pipeId('Build_PipelineMK2_C_2147264909')}`);
    await expect(tooltip).toContainText('Head lift: near the limit, 0 m left under the max');
    const analysis = page.waitForResponse('**/analysis');
    await letTheAnalysisIn();
    await analysis;
    await page.evaluate(() => new Promise((drawn) => setTimeout(drawn, 500)));
    await expect(tooltip).toContainText('Head lift: near the limit, 0 m left under the max');
    await evidence(page, 'head-lift-near-the-limit', tooltip);
    expect(await orangeAtTheFocus(page)).toBe(0);

    await page.goto(`${pages.pipes}?focus=${pipeId(shortPipeConnectedAtBothEnds)}`);
    await expect(tooltip).toContainText('Head lift: 4 m short: fluid may not get across');
    await expect.poll(() => orangeAtTheFocus(page)).toBeGreaterThan(0);
  });
});

test.describe('the pipes while the analysis service works them out (BR-A22, BR-A24)', () => {
  const designRisks = new RegExp(`/api/v1/world/snapshots/${pipes}/design-risks$`);
  const shortPipe = pipeId(shortPipeConnectedAtBothEnds);

  test('shows the map at once without head lifts, says so in the Pipe design tab, and adds both when they are ready', async ({
    page,
  }) => {
    let ready = false;
    const answers: Record<string, { body: unknown }> = recorded.answers;
    const map: { conveyors: object[] } = JSON.parse(
      JSON.stringify(answers[`GET /api/v1/world/snapshots/${pipes}/map`].body),
    );
    await page.route(designRisks, (route) =>
      ready ? route.fallback() : route.fulfill({ status: 202, json: { status: 'pending' } }),
    );
    await page.route(new RegExp(`/api/v1/world/snapshots/${pipes}/map$`), (route) =>
      ready
        ? route.fallback()
        : route.fulfill({
            json: { ...map, conveyors: map.conveyors.map((c) => ({ ...c, headLift: null })) },
          }),
    );
    await page.goto(`${pages.pipes}?focus=${shortPipe}`);

    const tooltip = page.locator('.leaflet-tooltip').last();
    await expect(tooltip).toContainText('Pipeline Mk.2');
    await expect(tooltip).not.toContainText('Head lift');
    expect(await orangeAtTheFocus(page)).toBe(0);
    await open(page, 'Pipe design');
    await expect(tab(page)).toContainText(
      'The analysis service is working out the pipe design risks.',
    );
    await expect(tab(page).locator('mat-progress-bar')).toBeVisible();
    await evidence(page, 'pipe-design-being-worked-out', tab(page));

    ready = true;
    await expect(tab(page).locator('details').first()).toBeVisible({ timeout: 10_000 });
    await expect(tab(page).locator('mat-progress-bar')).toHaveCount(0);
    await expect(kind(page, 'Short of head lift').locator('summary')).toContainText('· 10');
    await expect(markers(page, 'Short of head lift')).toHaveCount(10);
    await expect(tooltip).toContainText('Head lift: 4 m short', { timeout: 10_000 });
    await mapStoppedMoving(page);
    await evidence(page, 'pipe-design-worked-out', tab(page), page.locator('.map'));

    await page.locator('app-sidebar nav.rail button[aria-label="Pipe design"]').click();
    await expect.poll(() => orangeAtTheFocus(page), { timeout: 10_000 }).toBeGreaterThan(0);
  });

  test('adds the head lifts to a map that was still loading when the pipes became ready', async ({
    page,
  }) => {
    let ready = false;
    const answers: Record<string, { body: unknown }> = recorded.answers;
    const map: { conveyors: object[] } = JSON.parse(
      JSON.stringify(answers[`GET /api/v1/world/snapshots/${pipes}/map`].body),
    );
    const heldMaps: (() => Promise<void>)[] = [];
    await page.route(designRisks, (route) =>
      ready ? route.fallback() : route.fulfill({ status: 202, json: { status: 'pending' } }),
    );
    await page.route(new RegExp(`/api/v1/world/snapshots/${pipes}/map$`), async (route) => {
      if (heldMaps.length > 0) {
        await route.fallback();
        return;
      }
      heldMaps.push(() =>
        route.fulfill({
          json: { ...map, conveyors: map.conveyors.map((c) => ({ ...c, headLift: null })) },
        }),
      );
    });
    const pending = page.waitForResponse((r) => designRisks.test(r.url()) && r.status() === 202);
    await page.goto(`${pages.pipes}?focus=${shortPipe}`);
    await pending;

    ready = true;
    await page.waitForResponse((r) => designRisks.test(r.url()) && r.status() === 200, {
      timeout: 10_000,
    });
    await Promise.all(heldMaps.map((answer) => answer()));

    await expect(page.locator('.leaflet-tooltip').last()).toContainText('Head lift: 4 m short', {
      timeout: 10_000,
    });
  });

  test('names a risk by its building and focuses the map on it while the map is still loading', async ({
    page,
  }) => {
    const letTheMapIn = await holdBack(page, new RegExp(`/snapshots/${pipes}/map$`));
    await page.goto(pages.pipes);
    await open(page, 'Pipe design');
    const pump = kind(page, 'A pump without power');
    await pump.locator('summary strong').click();

    await expect(pump.locator('li strong')).toHaveText('Pipeline Pump Mk.1');
    await pump.locator('li a').click();
    await uncoverTheMap(page);
    await mapStoppedMoving(page);
    await expect(() => inView(page, '.design-risk[title="A pump without power"]')).toPass();
    const marker = markers(page, 'A pump without power');
    const map = page.locator('.map');
    const focused = await placeOnTheMap(page, marker);
    expect(Math.abs(focused.x - (await map.boundingBox())!.width / 2)).toBeLessThan(FocusRing);
    await evidence(page, 'risk-focus-before-the-map', map);

    await letTheMapIn();
    await expect(page.locator('.leaflet-tooltip')).toContainText('Pipeline Pump Mk.1');
    await mapStoppedMoving(page);
    expect(await placeOnTheMap(page, marker)).toEqual(focused);
  });

  test('keeps the map where it is when the map comes in with another middle for the pipe in focus', async ({
    page,
  }) => {
    const letTheMapIn = await holdBack(page, new RegExp(`/snapshots/${pipes}/map$`));
    await page.goto(pages.pipes);
    await open(page, 'Pipe design');
    const line = kind(page, 'A full line with no loop back');
    await line.locator('summary strong').click();
    await line.locator('li a').click();
    await uncoverTheMap(page);
    await mapStoppedMoving(page);
    const marker = markers(page, 'A full line with no loop back');
    await expect(marker).toBeVisible();
    const focused = await placeOnTheMap(page, marker);

    await letTheMapIn();
    await expect(page.locator('.leaflet-tooltip')).toContainText('Pipeline Mk.2');
    await mapStoppedMoving(page);
    expect(await placeOnTheMap(page, marker)).toEqual(focused);
  });

  test('says in the Pipe design tab why the pipes could not be worked out, and still shows the map without head lifts', async ({
    page,
  }) => {
    const reason = 'Response status code does not indicate success: 500 (Internal Server Error).';
    const answers: Record<string, { body: unknown }> = recorded.answers;
    const map: { conveyors: object[] } = JSON.parse(
      JSON.stringify(answers[`GET /api/v1/world/snapshots/${pipes}/map`].body),
    );
    await page.route(designRisks, (route) =>
      route.fulfill({
        status: 500,
        json: {
          title: "The pipes of this snapshot couldn't be worked out",
          status: 500,
          detail: reason,
          code: 'World.PipesFailed',
        },
      }),
    );
    await page.route(new RegExp(`/api/v1/world/snapshots/${pipes}/map$`), (route) =>
      route.fulfill({
        json: { ...map, conveyors: map.conveyors.map((c) => ({ ...c, headLift: null })) },
      }),
    );
    await page.goto(pages.pipes);
    await whole(page);

    await expect(page.locator('app-map-page > mat-progress-bar')).toHaveCount(0);
    await expect(
      page.locator('.leaflet-overlay-pane path, .leaflet-overlay-pane > canvas').first(),
    ).toBeAttached();
    await expect(page.locator('.leaflet-tooltip')).toHaveCount(0);
    await open(page, 'Pipe design');
    await expect(tab(page)).toContainText(
      `The pipe design risks couldn't be worked out: ${reason}`,
    );
    await expect(markers(page)).toHaveCount(0);
    await mapStoppedMoving(page);
    await evidence(page, 'pipe-design-failed', tab(page));
  });
});

test.describe('the resource nodes on a snapshot (BR-W9)', () => {
  test('are on the map only under Resource nodes and Arrangements', async ({ page }) => {
    await page.route('**/api/v1/catalog/icons', (route) =>
      route.fulfill({ json: { gameVersion: '1.1', descriptors: ['Desc_OreIron_C'] } }),
    );
    await page.goto(pages.map);
    await whole(page);
    const pins = page.locator('.node-pin');

    await expect(pins).toHaveCount(0);
    await open(page, 'Resource nodes');
    await expect(pins).not.toHaveCount(0);
    await open(page, 'Arrangements');
    await expect(pins).not.toHaveCount(0);
    await evidence(page, 'nodes-under-their-tab', page.locator('.map'));
    await open(page, 'Pipe design');
    await expect(pins).toHaveCount(0);
  });
});

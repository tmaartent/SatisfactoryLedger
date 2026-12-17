import { Locator, Page } from '@playwright/test';

import { rails } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { evidence, expect, pages, phone, tabLiesOverPage, test, touch, whole } from './test';
import { mapStoppedMoving } from './map';

const ColourTolerance = 12;

const recordedAnswers: Record<string, { body: unknown }> = recorded.answers;

const NotCheckedWithoutRails =
  "The snapshot doesn't hold the rails: import the save again to check this.";

const litNeutralTrack = [165, 165, 165];

const litBlueBlock = [69, 172, 255];

const litGreenBlock = [107, 195, 111];

const litStation = [255, 117, 70];

const litPickedRisk = [255, 235, 59];

const litT1Wrong1 = [156, 204, 101];

const litLocomotive = [69, 90, 100];

const litWagon = [207, 216, 220];

interface Lit {
  count: number;
  inside: { x: number; y: number } | null;
  middle: { x: number; y: number } | null;
}

async function litPixels(page: Page, colour: number[]): Promise<number> {
  return (await lit(page, colour)).count;
}

async function openLegend(page: Page): Promise<void> {
  const toggle = page.locator('.status-legend .legend-toggle');
  if (phone(page)) await toggle.click();
  await expect(page.locator('.status-legend .entries')).toBeVisible();
}

async function litWithLegendFolded(page: Page, colour: number[]): Promise<number> {
  if (!phone(page)) return litPixels(page, colour);
  const toggle = page.locator('.status-legend .legend-toggle');
  await toggle.click();
  await expect(page.locator('.status-legend .entries')).toBeHidden();
  const count = await litPixels(page, colour);
  await openLegend(page);
  return count;
}

async function press(page: Page, colour: number[]): Promise<void> {
  const { inside } = await lit(page, colour, [page.locator('.stage > :not(canvas)')]);
  expect(inside).not.toBeNull();
  await page.locator('.stage canvas').click({ position: inside! });
}

async function pointAt(page: Page, colour: number[]): Promise<{ x: number; y: number } | null> {
  const masks = [page.locator('.stage > :not(canvas)'), page.locator('app-sidebar')];
  const { inside } = await lit(page, colour, masks, 4);
  const box = await page.locator('.stage canvas').boundingBox();
  return inside && box && { x: box.x + inside.x, y: box.y + inside.y };
}

async function expectInTheMiddleOfTheSeenPart(page: Page, colour: number[]): Promise<void> {
  const seen = await page.locator('.stage canvas').evaluate((canvas) => {
    const rect = canvas.getBoundingClientRect();
    const toolbar = document.querySelector('.toolbar')?.getBoundingClientRect().bottom ?? 0;
    const top = Math.max(rect.top, toolbar, 0);
    const sidebar = document.querySelector('app-sidebar');
    const coveringTops = [sidebar, sidebar?.querySelector('.tab')]
      .filter((element) => element != null)
      .map((element) => element.getBoundingClientRect().top)
      .filter((coverTop) => coverTop > top);
    const bottom = Math.min(rect.bottom, innerHeight, ...coveringTops);
    return { top: top - rect.top, bottom: bottom - rect.top, width: rect.width };
  });
  const high = seen.bottom - seen.top;
  const offMiddle = async () => {
    const { middle } = await lit(page, colour);
    return middle
      ? Math.max(
          Math.abs(middle.y - (seen.top + high / 2)) / high,
          Math.abs(middle.x - seen.width / 2) / seen.width,
        )
      : Infinity;
  };
  await expect.poll(offMiddle).toBeLessThan(0.2);
}

async function lit(
  page: Page,
  colour: number[],
  mask: Locator[] = [],
  reach = 2,
  of = page.locator('.stage canvas'),
): Promise<Lit> {
  const shot = (await of.screenshot({ mask })).toString('base64');
  return page.evaluate(
    async ({ shot, colour: [red, green, blue], tolerance, reach }) => {
      const image = new Image();
      image.src = `data:image/png;base64,${shot}`;
      await image.decode();
      const canvas = Object.assign(document.createElement('canvas'), {
        width: image.width,
        height: image.height,
      });
      const context = canvas.getContext('2d')!;
      context.drawImage(image, 0, 0);
      const { data } = context.getImageData(0, 0, image.width, image.height);
      const litAt = (x: number, y: number) => {
        const at = (y * image.width + x) * 4;
        return (
          Math.max(
            Math.abs(data[at] - red),
            Math.abs(data[at + 1] - green),
            Math.abs(data[at + 2] - blue),
          ) <= tolerance
        );
      };
      let count = 0;
      const sum = { x: 0, y: 0 };
      let inside: { x: number; y: number } | null = null;
      for (let y = 0; y < image.height; y++)
        for (let x = 0; x < image.width; x++) {
          if (!litAt(x, y)) continue;
          count++;
          sum.x += x;
          sum.y += y;
          const steps = [-reach, 0, reach];
          const around = steps.flatMap((dy) => steps.map((dx) => [x + dx, y + dy]));
          if (
            !inside &&
            around.every(
              ([ax, ay]) => ax >= 0 && ay >= 0 && ax < image.width && ay < image.height,
            ) &&
            around.every(([ax, ay]) => litAt(ax, ay))
          )
            inside = { x: x / devicePixelRatio, y: y / devicePixelRatio };
        }
      const middle =
        count > 0
          ? { x: sum.x / count / devicePixelRatio, y: sum.y / count / devicePixelRatio }
          : null;
      return { count, inside, middle };
    },
    { shot, colour, tolerance: ColourTolerance, reach },
  );
}

test.describe('the rails in the 3D view of an area (ADR-0024)', () => {
  const railWorldsRails = new RegExp(`/api/v1/world/snapshots/${rails}/(rails|rail-design-risks)$`);

  test("draws the tracks, signals and stations in the area at once in the neutral rail colour while the blocks are worked out, then colours the tracks by block without turning the view; a pressed rail piece shows in the Info panel, and while a factory is defined a press passes through it; the Trains tab lists the area's train risks by train and draws a chosen one's routes and standing train", async ({
    page,
  }) => {
    let ready = false;
    await page.route('**/api/v1/catalog/icons', (route) =>
      route.fulfill({ json: { gameVersion: '1.1', descriptors: ['Desc_TrainStation_C'] } }),
    );
    await page.route(railWorldsRails, (route) =>
      ready ? route.fallback() : route.fulfill({ status: 202, json: { status: 'pending' } }),
    );
    await page.goto(pages.railArea);
    await whole(page);

    const legend = page.locator('.status-legend');
    await openLegend(page);
    await expect(legend).toContainText('Blocks: being worked out');
    await expect(legend).toContainText('Unused rail network');
    await expect(legend).toContainText('Signal in error');
    await expect.poll(() => litPixels(page, litNeutralTrack)).toBeGreaterThan(300);
    expect(await litPixels(page, litBlueBlock)).toBe(0);
    const stations = await litWithLegendFolded(page, litStation);
    expect(stations).toBeGreaterThan(100);
    await evidence(
      page,
      'rails-in-3d-neutral',
      page.locator('.stage'),
      legend.locator('.rail-key').first(),
    );

    ready = true;
    await expect(legend).toContainText('Tracks by block', { timeout: 10_000 });
    await expect(legend).not.toContainText('Blocks: being worked out');
    await expect.poll(() => litPixels(page, litBlueBlock)).toBeGreaterThan(100);
    expect(await litPixels(page, litGreenBlock)).toBeGreaterThan(100);
    expect(Math.abs((await litWithLegendFolded(page, litStation)) - stations)).toBeLessThan(
      stations / 50,
    );
    await evidence(
      page,
      'rails-in-3d-by-block',
      page.locator('.stage'),
      legend.locator('.rail-key').first(),
    );

    const info = page.locator('app-sidebar section.tab');
    const infoButton = page.locator('app-sidebar nav.rail button[aria-label="Info"]');
    await press(page, litBlueBlock);
    await expect(info.locator('h2.rail-piece')).toHaveText('Track');
    await expect(info).toContainText(/\d+ m long/);
    await expect(info).toContainText(/Block \d+/);
    await expect(info).toContainText(/Rail network \d+ of \d+/);
    await evidence(page, 'rail-piece-info', info.locator('h2.rail-piece'));
    if (tabLiesOverPage(page)) await infoButton.click();

    await press(page, litStation);
    await expect(info.locator('h2.rail-piece')).toHaveText('Train station');
    await expect(info.locator('h2.rail-piece app-game-icon img')).toHaveAttribute(
      'src',
      /icons\/Build_TrainStation_C$/,
    );
    await expect(info).toContainText('Platforms in their row');
    await expect(info.getByRole('link', { name: 'Show on the map' })).toHaveAttribute(
      'href',
      /\/map\?focus=.*Build_TrainStation_C/,
    );
    if (tabLiesOverPage(page)) await infoButton.click();

    const railDesignButton = page.locator('app-sidebar nav.rail button[aria-label="Rail design"]');
    const viewUncovered = !tabLiesOverPage(page);
    await railDesignButton.click();
    const railDesign = page.locator('app-sidebar section.rail-design');
    await expect(railDesign.locator('li button')).toHaveCount(1);
    await expect(railDesign).toContainText('Show 6 more on unused rail networks');
    if (viewUncovered) expect(await litPixels(page, litPickedRisk)).toBe(0);
    const junction = railDesign.getByRole('button', { name: /Block at 3,047, -1,576/ });
    await railDesign.locator('summary', { hasText: 'Junction guarded by block signals' }).click();
    await junction.click();
    const chosen = railDesign.getByRole('region', { name: 'Chosen rail design risk' });
    await expect(chosen).toContainText('Can lock or collide');
    await expect(chosen).toContainText('Junction guarded by block signals');
    await expect(chosen).toContainText('Block at 3,047, -1,576');
    if (viewUncovered) await expect.poll(() => litPixels(page, litPickedRisk)).toBeGreaterThan(300);
    await chosen.scrollIntoViewIfNeeded();
    await evidence(page, 'rail-design-risk-in-3d', page.locator('.stage'), chosen);
    await junction.click();
    await expect(chosen).toHaveCount(0);
    if (viewUncovered) await expect.poll(() => litPixels(page, litPickedRisk)).toBe(0);
    await junction.click();
    await chosen.getByRole('button', { name: 'Clear' }).click();
    await expect(chosen).toHaveCount(0);
    await railDesign.getByText('Show 6 more on unused rail networks').click();
    await expect(railDesign.locator('li button')).toHaveCount(7);
    await (viewUncovered ? infoButton : railDesignButton).click();

    await page.getByRole('button', { name: 'Define a factory' }).click();
    await press(page, litStation);
    if (!viewUncovered) {
      await expect(infoButton).toHaveAttribute('aria-pressed', 'false');
      await infoButton.click();
    }
    await expect(page.locator('section.factory')).toContainText('0 machines chosen');
    await expect(info.locator('h2.rail-piece')).toHaveCount(0);

    await page.goto(pages.trainArea);
    await whole(page);
    if (viewUncovered) expect(await litPixels(page, litT1Wrong1)).toBe(0);
    await page.locator('app-sidebar nav.rail button[aria-label="Trains"]').click();
    const trains = page.locator('app-sidebar section.trains');
    const train = trains.locator('ul.picker > li > button');
    await expect(train).toHaveCount(1);
    await expect(train).toContainText('T1 Wrong 1');
    await expect(train.locator('.risk-count')).toHaveText('3');
    expect(await train.evaluate((button) => button.style.getPropertyValue('--train'))).toBe(
      '#9ccc65',
    );
    await train.click();
    await trains.getByRole('button', { name: 'Signal at 2,810, -1,739' }).click();
    const chosenTrainRisk = trains.getByRole('region', { name: 'Chosen train risk' });
    await expect(chosenTrainRisk).toContainText('Can lock');
    await expect(chosenTrainRisk).toContainText("Train doesn't fit after a path signal");
    await expect(chosenTrainRisk).toContainText('Signal at 2,810, -1,739');
    await expect(chosenTrainRisk).toContainText('22 m of the train sticks out');
    await expect(chosenTrainRisk.getByRole('list', { name: 'Its trains' })).toHaveText(
      'T1 Wrong 1',
    );
    if (viewUncovered) {
      await expect.poll(() => litPixels(page, litT1Wrong1)).toBeGreaterThan(100);
      expect(await litPixels(page, litLocomotive)).toBeGreaterThan(20);
      expect(await litPixels(page, litWagon)).toBeGreaterThan(20);
    }
    await chosenTrainRisk.scrollIntoViewIfNeeded();
    if (phone(page)) await expectInTheMiddleOfTheSeenPart(page, litPickedRisk);
    await evidence(page, 'train-risk-in-3d', page.locator('.stage'), chosenTrainRisk);

    const trainsButton = page.locator('app-sidebar nav.rail button[aria-label="Trains"]');
    if (!viewUncovered) {
      await trainsButton.click();
      await expect(trains).toBeHidden();
    }
    const card = page.locator('.stage .risk-card');
    const onTheRisk = await pointAt(page, litPickedRisk);
    expect(onTheRisk).not.toBeNull();
    const canvas = (await page.locator('.stage canvas').boundingBox())!;
    const offTheRisk = { x: canvas.x + 4, y: canvas.y + canvas.height - 4 };
    if (onTheRisk) {
      if (await touch(page)) await page.touchscreen.tap(onTheRisk.x, onTheRisk.y);
      else await page.mouse.move(onTheRisk.x, onTheRisk.y);
      await expect(card).toBeVisible();
      await expect(card).toContainText('Can lock');
      await expect(card).toContainText("Train doesn't fit after a path signal");
      await expect(card).toContainText('Signal at 2,810, -1,739');
      await expect(card).toContainText('22 m of the train sticks out');
      await expect(card.getByRole('list', { name: 'Its trains' })).toHaveText('T1 Wrong 1');
      expect(
        await card
          .locator('.swatch')
          .evaluate((swatch) => getComputedStyle(swatch).backgroundColor),
      ).toBe('rgb(156, 204, 101)');
      await evidence(page, 'risk-card-in-3d', card);
      if (await touch(page)) await page.touchscreen.tap(offTheRisk.x, offTheRisk.y);
      else await page.mouse.move(offTheRisk.x, offTheRisk.y);
      await expect(card).toHaveCount(0);
    }
    if (!viewUncovered) await trainsButton.click();
    await chosenTrainRisk.getByRole('button', { name: 'Clear' }).click();
    await expect(chosenTrainRisk).toHaveCount(0);
    if (viewUncovered) await expect.poll(() => litPixels(page, litPickedRisk)).toBe(0);
  });

  test("a pressed train station's Show on the map opens the map with the station ringed in view", async ({
    page,
  }) => {
    await page.goto(pages.railArea);
    await whole(page);
    await expect.poll(() => litPixels(page, litStation)).toBeGreaterThan(100);
    await press(page, litStation);
    const info = page.locator('app-sidebar section.tab');
    await expect(info.locator('h2.rail-piece')).toHaveText('Train station');
    await info.getByRole('link', { name: 'Show on the map' }).click();

    await expect(page).toHaveURL(/\/map\?focus=.*Build_TrainStation_C/);
    await whole(page);
    await mapStoppedMoving(page);
    const covering = [
      page.locator('.legend'),
      page.locator('app-sidebar'),
      page.locator('.toolbar'),
    ];
    const ring = () => lit(page, litPickedRisk, covering, 2, page.locator('.map'));
    await expect.poll(async () => (await ring()).count).toBeGreaterThan(30);
  });

  test('See in 3D on the map opens the area around the chosen rail design risk or train risk, with it chosen in its tab and framed, also once the link is reloaded', async ({
    page,
  }) => {
    const tabButton = (label: string) =>
      page.locator(`app-sidebar nav.rail button[aria-label="${label}"]`);
    const seeIn3d = (tab: Locator) => tab.getByRole('link', { name: 'See in 3D' });
    const expectChosen = async (label: string, region: Locator, ...texts: string[]) => {
      await expect.poll(() => litPixels(page, litPickedRisk)).toBeGreaterThan(300);
      if (tabLiesOverPage(page)) await tabButton(label).click();
      for (const text of texts) await expect(region).toContainText(text);
    };

    await page.goto(pages.rails);
    await whole(page);
    await tabButton('Rail design').click();
    const railDesign = page.locator('app-sidebar section.rail-design');
    await expect(seeIn3d(railDesign)).toHaveCount(0);
    await railDesign.locator('summary', { hasText: 'Junction guarded by block signals' }).click();
    await railDesign.getByRole('button', { name: /Block at 3,047, -1,576/ }).click();
    await seeIn3d(railDesign).click();
    await expect(page).toHaveURL(
      /\/area\?x0=\d+&y0=-\d+&x1=\d+&y1=-\d+&railDesign=junctionGuardedByBlockSignals&at=/,
    );
    await whole(page);
    const chosenDesignRisk = railDesign.getByRole('region', { name: 'Chosen rail design risk' });
    await expectChosen(
      'Rail design',
      chosenDesignRisk,
      'Junction guarded by block signals',
      'Block at 3,047, -1,576',
    );
    if (phone(page)) await expectInTheMiddleOfTheSeenPart(page, litPickedRisk);
    await evidence(page, 'see-in-3d', page.locator('.stage'), chosenDesignRisk);

    await page.reload();
    await whole(page);
    await expectChosen(
      'Rail design',
      chosenDesignRisk,
      'Junction guarded by block signals',
      'Block at 3,047, -1,576',
    );

    await page.goto(pages.rails);
    await whole(page);
    await tabButton('Trains').click();
    const trains = page.locator('app-sidebar section.trains');
    await trains.locator('.picker > li > button', { hasText: 'T1 Wrong 1' }).click();
    await trains.getByRole('button', { name: 'Signal at 2,810, -1,739' }).click();
    await seeIn3d(trains).click();
    await expect(page).toHaveURL(/trainRisk=doesNotFitAfterPathSignal&at=.+&train=/);
    await whole(page);
    await expectChosen(
      'Trains',
      trains.getByRole('region', { name: 'Chosen train risk' }),
      "Train doesn't fit after a path signal",
      'Signal at 2,810, -1,739',
      '22 m of the train sticks out',
    );
    await expect(trains.locator('.picker > li > button[aria-expanded="true"]')).toContainText(
      'T1 Wrong 1',
    );
  });

  test("draws no rails for a snapshot imported before rails were read, and its rail tabs say they weren't checked", async ({
    page,
  }) => {
    const recordedOf = (path: string) =>
      JSON.stringify(recordedAnswers[`GET /api/v1/world/snapshots/${rails}/${path}`].body);
    const map: Record<string, unknown> = JSON.parse(recordedOf('map'));
    const designRisks: { kinds: { count: number }[] } = JSON.parse(recordedOf('rail-design-risks'));
    const kinds = designRisks.kinds.map((kind) => ({ ...kind, count: 0 }));
    await page.route(`**/api/v1/world/snapshots/${rails}/map`, (route) =>
      route.fulfill({
        json: { ...map, rails: { tracks: [], signals: [], stations: [], bufferStops: [] } },
      }),
    );
    await page.route(`**/api/v1/world/snapshots/${rails}/rails`, (route) =>
      route.fulfill({
        json: {
          holdsRails: false,
          tracks: [],
          switches: [],
          trains: [],
          trainRiskKinds: [],
          trainRisksNotCheckedBecause: NotCheckedWithoutRails,
        },
      }),
    );
    await page.route(`**/api/v1/world/snapshots/${rails}/rail-design-risks`, (route) =>
      route.fulfill({ json: { risks: [], kinds, notCheckedBecause: NotCheckedWithoutRails } }),
    );
    await page.goto(pages.railArea);
    await whole(page);

    await expect(page.locator('.status-legend .rail-key')).toHaveCount(0);
    expect(await litPixels(page, litStation)).toBe(0);
    await page.locator('app-sidebar nav.rail button[aria-label="Trains"]').click();
    await expect(page.locator('app-sidebar section.trains')).toContainText(
      `The train risks weren't checked: ${NotCheckedWithoutRails}`,
    );
    await page.locator('app-sidebar nav.rail button[aria-label="Rail design"]').click();
    const railDesign = page.locator('app-sidebar section.rail-design');
    await expect(railDesign).toContainText(
      `The rail design risks weren't checked: ${NotCheckedWithoutRails}`,
    );
    await expect(railDesign.locator('summary').first()).toContainText('not checked');
  });
});

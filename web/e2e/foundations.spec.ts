import { Page } from '@playwright/test';

import { holdBack, pipes } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { clearOfTheLegendAndTheFocus, LeafletZoomAnimation, mapStoppedMoving, zoomIn } from './map';
import { lit, litInEach, shotOf } from './scene';
import { evidence, expect, noSidewaysScroll, pages, tabLiesOverPage, test, whole } from './test';

interface RecordedFoundations {
  status: string;
  shapes: unknown[];
  rotations: unknown[];
  pieces: { x: number; y: number; z: number; slab: number | null }[];
  slabTops: number[];
}

const answers: Record<string, { body: unknown }> = recorded.answers;

const itsMap = `/snapshots/${pipes}/map`;

const amidSlabsOfManyHeights = `${itsMap}?focus=Persistent_Level:PersistentLevel.Build_Packager_C_2147419112`;

const itsFoundations = `**/api/v1/world/snapshots/${pipes}/foundations`;

const theRecordedOnes = (): RecordedFoundations =>
  JSON.parse(JSON.stringify(answers[`GET /api/v1/world/snapshots/${pipes}/foundations`].body));

const canvas = (page: Page) => page.locator('.leaflet-foundations-pane canvas');

const info = (page: Page) => page.locator('section.info');

const infoButton = (page: Page) => page.locator('app-sidebar nav.rail button[aria-label="Info"]');

async function showInfo(page: Page, shown: boolean): Promise<void> {
  const pressed = await infoButton(page).getAttribute('aria-pressed');
  if ((pressed === 'true') !== shown) await infoButton(page).click();
  await expect(infoButton(page)).toHaveAttribute('aria-pressed', `${shown}`);
}

async function open(page: Page, map = itsMap): Promise<void> {
  await page.goto(map);
  await whole(page);
  if (tabLiesOverPage(page)) await showInfo(page, false);
  await mapStoppedMoving(page);
}

const Side = 800;

const nextTo = (pieces: RecordedFoundations['pieces']) => {
  const known = new Set(pieces.map(({ x, y, slab }) => `${x} ${y} ${slab}`));
  return ({ x, y, slab }: RecordedFoundations['pieces'][number], right: number, down: number) =>
    known.has(`${x + right * Side} ${y + down * Side} ${slab}`);
};

function whereToLook() {
  const { pieces } = theRecordedOnes();
  const has = nextTo(pieces);
  const steps = [-1, 0, 1];
  const alone = pieces.filter(
    (piece) =>
      !pieces.some(
        ({ x, y, slab }) =>
          slab !== piece.slab &&
          Math.abs(x - piece.x) < 2 * Side &&
          Math.abs(y - piece.y) < 2 * Side,
      ),
  );
  return {
    amid: alone.filter((piece) =>
      steps.every((right) => steps.every((down) => has(piece, right, down))),
    ),
    atTheRightEnd: alone.filter(
      (piece) => steps.every((down) => has(piece, 0, down)) && !has(piece, 1, 0),
    ),
  };
}

const rednessDrawn = (page: Page) =>
  canvas(page).evaluate(
    (element: HTMLCanvasElement, { amid, atTheRightEnd, half }) => {
      const context = element.getContext('2d')!;
      const at = ({ x, y }: { x: number; y: number }) =>
        new DOMPoint(x, y).matrixTransform(context.getTransform());
      const inTheMiddleOfTheView = (place: { x: number; y: number }) => {
        const { x, y } = at(place);
        return Math.hypot(x - element.width / 2, y - element.height / 2);
      };
      const nearest = (places: { x: number; y: number }[]) =>
        places.reduce((one, other) =>
          inTheMiddleOfTheView(one) <= inTheMiddleOfTheView(other) ? one : other,
        );
      const darkestAround = (place: { x: number; y: number }) => {
        const { x, y } = at(place);
        const { data } = context.getImageData(Math.floor(x) - 1, Math.floor(y) - 1, 3, 3);
        return Math.min(...Array.from({ length: 9 }, (_, pixel) => data[pixel * 4]));
      };
      const [inside, last] = [nearest(amid), nearest(atTheRightEnd)];
      return {
        foundation: darkestAround(inside),
        betweenTwo: darkestAround({ x: inside.x + half, y: inside.y }),
        atTheEdge: darkestAround({ x: last.x + half, y: last.y }),
        strength: getComputedStyle(element).opacity,
      };
    },
    { ...whereToLook(), half: Side / 2 },
  );

const LightGrey = 0xdf;

const pixelsPerFoundation = (page: Page) =>
  canvas(page).evaluate(
    (element: HTMLCanvasElement, side) =>
      (element.getContext('2d')!.getTransform().a * side) / devicePixelRatio,
    Side,
  );

async function zoomOutUntilTheGridIsGone(page: Page): Promise<void> {
  while ((await pixelsPerFoundation(page)) >= 6) {
    await page.getByRole('button', { name: 'Zoom out' }).click();
    await page.waitForTimeout(LeafletZoomAnimation);
    await mapStoppedMoving(page);
  }
}

async function bringTheSlabsCornerUp(page: Page): Promise<void> {
  const map = (await page.locator('.map').boundingBox())!;
  const [x, y] = [map.x + map.width / 2, map.y + map.height / 4 + map.height / 5];
  await page.mouse.move(x, y);
  await page.mouse.down();
  await page.mouse.move(x, y - map.height / 5, { steps: 5 });
  await page.waitForTimeout(LeafletZoomAnimation);
  await page.mouse.up();
  await mapStoppedMoving(page);
}

const view = (page: Page) => page.locator('.leaflet-map-pane').getAttribute('style');

test.describe('The foundations on the map', () => {
  test('are a light roof plan at half strength with dark edges, without their grid from afar and with it zoomed in, under the buildings and out of the way of a click', async ({
    page,
  }) => {
    await open(page);
    await zoomOutUntilTheGridIsGone(page);
    const fromAfar = await rednessDrawn(page);
    expect(fromAfar).toMatchObject({ foundation: LightGrey, betweenTwo: LightGrey });
    expect(fromAfar.atTheEdge).toBeLessThan(LightGrey - 50);
    expect(fromAfar.strength).toBe('0.5');
    await evidence(page, 'foundations-from-afar', page.locator('.map'));

    await open(page, amidSlabsOfManyHeights);
    while ((await pixelsPerFoundation(page)) < 30) await zoomIn(page);
    await mapStoppedMoving(page);
    const zoomedIn = await rednessDrawn(page);
    expect(zoomedIn.foundation).toBe(LightGrey);
    expect(zoomedIn.betweenTwo).toBeLessThan(LightGrey - 20);
    expect(zoomedIn.atTheEdge).toBeLessThan(zoomedIn.betweenTwo - 20);
    const map = (await page.locator('.map').boundingBox())!;
    const underAClick = await page.evaluate(
      ([x, y]) => !!document.elementFromPoint(x, y)?.closest('.leaflet-foundations-pane'),
      [map.x + map.width / 2, map.y + map.height / 2],
    );
    expect(underAClick).toBe(false);
    await bringTheSlabsCornerUp(page);
    await clearOfTheLegendAndTheFocus(page, page.locator('.leaflet-tooltip'));
    await evidence(page, 'foundations-zoomed-in', page.locator('.map'));
  });

  test('come in on a map that already works, without moving it; an older snapshot, a Catalog without foundations and a failed answer say so in the Info tab, a world without foundations says nothing', async ({
    page,
  }) => {
    const farAway = theRecordedOnes();
    farAway.pieces.push({ ...farAway.pieces[0], x: farAway.pieces[0].x + 500_000 });
    await page.route(itsFoundations, (route) => route.fulfill({ json: farAway }));
    const letIn = await holdBack(page, /\/foundations$/);
    await open(page);
    const before = await view(page);
    await expect(canvas(page)).toHaveCount(0);
    await expect(page.getByRole('button', { name: 'Zoom in' })).toBeEnabled();
    await letIn();
    await expect(canvas(page)).toBeVisible();
    await mapStoppedMoving(page);
    expect(await view(page)).toBe(before);

    const says = async (json: unknown, status = 200) => {
      await page.route(itsFoundations, (route) => route.fulfill({ status, json }));
      await open(page);
      await showInfo(page, true);
      await expect(info(page)).toContainText('What it holds');
      await expect(canvas(page)).toHaveCount(0);
      return info(page);
    };
    const nothing = { shapes: [], rotations: [], pieces: [], slabTops: [] };

    await expect(await says({ ...nothing, status: 'olderSnapshot' })).toContainText(
      'This snapshot was imported before foundations were read. Import the save again to see them.',
    );
    await expect(info(page).getByText('Import the save again')).toBeInViewport();
    await noSidewaysScroll(page);
    await evidence(page, 'foundations-not-read', info(page).getByText('Import the save again'));

    await expect(await says({ ...nothing, status: 'unknownToTheCatalog' })).toContainText(
      'Import the game data in the Catalog first, and then the save again, to see them.',
    );
    await expect(await says({ title: 'No database', status: 500 }, 500)).toContainText(
      "The foundations couldn't be loaded: No database",
    );
    await expect(await says({ ...nothing, status: 'held' })).not.toContainText('oundations');
  });
});

const towersOfSlabs = `/snapshots/${pipes}/area?x0=-303500&y0=-77000&x1=-296000&y1=-60000`;

const roofOverAPackager = { x: -299_467.6, y: -71_052.9, z: -300 };

const litTop = [178, 187, 197];

const litStarvedMachine = [255, 82, 79];

const overTheScene = (page: Page) => [
  page.locator('.stage > :not(canvas)'),
  page.locator('app-sidebar'),
];

const sceneOf = (page: Page) => page.locator('.stage canvas');

const seenOf = (page: Page, colour: number[], reach?: number) =>
  lit(page, colour, overTheScene(page), reach);

const topsSeen = async (page: Page) => (await seenOf(page, litTop)).count;

const infoOfTheArea = (page: Page) => page.locator('app-sidebar section.tab');

const pickedMachine = (page: Page) =>
  infoOfTheArea(page).getByRole('heading', { name: 'Packager' });

test.describe('The foundations in the 3D view', () => {
  test('come in solid without moving the view; a press on one leaves the pick, the height slider cuts them away, and an older snapshot says so in the Info tab', async ({
    page,
  }) => {
    const letIn = await holdBack(page, /\/foundations$/);
    await page.goto(towersOfSlabs);
    await whole(page);
    await expect
      .poll(async () => (await seenOf(page, litStarvedMachine)).count)
      .toBeGreaterThan(50);
    if (tabLiesOverPage(page)) await showInfo(page, false);
    const before = await seenOf(page, litStarvedMachine);
    expect(await topsSeen(page)).toBe(0);
    await letIn();
    await expect.poll(() => topsSeen(page)).toBeGreaterThan(1000);
    const after = await seenOf(page, litStarvedMachine);
    expect(Math.abs(after.middle!.y - before.middle!.y)).toBeLessThan(10);
    await evidence(page, 'foundations-in-3d', page.locator('.stage'));

    const machine = (await seenOf(page, litStarvedMachine, 2)).inside!;
    await sceneOf(page).click({ position: machine });
    await expect(pickedMachine(page)).toBeVisible();
    if (tabLiesOverPage(page)) await showInfo(page, false);
    const foundation = (await seenOf(page, litTop, 4)).inside!;
    await sceneOf(page).click({ position: foundation });
    if (tabLiesOverPage(page)) await showInfo(page, true);
    await expect(pickedMachine(page)).toBeVisible();
    if (tabLiesOverPage(page)) await showInfo(page, false);

    const cutOff = page.getByRole('slider', { name: 'Height cut-off in metres' });
    await cutOff.press('Home');
    await expect.poll(() => topsSeen(page)).toBe(0);
    for (let metre = 0; metre < 4; metre++) await cutOff.press('ArrowRight');
    await expect.poll(() => topsSeen(page)).toBeGreaterThan(1000);
    await page.evaluate(() => window.scrollTo(0, document.documentElement.scrollHeight));
    await evidence(page, 'foundations-cut-in-3d', page.locator('.stage'));

    await page.route(itsFoundations, (route) =>
      route.fulfill({
        json: { status: 'olderSnapshot', shapes: [], rotations: [], pieces: [], slabTops: [] },
      }),
    );
    await page.goto(towersOfSlabs);
    await whole(page);
    await showInfo(page, true);
    await expect(infoOfTheArea(page)).toContainText(
      'This snapshot was imported before foundations were read. Import the save again to see them.',
    );
    await expect.poll(() => topsSeen(page)).toBe(0);
    await noSidewaysScroll(page);
    await evidence(
      page,
      'foundations-not-read-in-3d',
      infoOfTheArea(page).getByText('Import the save again'),
    );
  });

  test('keep a press on a roof from the machine behind it', async ({ page }) => {
    const roofed = theRecordedOnes();
    const slab = roofed.slabTops.push(roofOverAPackager.z + 50) - 1;
    for (const x of [-Side / 2, Side / 2])
      for (const y of [-Side / 2, Side / 2])
        roofed.pieces.push({
          ...roofed.pieces[0],
          x: roofOverAPackager.x + x,
          y: roofOverAPackager.y + y,
          z: roofOverAPackager.z,
          slab,
        });
    await page.route(itsFoundations, (route) => route.fulfill({ json: roofed }));
    const letIn = await holdBack(page, /\/foundations$/);
    await page.goto(towersOfSlabs);
    await whole(page);
    if (tabLiesOverPage(page)) await showInfo(page, false);
    await expect
      .poll(async () => (await seenOf(page, litStarvedMachine)).count)
      .toBeGreaterThan(50);
    const shown = () => shotOf(sceneOf(page), overTheScene(page));
    const withoutRoof = await shown();
    await letIn();
    await expect.poll(() => topsSeen(page)).toBeGreaterThan(1000);
    const { inside: roofInFrontOfTheMachine } = await litInEach(
      page,
      [
        { shot: withoutRoof, colour: litStarvedMachine },
        { shot: await shown(), colour: litTop },
      ],
      2,
    );
    expect(roofInFrontOfTheMachine).not.toBeNull();

    await sceneOf(page).click({ position: roofInFrontOfTheMachine! });
    await showInfo(page, true);
    await expect(infoOfTheArea(page)).toContainText('Click a machine to see its recipe');
    await expect(pickedMachine(page)).toHaveCount(0);
  });

  test('stand under the machines of a factory too', async ({ page }) => {
    await page.goto(pages.factory);
    await whole(page);
    await sceneOf(page).scrollIntoViewIfNeeded();
    await expect.poll(() => topsSeen(page)).toBeGreaterThan(300);
    await evidence(page, 'foundations-of-a-factory-in-3d', page.locator('.stage'));
  });
});

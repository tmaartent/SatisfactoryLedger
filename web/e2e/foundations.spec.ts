import { Page } from '@playwright/test';

import { holdBack, pipes } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { LeafletZoomAnimation, mapStoppedMoving, zoomIn } from './map';
import { evidence, expect, noSidewaysScroll, tabLiesOverPage, test, whole } from './test';

interface RecordedFoundations {
  status: string;
  shapes: unknown[];
  rotations: unknown[];
  pieces: { x: number; y: number; slab: number | null }[];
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
    const nothing = { shapes: [], rotations: [], pieces: [] };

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

import { expect, Locator, Page } from '@playwright/test';

import { touch } from './test';

export const LeafletZoomAnimation = 300;

const LegendGap = 16;

const EmptyCorner = 20;

const EmptySpotTries = 6;

const LeafletHoverThrottle = 50;

export async function mapStoppedMoving(page: Page): Promise<void> {
  const pane = page.locator('.leaflet-map-pane');
  await expect(async () => {
    const before = await pane.getAttribute('style');
    await page.waitForTimeout(LeafletZoomAnimation);
    expect(await pane.getAttribute('style')).toBe(before);
    await expect(page.locator('.leaflet-zoom-anim')).toHaveCount(0);
  }).toPass();
}

export async function stoppedMoving(page: Page, shown: Locator): Promise<void> {
  await expect(async () => {
    const before = await shown.boundingBox();
    await page.waitForTimeout(LeafletZoomAnimation);
    expect(await shown.boundingBox()).toEqual(before);
  }).toPass();
}

export async function clickHalfwayAlong(page: Page, line: Locator): Promise<void> {
  const { x, y } = await line.evaluate((path: SVGPathElement) => {
    const middle = path.getPointAtLength(path.getTotalLength() / 2);
    const screen = new DOMPoint(middle.x, middle.y).matrixTransform(path.getScreenCTM()!);
    return { x: screen.x, y: screen.y };
  });
  if (await touch(page)) await page.touchscreen.tap(x, y);
  else await page.mouse.click(x, y);
}

export async function zoomIn(page: Page): Promise<void> {
  await page.getByRole('button', { name: 'Zoom in' }).click();
  await page.waitForTimeout(LeafletZoomAnimation);
}

export async function zoomInUntilShown(page: Page, shownFromCloseBy: Locator): Promise<void> {
  await mapStoppedMoving(page);
  while ((await shownFromCloseBy.count()) === 0) await zoomIn(page);
  await mapStoppedMoving(page);
}

export async function zoomAllTheWayOut(page: Page): Promise<void> {
  const zoomOut = page.getByRole('button', { name: 'Zoom out' });
  while (await zoomOut.isEnabled()) {
    await zoomOut.click();
    await page.waitForTimeout(LeafletZoomAnimation);
  }
}

export async function panUntilOutOfView(page: Page, away: Locator): Promise<void> {
  const map = (await page.locator('.map').boundingBox())!;
  const [x, y] = [map.x + map.width / 2, map.y + map.height / 4];
  await expect(async () => {
    await page.mouse.move(x, y);
    await page.mouse.down();
    await page.mouse.move(map.x + EmptyCorner, y, { steps: 5 });
    await page.mouse.up();
    await expect(away.first()).not.toBeInViewport({ timeout: LeafletZoomAnimation });
  }).toPass();
}

export async function clearOfTheLegendAndTheFocus(page: Page, shown: Locator): Promise<void> {
  const legend = await page.locator('.legend').boundingBox();
  const map = (await page.locator('.map').boundingBox())!;
  const drawn = await shown.evaluateAll((paths) =>
    paths.map((path) => path.getBoundingClientRect()).filter((box) => box.width > 0),
  );
  const left = Math.min(...drawn.map((box) => box.x));
  const right = Math.max(...drawn.map((box) => box.right));
  const shift = legend ? legend.x + legend.width - left + LegendGap : 0;
  if (legend && left <= legend.x + legend.width && right + shift <= map.x + map.width) {
    const [x, y] = [map.x + map.width / 2, map.y + map.height / 4];
    await page.mouse.move(x, y);
    await page.mouse.down();
    await page.mouse.move(x + shift, y, { steps: 5 });
    await page.waitForTimeout(LeafletZoomAnimation);
    await page.mouse.up();
    await page.waitForTimeout(LeafletZoomAnimation);
  }
  const [x, y] = await nothingDrawnAt(page, map);
  await page.mouse.click(x, y);
  await expect(page.locator('.leaflet-tooltip')).toHaveCount(0);
}

async function nothingDrawnAt(
  page: Page,
  map: { x: number; y: number; width: number; height: number },
): Promise<[number, number]> {
  const across = Array.from({ length: EmptySpotTries }, (_, i) => i / (EmptySpotTries - 1));
  const spots = across.flatMap((down) =>
    across.map((left): [number, number] => [
      map.x + map.width - EmptyCorner - left * (map.width - 2 * EmptyCorner),
      map.y + map.height - EmptyCorner - down * (map.height - 2 * EmptyCorner),
    ]),
  );
  for (const [x, y] of spots) {
    await page.mouse.move(x, y);
    await page.waitForTimeout(LeafletHoverThrottle);
    const empty = await page.evaluate(
      ([x, y]) => {
        const under = document.elementFromPoint(x, y);
        return (
          !!under?.closest('.leaflet-container') &&
          !under.closest('.leaflet-control-container, .legend, .leaflet-tooltip') &&
          !under.classList.contains('leaflet-interactive') &&
          !under.closest('.leaflet-marker-icon')
        );
      },
      [x, y],
    );
    if (empty) return [x, y];
  }
  throw new Error('No spot on the map with nothing drawn at it');
}

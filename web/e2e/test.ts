import { expect, Locator, Page, test as base } from '@playwright/test';
import { mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

import { answerFromRecording, factory, pipes, rails, snapshot } from './api';

export { expect } from '@playwright/test';

export const ownOriginOnly = base.extend<{ outside: string[] }>({
  outside: [
    async ({ context, baseURL }, use) => {
      const own = new URL(baseURL!).origin;
      const outside: string[] = [];
      await context.route(
        (url) => url.origin !== own,
        (route) => {
          outside.push(route.request().url());
          return route.abort('blockedbyclient');
        },
      );
      await use(outside);
      expect(outside, 'Requests outside the app').toEqual([]);
    },
    { auto: true },
  ],
});

const rawId = /Persistent_Level:\S*|\b(?:Build|BP|Desc|Recipe)_\w+_C\b\S*/g;

async function namesNoRawId(page: Page): Promise<void> {
  const hasAColumnOfClassNames = new URL(page.url()).pathname === pages.catalog;
  if (hasAColumnOfClassNames) return;
  const shown = await page.locator('body').innerText();
  expect(shown.match(rawId) ?? [], 'Raw ids on the page').toEqual([]);
}

export const test = ownOriginOnly.extend<{ api: string[]; thrown: string[]; namesOnly: void }>({
  api: [
    async ({ page }, use) => {
      const unanswered = await answerFromRecording(page);
      await use(unanswered);
      expect(unanswered, 'API calls without a recorded answer').toEqual([]);
    },
    { auto: true },
  ],
  thrown: [
    async ({ page }, use) => {
      const thrown: string[] = [];
      page.on('pageerror', (error) => thrown.push(error.message));
      page.on('console', (message) => {
        if (message.type() === 'error' && message.text().startsWith('ERROR'))
          thrown.push(message.text().split('\n')[0]);
      });
      await use(thrown);
      expect(thrown, 'Errors the page threw').toEqual([]);
    },
    { auto: true },
  ],
  namesOnly: [
    async ({ page }, use) => {
      await use();
      if (!page.isClosed()) await namesNoRawId(page);
    },
    { auto: true },
  ],
});

export const area = 'x0=243000&y0=-199500&x1=255000&y1=-193000';

export const railArea = 'x0=295000&y0=-176000&x1=313000&y1=-156000';

export const trainArea = 'x0=273000&y0=-180000&x1=289000&y1=-168000';

export const pages = {
  start: '/snapshots',
  catalog: '/catalog',
  map: `/snapshots/${snapshot}/map`,
  area: `/snapshots/${snapshot}/area?${area}`,
  arrangement: `/snapshots/${snapshot}/arrangement?${area}`,
  factory: `/snapshots/${snapshot}/factories/${factory}`,
  smelter: `/snapshots/${snapshot}/map?focus=Persistent_Level:PersistentLevel.Build_SmelterMk1_C_2147301500`,
  pipes: `/snapshots/${pipes}/map`,
  rails: `/snapshots/${rails}/map`,
  railArea: `/snapshots/${rails}/area?${railArea}`,
  trainArea: `/snapshots/${rails}/area?${trainArea}`,
};

export async function whole(page: Page): Promise<void> {
  const [, world, snapshot, shown] = new URL(page.url()).pathname.split('/');
  if (world === 'snapshots' && !(snapshot && ['arrangement', 'area', 'factories'].includes(shown)))
    await expect(page.locator('app-snapshot-picker button.current')).toBeAttached();
}

export async function evidence(
  page: Page,
  name: string,
  ...comparedOnlyWhereTheseShow: Locator[]
): Promise<void> {
  await namesNoRawId(page);
  const { project } = base.info();
  const dir = join(project.testDir, 'evidence', project.name);
  await page.screenshot({ path: join(dir, `${name}.png`) });
  const boxesInCssPixels = [];
  for (const shown of comparedOnlyWhereTheseShow) boxesInCssPixels.push(await shown.boundingBox());
  mkdirSync(dir, { recursive: true });
  writeFileSync(
    join(dir, `${name}.json`),
    JSON.stringify({
      viewport: page.viewportSize(),
      boxes: boxesInCssPixels.filter((box) => box !== null),
    }),
  );
}

export const touch = (page: Page) => page.evaluate(() => matchMedia('(hover: none)').matches);

export const phone = (page: Page) => (page.viewportSize()?.width ?? 0) < 600;

export const tabLiesOverPage = (page: Page) => (page.viewportSize()?.width ?? 0) <= 960;

export async function noSidewaysScroll(page: Page): Promise<void> {
  const { scroll, screen } = await page.evaluate(() => ({
    scroll: document.documentElement.scrollWidth,
    screen: document.documentElement.clientWidth,
  }));
  expect(scroll).toBeLessThanOrEqual(screen);
}

export async function inView(page: Page, selector: string): Promise<void> {
  const box = await page.locator(selector).boundingBox();
  const size = page.viewportSize()!;
  expect(box).not.toBeNull();
  expect(box!.x).toBeGreaterThanOrEqual(0);
  expect(box!.y).toBeGreaterThanOrEqual(0);
  expect(box!.x + box!.width).toBeLessThanOrEqual(size.width);
  expect(box!.y + box!.height).toBeLessThanOrEqual(size.height);
  const touched = await page.evaluate(
    ([selector, x, y]: readonly [string, number, number]) => {
      const hit = document.elementFromPoint(x, y);
      return !!hit && !!hit.closest(selector);
    },
    [selector, box!.x + box!.width / 2, box!.y + box!.height / 2] as const,
  );
  expect(touched, `${selector} is under something else`).toBe(true);
}

async function reachable(
  page: Page,
  selector: string,
  x: number,
  y: number,
): Promise<{ x: number; y: number }> {
  const top = await page.evaluate(
    ([selector, x, y]: readonly [string, number, number]) => {
      const element = document.querySelector(selector)!;
      for (let at = y; at >= 0; at -= 4) {
        const hit = document.elementFromPoint(x, at);
        if (hit && (hit === element || element.contains(hit))) return at;
      }
      return null;
    },
    [selector, x, y] as const,
  );
  if (top === null)
    throw new Error(`Nothing of ${selector} can be touched at x ${x}, at or above y ${y}`);
  return { x, y: top };
}

export async function dragOver(
  page: Page,
  selector: string,
  from: [number, number],
  to: [number, number],
  keys: string[] = [],
): Promise<void> {
  await page
    .locator(selector)
    .first()
    .evaluate((element) => {
      const rect = element.getBoundingClientRect();
      if (rect.top < 0 || rect.bottom > innerHeight) element.scrollIntoView({ block: 'center' });
    });
  const whole = (await page.locator(selector).first().boundingBox())!;
  const window = page.viewportSize()!;
  const top = Math.max(whole.y, 0);
  const height = Math.min(whole.y + whole.height, window.height) - top;
  const at = (fraction: [number, number]) =>
    reachable(page, selector, whole.x + whole.width * fraction[0], top + height * fraction[1]);
  const [start, end] = [await at(from), await at(to)];
  for (const key of keys) await page.keyboard.down(key);
  await page.mouse.move(start.x, start.y);
  await page.mouse.down();
  await page.mouse.move(end.x, end.y, { steps: 8 });
  await page.mouse.up();
  for (const key of keys) await page.keyboard.up(key);
}

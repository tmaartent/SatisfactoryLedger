import { expect, Locator, Page } from '@playwright/test';

import { touch } from './test';

const ColourTolerance = 12;

export interface Lit {
  count: number;
  inside: { x: number; y: number } | null;
  middle: { x: number; y: number } | null;
}

export async function lit(
  page: Page,
  colour: number[],
  mask: Locator[] = [],
  reach = 2,
  of = page.locator('.stage canvas'),
): Promise<Lit> {
  return litInEach(page, [{ shot: await shotOf(of, mask), colour }], reach);
}

export const shotOf = async (scene: Locator, mask: Locator[] = []) =>
  (await scene.screenshot({ mask })).toString('base64');

export async function litInEach(
  page: Page,
  seen: { shot: string; colour: number[] }[],
  reach = 2,
): Promise<Lit> {
  return page.evaluate(
    async ({ seen, tolerance, reach }) => {
      const pictures = await Promise.all(
        seen.map(async ({ shot, colour }) => {
          const image = new Image();
          image.src = `data:image/png;base64,${shot}`;
          await image.decode();
          const { width, height } = image;
          const canvas = Object.assign(document.createElement('canvas'), { width, height });
          const context = canvas.getContext('2d')!;
          context.drawImage(image, 0, 0);
          return { width, height, colour, data: context.getImageData(0, 0, width, height).data };
        }),
      );
      const [image] = pictures;
      const litAt = (x: number, y: number) =>
        pictures.every(({ data, width, colour: [red, green, blue] }) => {
          const at = (y * width + x) * 4;
          return (
            Math.max(
              Math.abs(data[at] - red),
              Math.abs(data[at + 1] - green),
              Math.abs(data[at + 2] - blue),
            ) <= tolerance
          );
        });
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
    { seen, tolerance: ColourTolerance, reach },
  );
}

async function pointAt(page: Page, colour: number[]): Promise<{ x: number; y: number } | null> {
  const masks = [page.locator('.stage > :not(canvas)'), page.locator('app-sidebar')];
  const { inside } = await lit(page, colour, masks, 4);
  const box = await page.locator('.stage canvas').boundingBox();
  return inside && box && { x: box.x + inside.x, y: box.y + inside.y };
}

export async function pointAtTheLitRisk(
  page: Page,
  colour: number[],
  expectCard: (card: Locator) => Promise<void>,
): Promise<void> {
  const card = page.locator('.stage .risk-card');
  const onTheRisk = await pointAt(page, colour);
  expect(onTheRisk).not.toBeNull();
  const canvas = (await page.locator('.stage canvas').boundingBox())!;
  const offTheRisk = { x: canvas.x + 4, y: canvas.y + canvas.height - 4 };
  const pointTo = async ({ x, y }: { x: number; y: number }) =>
    (await touch(page)) ? page.touchscreen.tap(x, y) : page.mouse.move(x, y);
  await pointTo(onTheRisk!);
  await expect(card).toBeVisible();
  await expectCard(card);
  await pointTo(offTheRisk);
  await expect(card).toHaveCount(0);
}

export async function expectInTheMiddleOfTheSeenPart(page: Page, colour: number[]): Promise<void> {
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

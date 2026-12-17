import { Page } from '@playwright/test';

import { rails } from './api';
import { evidence, expect, pages, test, whole } from './test';

const ColourTolerance = 12;

const litNeutralTrack = [165, 165, 165];

const litBlueBlock = [69, 172, 255];

const litGreenBlock = [107, 195, 111];

const litStation = [255, 117, 70];

async function litPixels(page: Page, colour: number[]): Promise<number> {
  const shot = (await page.locator('.stage canvas').screenshot()).toString('base64');
  return page.evaluate(
    async ({ shot, colour: [red, green, blue], tolerance }) => {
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

test.describe('the rails in the 3D view of an area (ADR-0024)', () => {
  const railWorldsRails = new RegExp(`/api/v1/world/snapshots/${rails}/(rails|rail-design-risks)$`);

  test('draws the tracks, signals and stations in the area at once in the neutral rail colour while the blocks are worked out, then colours the tracks by block without turning the view', async ({
    page,
  }) => {
    let ready = false;
    await page.route(railWorldsRails, (route) =>
      ready ? route.fallback() : route.fulfill({ status: 202, json: { status: 'pending' } }),
    );
    await page.goto(pages.railArea);
    await whole(page);

    const legend = page.locator('.status-legend');
    await expect(legend).toContainText('Blocks: being worked out');
    await expect(legend).toContainText('Unused rail network');
    await expect(legend).toContainText('Signal in error');
    await expect.poll(() => litPixels(page, litNeutralTrack)).toBeGreaterThan(300);
    expect(await litPixels(page, litBlueBlock)).toBe(0);
    const stations = await litPixels(page, litStation);
    expect(stations).toBeGreaterThan(100);
    await evidence(page, 'rails-in-3d-neutral', page.locator('.stage'));

    ready = true;
    await expect(legend).toContainText('Tracks by block', { timeout: 10_000 });
    await expect(legend).not.toContainText('Blocks: being worked out');
    await expect.poll(() => litPixels(page, litBlueBlock)).toBeGreaterThan(100);
    expect(await litPixels(page, litGreenBlock)).toBeGreaterThan(100);
    expect(Math.abs((await litPixels(page, litStation)) - stations)).toBeLessThan(stations / 50);
    await evidence(page, 'rails-in-3d-by-block', page.locator('.stage'));
  });
});

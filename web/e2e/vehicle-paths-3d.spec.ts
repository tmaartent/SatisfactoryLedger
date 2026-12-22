import { Page } from '@playwright/test';

import { trucks } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { evidence, expect, phone, test, whole } from './test';
import { lit } from './scene';

const areaAroundB2sCrossingsAndTheHalfBuiltNetwork = `/snapshots/${trucks}/area?x0=228000&y0=-178000&x1=246000&y1=-158000`;

const mapAnswer = `GET /api/v1/world/snapshots/${trucks}/map`;

const answers: Record<string, { body: unknown }> = recorded.answers;

interface RecordedPath {
  id: string;
  unused: boolean;
  legacy: boolean;
  intersection: boolean;
  curve: { location: { x: number; y: number } }[];
  verdicts: { virtualLengthMetres: number }[];
}

const litPath = [225, 213, 209];

const litLegacyPath = [155, 122, 214];

const litUnusedPath = [114, 105, 100];

function mapWithTheLongestPlainPathMadeLegacy(): { vehiclePaths: RecordedPath[] } {
  const map: { vehiclePaths: RecordedPath[] } = JSON.parse(JSON.stringify(answers[mapAnswer].body));
  const inArea = (path: RecordedPath) =>
    path.curve.some(({ location: { x, y } }) => x > 2280 && x < 2460 && y > -1780 && y < -1580);
  const [longest] = map.vehiclePaths
    .filter((path) => inArea(path) && !path.intersection && !path.unused)
    .sort((a, b) => b.verdicts[0].virtualLengthMetres - a.verdicts[0].virtualLengthMetres);
  longest.legacy = true;
  return map;
}

async function openLegend(page: Page): Promise<void> {
  if (phone(page)) await page.locator('.status-legend .legend-toggle').click();
  await expect(page.locator('.status-legend .entries')).toBeVisible();
}

const masks = (page: Page) => [page.locator('.stage > :not(canvas)'), page.locator('app-sidebar')];

test.describe('the vehicle paths in the 3D view of an area', () => {
  test('draws the paths lying in the area as flat ribbons, marking intersections, legacy paths and an unused network as on the map, with their key in the legend; a pressed path shows in the Info panel', async ({
    page,
  }) => {
    await page.route(`**/api/v1/world/snapshots/${trucks}/map`, (route) =>
      route.fulfill({ json: mapWithTheLongestPlainPathMadeLegacy() }),
    );
    await page.goto(areaAroundB2sCrossingsAndTheHalfBuiltNetwork);
    await whole(page);

    await openLegend(page);
    const keys = page.locator('.status-legend .vehicle-path-key');
    await expect(keys).toHaveText([
      'Vehicle path',
      'Intersection (hatched)',
      'Legacy path (made from a route recorded before 1.2)',
      'Path on an unused vehicle path network (no vehicle stops on it)',
    ]);
    await expect
      .poll(async () => (await lit(page, litPath, masks(page))).count)
      .toBeGreaterThan(300);
    await evidence(page, 'vehicle-paths-in-3d', page.locator('.stage'), keys.first());

    if (phone(page)) {
      await page.locator('.status-legend .legend-toggle').click();
      await expect(page.locator('.status-legend .entries')).toBeHidden();
    }
    expect((await lit(page, litLegacyPath, masks(page))).count).toBeGreaterThan(30);
    expect((await lit(page, litUnusedPath, masks(page))).count).toBeGreaterThan(30);
    const { inside } = await lit(page, litPath, masks(page), 1);
    expect(inside).not.toBeNull();
    await page.locator('.stage canvas').click({ position: inside! });
    const info = page.getByRole('region', { name: 'Vehicle path' });
    await expect(info).toBeVisible();
    await expect(info).toContainText(/Vehicle path network \d+ of \d+/);
    await expect(info.getByRole('table')).toContainText('Virtual length');
    await evidence(page, 'vehicle-path-in-3d-info', info);

    await info.getByRole('button', { name: 'Clear' }).click();
    await expect(info).toBeHidden();
  });
});

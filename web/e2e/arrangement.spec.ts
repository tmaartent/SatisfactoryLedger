import { Page } from '@playwright/test';

import { factory, snapshot } from './api';
import {
  tabLiesOverPage,
  dragOver,
  expect,
  inView,
  noSidewaysScroll,
  pages,
  test,
  touch,
} from './test';

test.describe('the optimal arrangement', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(pages.arrangement);
    await expect(page.locator('h1')).toContainText('optimal arrangement');
    await expect(page.locator('.leaflet-container')).toBeVisible();
  });

  test('fits the screen, without sideways scroll', async ({ page }) => {
    await noSidewaysScroll(page);
  });

  test('says how to draw the area with the fingers or the keys it has, in its Info tab', async ({
    page,
  }) => {
    const [shown, hidden] = (await touch(page)) ? ['touch', 'keys'] : ['keys', 'touch'];
    await page.getByRole('button', { name: 'Info', exact: true }).click();

    await expect(page.locator(`.about .${shown}`).first()).toBeVisible();
    await expect(page.locator(`.about .${hidden}`).first()).toBeHidden();
  });

  test('opens on the area to arrange, its map in view without scrolling', async ({ page }) => {
    await inView(page, '.leaflet-container');
    const area = page.locator('.leaflet-overlay-pane path, .leaflet-overlay-pane canvas').first();
    await expect(area).toBeAttached();
    const map = (await page.locator('.leaflet-container').boundingBox())!;
    expect(map.height).toBeGreaterThan(200);
  });

  test('offers to make a selection the area or a part to keep out, in view, on a touch screen', async ({
    page,
  }) => {
    test.skip(
      !(await touch(page)),
      'With a mouse, shift draws the area and ctrl a part to keep out.',
    );
    await page.getByRole('button', { name: 'Select an area' }).tap();
    await dragOver(page, '.leaflet-container', [0.4, 0.4], [0.6, 0.6]);

    await expect(page.locator('.area-choices button')).toHaveText([/Area/, /Keep out/, /Cancel/]);
    await inView(page, '.area-choices');
  });

  test('stays selecting after a part is kept out, for the next one', async ({ page }) => {
    test.skip(!(await touch(page)), 'With a mouse, ctrl draws each part to keep out.');
    await page.getByRole('button', { name: 'Select an area' }).tap();
    await dragOver(page, '.leaflet-container', [0.4, 0.4], [0.6, 0.6]);
    await page.locator('.area-choices').getByRole('button', { name: 'Keep out' }).tap();

    await expect(page.locator('.area-choices')).toBeHidden();
    await expect(page.locator('.drawing-hint')).toContainText('a part to keep out');
  });

  test('has no select button with a mouse, which has keys to hold', async ({ page }) => {
    test.skip(await touch(page), 'The select button is for a touch screen.');
    await expect(page.getByRole('button', { name: 'Select an area' })).toBeHidden();
  });
});

interface CaughtMap {
  getBounds(): Record<'getWest' | 'getEast' | 'getNorth' | 'getSouth', () => number>;
  panBy(by: [number, number]): void;
  eachLayer(each: (layer: { options?: { dashArray?: string; opacity?: number } }) => void): void;
  getSize(): { x: number; y: number };
  getZoom(): number;
  getContainer(): HTMLElement;
}

declare global {
  interface Window {
    maps: CaughtMap[];
  }
}

async function catchMaps(page: Page): Promise<void> {
  await page.addInitScript(() => {
    window.maps = [];
    let leaflet: { Map: { addInitHook(hook: () => void): void } } | undefined;
    Object.defineProperty(window, 'L', {
      configurable: true,
      get: () => leaflet,
      set: (value: typeof leaflet) => {
        leaflet = value;
        value?.Map.addInitHook(function (this: CaughtMap) {
          window.maps.push(this);
        });
      },
    });
  });
}

interface WorldRectangle {
  x0: number;
  y0: number;
  x1: number;
  y1: number;
}

function shown(page: Page): Promise<WorldRectangle | null> {
  return page.evaluate(() => {
    const maps = window.maps;
    if (maps.length === 0) return null;
    const view = maps[maps.length - 1].getBounds();
    return {
      x0: view.getWest() * 100,
      x1: view.getEast() * 100,
      y0: -view.getNorth() * 100,
      y1: -view.getSouth() * 100,
    };
  });
}

const width = async (page: Page) => {
  const view = await shown(page);
  return view ? view.x1 - view.x0 : 0;
};

const within = (inner: WorldRectangle, outer: WorldRectangle | null) =>
  !!outer &&
  inner.x0 >= outer.x0 &&
  inner.x1 <= outer.x1 &&
  inner.y0 >= outer.y0 &&
  inner.y1 <= outer.y1;

const centredOn = (area: WorldRectangle, view: WorldRectangle | null) =>
  !!view &&
  Math.abs((view.x0 + view.x1) / 2 - (area.x0 + area.x1) / 2) < 5000 &&
  Math.abs((view.y0 + view.y1) / 2 - (area.y0 + area.y1) / 2) < 5000;

async function expectFittedTo(page: Page, area: WorldRectangle): Promise<void> {
  try {
    await expect
      .poll(async () => {
        const view = await shown(page);
        return within(area, view) && centredOn(area, view);
      })
      .toBe(true);
  } catch (failure) {
    const state = await page.evaluate(() => {
      const map = window.maps[window.maps.length - 1];
      const frame = map?.getContainer().getBoundingClientRect();
      return {
        maps: window.maps.length,
        leafletSize: map?.getSize(),
        frame: frame && { width: frame.width, height: frame.height, top: frame.top },
        zoom: map?.getZoom(),
      };
    });
    const view = await shown(page);
    throw new Error(
      `${failure instanceof Error ? failure.message : String(failure)}
map state: ${JSON.stringify({ ...state, area, view })}`,
      { cause: failure },
    );
  }
}

const runs = {
  near: { id: 'run-near', area: { x0: 243000, y0: -199500, x1: 255000, y1: -193000 } },
  west: { id: 'run-west', area: { x0: 238000, y0: -192000, x1: 244000, y1: -187000 } },
};

function summary(run: { id: string; area: WorldRectangle }, requestedAt: string) {
  return {
    id: run.id,
    snapshotId: snapshot,
    world: 'Development',
    area: run.area,
    exclusions: [],
    plotWidthMetres: 48,
    plotDepthMetres: 48,
    roadXMetres: 32,
    roadYMetres: 32,
    together: 0,
    spotWeight: 1,
    ceilingMetres: 64,
    supplyLines: false,
    footprints: false,
    seconds: 60,
    status: 'ready',
    requestedAt,
    computedAt: requestedAt,
    duration: '00:01:00',
    error: null,
    costNow: 1000,
    cost: 660,
    quality: 'optimal',
    beltMetres: null,
    levelsUsed: null,
    unroutedBelts: 0,
    placements: 1,
    lastResortCrossings: 0,
  };
}

async function answerRuns(page: Page): Promise<void> {
  const summaries = [
    summary(runs.near, '2026-11-25T14:00:00Z'),
    summary(runs.west, '2026-11-24T10:00:00Z'),
  ];
  await page.route('**/api/v1/world/arrangements?world=Development', (route) =>
    route.fulfill({ json: summaries }),
  );
  for (const run of summaries) {
    const { x0, y0, x1, y1 } = run.area;
    const plot = {
      x0: (x0 * 3 + x1) / 4,
      y0: (y0 * 3 + y1) / 4,
      x1: (x0 + x1 * 3) / 4,
      y1: (y0 + y1 * 3) / 4,
    };
    await page.route(`**/api/v1/world/arrangements/${run.id}`, (route) =>
      route.fulfill({
        json: {
          summary: run,
          factories: [{ factoryId: factory, name: 'Iron Plates', now: plot, proposed: plot }],
          fixed: [],
          links: [],
          belts: [],
          unrouted: [],
          ways: [],
        },
      }),
    );
    await page.route(`**/api/v1/world/arrangements/${run.id}/machines`, (route) =>
      route.fulfill({ json: { footprints: [], machines: [] } }),
    );
  }
}

async function startShiftDrag(page: Page): Promise<() => Promise<void>> {
  const box = (await page.locator('.leaflet-container').boundingBox())!;
  await page.keyboard.down('Shift');
  await page.mouse.move(box.x + box.width * 0.4, box.y + box.height * 0.4);
  await page.mouse.down();
  await page.mouse.move(box.x + box.width * 0.6, box.y + box.height * 0.6, { steps: 4 });
  return async () => {
    await page.mouse.up();
    await page.keyboard.up('Shift');
  };
}

test.describe('the optimal arrangement and its runs', () => {
  test.beforeEach(async ({ page }) => {
    await catchMaps(page);
    await answerRuns(page);
  });

  test('opens on a run from the world map with its map in view, though a tab was open there', async ({
    page,
  }) => {
    await page.goto(pages.map);
    await page.getByRole('button', { name: 'Arrangements', exact: true }).click();
    await page.locator('.arrangements a.run').first().click();

    await expect(page.locator('h1')).toContainText('optimal arrangement');
    await expect(page.locator('.leaflet-container')).toBeVisible();
    await expect(async () => inView(page, '.leaflet-container')).toPass();
  });

  test('shows the area of the run picked from the list, in the middle of the map', async ({
    page,
  }) => {
    await page.goto(`/snapshots/${snapshot}/arrangement?run=${runs.near.id}`);
    await expectFittedTo(page, runs.near.area);

    await page.getByRole('button', { name: /^Run: / }).click();
    await page.locator('.run-list .run').nth(1).click();

    await expectFittedTo(page, runs.west.area);
  });

  test('centres a factory picked in the Factories tab, the tab closed where it lies over the map', async ({
    page,
  }) => {
    await page.goto(pages.arrangement);
    await expect.poll(() => width(page)).toBeGreaterThan(0);
    await page.evaluate(() => {
      const maps = window.maps;
      maps[maps.length - 1].panBy([300, 200]);
    });
    await page.getByRole('button', { name: 'Factories', exact: true }).click();
    await page.locator('.factories .factory', { hasText: 'Iron Plates' }).click();

    if (tabLiesOverPage(page)) await expect(page.locator('app-sidebar .tab')).toBeHidden();
    else await expect(page.locator('app-sidebar .tab')).toBeVisible();
    await expect(async () => {
      await inView(page, '.factory-label.picked');
      const map = (await page.locator('.leaflet-container').boundingBox())!;
      const name = (await page.locator('.factory-label.picked').boundingBox())!;
      expect(Math.abs(name.x + name.width / 2 - (map.x + map.width / 2))).toBeLessThan(
        map.width / 10,
      );
      expect(Math.abs(name.y + name.height / 2 - (map.y + map.height / 2))).toBeLessThan(
        map.height / 10,
      );
    }).toPass();
  });

  test('offers no selecting while a run is shown, until Reset', async ({ page }) => {
    await page.goto(`/snapshots/${snapshot}/arrangement?run=${runs.near.id}`);
    await expectFittedTo(page, runs.near.area);
    const select = page.getByRole('button', { name: 'Select an area' });
    const hint = page.locator('.drawing-hint');

    if (await touch(page)) await expect(select).toBeHidden();
    else {
      const letGo = await startShiftDrag(page);
      await expect(hint).toBeHidden();
      await letGo();
    }

    await page.getByRole('button', { name: 'Reset' }).click();

    if (await touch(page)) await expect(select).toBeVisible();
    else {
      const letGo = await startShiftDrag(page);
      await expect(hint).toBeVisible();
      await letGo();
    }
  });
});

const miner = 'Persistent_Level:PersistentLevel.Build_MinerMk2_C_1';

async function answerLine(page: Page): Promise<void> {
  const run = { id: 'run-line', area: runs.near.area };
  const at = (x: number) => ({ x, y: -196000, z: 0 });
  const plot = (x: number) => ({ x0: x - 1000, y0: -197000, x1: x + 1000, y1: -195000 });
  const belt = (from: string, to: string, corners: number[], more: object) => ({
    from,
    to,
    corners: corners.map(at),
    pipe: false,
    heights: [0],
    lifts: [],
    levels: [0],
    item: 'Desc_OreIron_C',
    perMinute: 240,
    injection: false,
    overflow: false,
    startsOnBelt: false,
    endsOnBelt: false,
    leavesFloor: false,
    lastResortCrossings: [],
    ...more,
  });
  await page.route('**/api/v1/world/arrangements?world=Development', (route) =>
    route.fulfill({ json: [summary(run, '2026-11-25T15:00:00Z')] }),
  );
  await page.route(`**/api/v1/world/arrangements/${run.id}`, (route) =>
    route.fulfill({
      json: {
        summary: summary(run, '2026-11-25T15:00:00Z'),
        factories: [
          { factoryId: 'smelting', name: 'Smelting', now: plot(247000), proposed: plot(247000) },
          { factoryId: factory, name: 'Iron Plates', now: plot(251000), proposed: plot(251000) },
        ],
        fixed: [],
        links: [],
        belts: [
          belt(miner, 'smelting', [244000, 247000], { leavesFloor: true }),
          belt('smelting', factory, [247000, 251000], { startsOnBelt: true }),
        ],
        unrouted: [],
        ways: [{ spotId: miner, points: [at(200000), at(243000)] }],
      },
    }),
  );
  await page.route(`**/api/v1/world/arrangements/${run.id}/machines`, (route) =>
    route.fulfill({ json: { footprints: [], machines: [] } }),
  );
}

function wayOpacity(page: Page): Promise<number | null> {
  return page.evaluate(() => {
    const maps = window.maps;
    if (maps.length === 0) return null;
    let opacity: number | null = null;
    maps[maps.length - 1].eachLayer((layer) => {
      if (layer.options?.dashArray === '2 4') opacity = layer.options.opacity ?? null;
    });
    return opacity;
  });
}

test.describe('the optimal arrangement, its sources outside the area', () => {
  test.beforeEach(async ({ page }) => {
    await catchMaps(page);
    await answerLine(page);
  });

  test('lights the way outside the area to the source of a factory picked further along its line', async ({
    page,
  }) => {
    await page.goto(`/snapshots/${snapshot}/arrangement?run=run-line`);
    await expect.poll(() => wayOpacity(page)).toBe(0.8);

    await page.getByRole('button', { name: 'Factories', exact: true }).click();
    await page.locator('.factories .factory', { hasText: 'Iron Plates' }).click();

    await expect(page.locator('.factory-label.picked')).toContainText('Iron Plates');
    await expect.poll(() => wayOpacity(page)).toBe(0.8);
  });
});

const viewToggle = (page: Page, name: 'Map' | '3D') =>
  page.getByRole('radiogroup', { name: 'Map or 3D' }).getByRole('radio', { name, exact: true });

test.describe('the optimal arrangement in 3D', () => {
  test.beforeEach(async ({ page }) => {
    await answerLine(page);
    await page.goto(`/snapshots/${snapshot}/arrangement?run=run-line`);
    await viewToggle(page, '3D').click();
  });

  test("shows the belt floor in the map's place, in view", async ({ page }) => {
    await expect(page.locator('.floor-3d canvas')).toBeVisible();
    await expect(async () => inView(page, '.floor-3d canvas')).toPass();
  });

  test('says how to look around with the fingers or the mouse it has', async ({ page }) => {
    const [shown, hidden] = (await touch(page)) ? ['touch', 'keys'] : ['keys', 'touch'];

    await expect(page.locator(`.hint-3d .${shown}`)).toBeVisible();
    await expect(page.locator(`.hint-3d .${hidden}`)).toBeHidden();
  });

  test('opens the Levels tab with a mouse, and keeps the tabs closed on a touch screen', async ({
    page,
  }) => {
    const levels = page.getByRole('checkbox', { name: 'Level 0 (floor)' });
    if (await touch(page)) await expect(levels).toBeHidden();
    else await expect(levels).toBeVisible();
  });

  test('picks the levels to show in a Levels tab, there only while the 3D view is', async ({
    page,
  }) => {
    if (await touch(page)) await page.getByRole('button', { name: 'Levels', exact: true }).click();
    await expect(page.getByRole('checkbox', { name: 'Level 0 (floor)' })).toBeChecked();
    await page.getByRole('button', { name: 'None', exact: true }).click();
    await expect(page.getByRole('checkbox', { name: 'Level 0 (floor)' })).not.toBeChecked();
    await page.getByRole('button', { name: 'Levels', exact: true }).click();

    await viewToggle(page, 'Map').click();

    await expect(page.locator('.floor-3d')).toHaveCount(0);
    await expect(page.getByRole('button', { name: 'Levels', exact: true })).toHaveCount(0);
  });
});

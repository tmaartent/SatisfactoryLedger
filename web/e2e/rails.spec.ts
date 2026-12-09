import { Page } from '@playwright/test';

import { pipes, snapshot } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import { evidence, expect, pages, test, whole } from './test';

const tracks = (page: Page) => page.locator('.leaflet-rails-pane path.track');

const hatching = (page: Page) => page.locator('.leaflet-rails-pane path.path-block-hatching');

const signal = (page: Page, kind: 'block' | 'path') =>
  page.locator(`.leaflet-marker-pane .signal.${kind}-signal`);

const toggle = (page: Page) => page.getByRole('button', { name: 'Rail layer' });

const LeafletZoomAnimation = 300;

const fluidPlatform =
  'Persistent_Level:PersistentLevel.Build_TrainDockingStationLiquid_C_2147380559';

const pathBlockTrack =
  'Persistent_Level:PersistentLevel.Build_RailroadTrackIntegrated_C_2147290407';

const whereTheStationsTracksMeet = { x: -3167.68, y: -1231.53, z: -16.11 };

async function withSignalsAtAStation(page: Page): Promise<void> {
  const rails = `/api/v1/world/snapshots/${pipes}/rails`;
  const answers: Record<string, { body: unknown }> = recorded.answers;
  const body: {
    tracks: { id: string; block: number; blockColour: number; pathBlock: boolean }[];
    signals: unknown[];
  } = JSON.parse(JSON.stringify(answers[`GET ${rails}`].body));
  Object.assign(
    body.tracks.find((track) => track.id === pathBlockTrack)!,
    {
      block: 3,
      blockColour: 1,
      pathBlock: true,
    },
  );
  body.signals = [
    {
      id: 'Persistent_Level:PersistentLevel.Build_RailroadPathSignal_C_1',
      kind: 'path',
      twoWay: true,
      at: whereTheStationsTracksMeet,
      towards: { x: -1, y: 0, z: 0 },
    },
    {
      id: 'Persistent_Level:PersistentLevel.Build_RailroadBlockSignal_C_1',
      kind: 'block',
      twoWay: true,
      at: whereTheStationsTracksMeet,
      towards: { x: 1, y: 0, z: 0 },
    },
  ];
  await page.route(`**${rails}`, (route) => route.fulfill({ json: body }));
}

test.describe('the rail layer on the world map', () => {
  test('draws every track along its curve, on by default, each block in a colour other than the blocks it meets, path blocks hatched, signals facing their way on the right of the track, and its toggle hides them', async ({
    page,
  }) => {
    await withSignalsAtAStation(page);
    await page.goto(`${pages.pipes}?focus=${fluidPlatform}`);
    await whole(page);

    await expect(tracks(page)).toHaveCount(6);
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'true');
    const colours = await tracks(page).evaluateAll((paths) =>
      paths.map((path) => path.getAttribute('stroke')),
    );
    expect(new Set(colours).size).toBe(2);
    await expect(hatching(page)).toHaveCount(1);
    await expect(page.locator('.legend')).toContainText('Track (colour: its block)');
    await expect(page.locator('.legend')).toContainText('Path block (hatched)');

    await expect(signal(page, 'path')).toHaveCount(1);
    await expect(signal(page, 'block')).toHaveCount(1);
    await expect(signal(page, 'path').locator('svg')).toHaveAttribute('style', /rotate\(180deg\)/);
    await expect(signal(page, 'block').locator('svg')).toHaveAttribute('style', /rotate\(0deg\)/);
    await expect(signal(page, 'path').locator('circle')).toHaveCount(1);
    await expect(signal(page, 'block').locator('circle')).toHaveCount(0);
    const facingWest = (await signal(page, 'path').boundingBox())!;
    const facingEast = (await signal(page, 'block').boundingBox())!;
    expect(facingWest.y).toBeLessThan(facingEast.y);

    await page.getByRole('button', { name: 'Zoom in' }).click();
    await page.waitForTimeout(LeafletZoomAnimation);
    await evidence(page, 'rail-layer', page.locator('.map'));

    await toggle(page).click();
    await expect(toggle(page)).toHaveAttribute('aria-pressed', 'false');
    await expect(tracks(page)).toHaveCount(0);
    await expect(signal(page, 'path')).toHaveCount(0);
  });

  test("says a snapshot imported before rails were read doesn't hold the rails, and draws none", async ({
    page,
  }) => {
    await page.route(`**/api/v1/world/snapshots/${snapshot}/rails`, (route) =>
      route.fulfill({ json: { holdsRails: false, tracks: [], signals: [] } }),
    );
    await page.goto(pages.map);
    await whole(page);

    await expect(page.locator('.legend')).toContainText("This snapshot doesn't hold the rails");
    await expect(toggle(page)).toHaveCount(0);
    await expect(tracks(page)).toHaveCount(0);
  });
});

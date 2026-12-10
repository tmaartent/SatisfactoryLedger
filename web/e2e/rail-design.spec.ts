import { Page } from '@playwright/test';

import { snapshot } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import {
  evidence,
  expect,
  noSidewaysScroll,
  pages,
  phone,
  tabLiesOverPage,
  test,
  whole,
} from './test';

const LeafletZoomAnimation = 300;

const tab = (page: Page) => page.locator('section.rail-design');

const kind = (page: Page, title: string) =>
  tab(page)
    .locator('details')
    .filter({ has: page.locator('strong', { hasText: title }) });

const openTab = (page: Page, label: string) =>
  page.locator(`app-sidebar nav.rail button[aria-label="${label}"]`).click();

const stationTrack = 'Persistent_Level:PersistentLevel.Build_RailroadTrackIntegrated_C_2147385645';
const beforeTheStation = { x: 2567, y: -1908, z: 41 };
const station = 'Persistent_Level:PersistentLevel.Build_TrainStation_C_2147385646';
const junctionSignals = ['junction-left-signal', 'junction-right-signal'];

async function withAPathSignalBeforeADeadEndStationOnARing(
  page: Page,
  { onAnUnusedNetwork = true } = {},
): Promise<void> {
  const answers: Record<string, { body: unknown }> = recorded.answers;
  const railsPath = `/api/v1/world/snapshots/${snapshot}/rails`;
  const rails: {
    tracks: { id: string; block: number; blockColour: number; pathBlock: boolean }[];
    signals: unknown[];
  } = JSON.parse(JSON.stringify(answers[`GET ${railsPath}`].body));
  Object.assign(
    rails.tracks.find((track) => track.id === stationTrack)!,
    {
      block: 1,
      blockColour: 1,
      pathBlock: true,
    },
  );
  rails.signals = [
    {
      id: 'path-signal',
      kind: 'path',
      twoWay: false,
      at: beforeTheStation,
      towards: { x: 1, y: 0, z: 0 },
    },
    ...junctionSignals.map((id, place) => ({
      id,
      kind: 'block',
      twoWay: false,
      at: { ...beforeTheStation, x: beforeTheStation.x - 40, y: beforeTheStation.y + 10 * place },
      towards: { x: 1, y: 0, z: 0 },
    })),
  ];
  const risksPath = `/api/v1/world/snapshots/${snapshot}/rail-design-risks`;
  const risks: {
    risks: Record<string, unknown>[];
    kinds: { kind: string; count: number }[];
  } = JSON.parse(JSON.stringify(answers[`GET ${risksPath}`].body));
  const onANetworkTheseTrainsStopOn = (risk: Record<string, unknown>) => ({
    ...risk,
    unused: false,
  });
  risks.risks = risks.risks.map(onANetworkTheseTrainsStopOn);
  risks.risks.unshift({
    kind: 'stationInAPathBlock',
    site: 'block',
    sitsAt: 'path-signal',
    tracks: [stationTrack],
    signalsInError: ['path-signal'],
    position: beforeTheStation,
    numbers: [],
    unused: false,
    trains: [],
    signals: [],
  });
  risks.risks.push({
    kind: 'deadEndStation',
    site: 'station',
    sitsAt: station,
    tracks: [stationTrack],
    signalsInError: [],
    position: beforeTheStation,
    numbers: [],
    unused: false,
    trains: ['Coal Express', 'Iron Run'],
    signals: [],
  });
  risks.risks.push({
    kind: 'ringOfBlocks',
    site: 'stretch',
    sitsAt: 'path-signal',
    tracks: rails.tracks.map((track) => track.id),
    signalsInError: [],
    position: beforeTheStation,
    numbers: [
      { name: 'blocks', value: 2, unit: 'pieces' },
      { name: 'trains', value: 2, unit: 'pieces' },
    ],
    unused: false,
    trains: ['Coal Express', 'Iron Run'],
    signals: [],
  });
  risks.risks.unshift({
    kind: 'signalOnNoTrack',
    site: 'signal',
    sitsAt: 'left-behind-signal',
    tracks: [],
    signalsInError: ['left-behind-signal'],
    position: null,
    numbers: [],
    unused: false,
    trains: [],
    signals: [],
  });
  risks.risks.push({
    kind: 'twoWayTrackSplitIntoBlocks',
    site: 'stretch',
    sitsAt: 'path-signal',
    tracks: rails.tracks.slice(0, 3).map((track) => track.id),
    signalsInError: [],
    position: beforeTheStation,
    numbers: [
      { name: 'blocks', value: 2, unit: 'pieces' },
      { name: 'length', value: 120, unit: 'm' },
    ],
    unused: false,
    trains: [],
    signals: [],
  });
  risks.risks.push({
    kind: 'junctionGuardedByBlockSignals',
    site: 'block',
    sitsAt: junctionSignals[0],
    tracks: [stationTrack],
    signalsInError: [],
    position: beforeTheStation,
    numbers: [{ name: 'entry block signals', value: 2, unit: 'pieces' }],
    unused: false,
    trains: [],
    signals: junctionSignals,
  });
  if (onAnUnusedNetwork)
    risks.risks.push({
      kind: 'deadEnd',
      site: 'trackEnd',
      sitsAt: 'abandoned-track',
      tracks: ['abandoned-track'],
      signalsInError: [],
      position: { x: 2900, y: -1700, z: 41 },
      numbers: [],
      unused: true,
      trains: [],
      signals: [],
    });
  risks.kinds.find((each) => each.kind === 'stationInAPathBlock')!.count = 1;
  risks.kinds.find((each) => each.kind === 'deadEndStation')!.count = 1;
  risks.kinds.find((each) => each.kind === 'ringOfBlocks')!.count = 1;
  risks.kinds.find((each) => each.kind === 'junctionGuardedByBlockSignals')!.count = 1;
  risks.kinds.find((each) => each.kind === 'signalOnNoTrack')!.count = 1;
  risks.kinds.find((each) => each.kind === 'twoWayTrackSplitIntoBlocks')!.count = 1;
  await page.route(`**${railsPath}`, (route) => route.fulfill({ json: rails }));
  await page.route(`**${risksPath}`, (route) => route.fulfill({ json: risks }));
}

test.describe('the Rail design tab (BR-A26)', () => {
  test("lists the rail design risks in order, the minor kind last, with a count per kind and no chips above them, folds a kind open, highlights the picked risk's block on the map, draws a signal in error red, names a dead-end station's trains, highlights every track of a two-way stretch and of a ring of blocks, draws the entry block signals of a junction yellow and links its wiki source, has nothing to highlight for a signal on no known track, and offers the unused toggle only when it hides something, off on each visit", async ({
    page,
  }) => {
    await withAPathSignalBeforeADeadEndStationOnARing(page);
    await page.goto(pages.map);
    await whole(page);
    await openTab(page, 'Rail design');
    const deadEnd = kind(page, 'A dead end');
    const stationInAPathBlock = kind(page, 'Station in a path block');

    await expect(tab(page).getByRole('heading', { name: 'Stops trains' })).toBeVisible();
    await expect(tab(page).locator('.chip')).toHaveCount(0);
    await expect(tab(page).locator('summary')).toHaveText([
      /No exit signal\s*· 0/,
      /Signal loops into itself\s*· 0/,
      /Mixed entry signals\s*· 0/,
      /Station in a path block\s*· 1/,
      /A dead end\s*· 2/,
      /Track ends not joined\s*· 0/,
      /Station reached only backwards\s*· 0/,
      /Two-way track signalled one way\s*· 0/,
      /Junction guarded by block signals\s*· 1/,
      /Dead-end station\s*· 1/,
      /Two-way track split into blocks\s*· 1/,
      /Ring of blocks\s*· 1/,
      /Signal on no track\s*· 1/,
      /Path signal where a block signal would do\s*· 0/,
    ]);
    await expect(tab(page).locator('h3')).toHaveText([
      'Stops trains',
      'Can lock or collide',
      'Minor',
    ]);
    await expect(tab(page).locator('details').last()).toContainText(
      'Path signal where a block signal would do',
    );
    await expect(deadEnd.locator('summary')).toContainText('· 2');
    await expect(kind(page, 'Track ends not joined').locator('summary')).toContainText('· 0');
    await expect(page.locator('.picked-risk')).toHaveCount(0);

    await stationInAPathBlock.locator('summary strong').click();
    await expect(stationInAPathBlock.locator('.about').first()).toContainText(
      '"Path block cannot contain stations"',
    );
    await expect(stationInAPathBlock.locator('.about').first()).toContainText(
      "The game's signal error",
    );
    await expect(stationInAPathBlock.locator('li')).toHaveText([/Block at 2,567, -1,908/]);
    await stationInAPathBlock.locator('li button').click();
    await expect(page.locator('.picked-risk')).toHaveCount(1);
    const place = page.locator('.picked-risk-place');
    await expect(async () => {
      const before = await place.boundingBox();
      await page.waitForTimeout(LeafletZoomAnimation);
      expect(await place.boundingBox()).toEqual(before);
    }).toPass();
    const signal = page.locator('.signal.path-signal');
    await expect(signal).toHaveClass(/in-error/);
    await expect(signal.locator('polygon')).toHaveAttribute('fill', '#e53935');
    if (!tabLiesOverPage(page)) await expect(place).toBeInViewport();
    if (phone(page)) await noSidewaysScroll(page);
    await evidence(page, 'rail-design-tab', tab(page), page.locator('.map'));

    await deadEnd.locator('summary strong').click();
    await expect(deadEnd.locator('.about').first()).toContainText(
      'Satisfactory Wiki, Buffer Stop.',
    );
    await expect(deadEnd.locator('li')).toHaveText([
      /Track end at 2,583, -1,908/,
      /Track end at 2,519, -1,908/,
    ]);
    await deadEnd.locator('li button').first().click();
    await expect(deadEnd.locator('li button').first()).toHaveAttribute('aria-pressed', 'true');
    await expect(page.locator('.picked-risk')).toHaveCount(1);
    await expect(page.locator('.picked-risk-place')).toHaveCount(1);

    const deadEndStation = kind(page, 'Dead-end station');
    await deadEndStation.locator('summary strong').click();
    await expect(deadEndStation.locator('.about').first()).toContainText(
      'Only a train with a locomotive at each end can leave',
    );
    await expect(deadEndStation.locator('li strong')).toHaveText('Train station at 2,567, -1,908');
    await expect(deadEndStation.locator('li .trains')).toHaveText('trains: Coal Express, Iron Run');
    await deadEndStation.locator('li button').click();
    await expect(page.locator('.picked-risk')).toHaveCount(1);

    const onNoTrack = kind(page, 'Signal on no track');
    await onNoTrack.locator('summary strong').click();
    await expect(onNoTrack.locator('li strong')).toHaveText(
      'Signal, place not known (on no track the save still holds)',
    );
    await onNoTrack.locator('li button').click();
    await expect(onNoTrack.locator('li button')).toHaveAttribute('aria-pressed', 'true');
    await expect(page.locator('.picked-risk')).toHaveCount(0);
    await expect(page.locator('.picked-risk-place')).toHaveCount(0);

    const split = kind(page, 'Two-way track split into blocks');
    await split.locator('summary strong').click();
    await expect(split.locator('li strong')).toHaveText('Stretch at 2,567, -1,908');
    await expect(split.locator('li .numbers')).toHaveText('2 blocks · length: 120 m');
    await split.locator('li button').click();
    await expect(page.locator('.picked-risk')).toHaveCount(3);

    const junction = kind(page, 'Junction guarded by block signals');
    await junction.locator('summary strong').click();
    await expect(junction.locator('.about a')).toHaveAttribute(
      'href',
      'https://satisfactory.wiki.gg/wiki/Train_Signals#Junctions',
    );
    await junction.locator('li button').click();
    await expect(page.locator('.picked-risk')).toHaveCount(1);
    await expect(page.locator('.picked-signal polygon')).toHaveCount(2);
    await expect(page.locator('.picked-signal polygon').first()).toHaveAttribute('fill', '#ffeb3b');
    await evidence(page, 'junction-signals', page.locator('.map'));

    const ring = kind(page, 'Ring of blocks');
    await ring.locator('summary strong').click();
    await expect(ring.locator('.about').first()).toContainText(
      'each one waits for the block ahead to clear',
    );
    await expect(ring.locator('li strong')).toHaveText('Ring of 2 blocks at 2,567, -1,908');
    await expect(ring.locator('li .numbers')).toHaveText('2 blocks · 2 trains');
    await expect(ring.locator('li .trains')).toHaveText('trains: Coal Express, Iron Run');
    await ring.locator('li button').click();
    await expect(page.locator('.picked-risk')).toHaveCount(4);

    const unused = tab(page).locator('label.unused');
    await expect(unused).toHaveText(/Show 1 more on unused rail networks/);
    await expect(unused.locator('input')).not.toBeChecked();
    await expect(deadEnd.locator('li')).toHaveCount(2);
    await unused.locator('input').check();
    await expect(deadEnd.locator('summary')).toHaveText(/A dead end\s*· 3/);
    await expect(deadEnd.locator('li')).toHaveCount(3);
    await expect(deadEnd.locator('li').filter({ hasText: 'unused' })).toHaveText([
      /Track end at 2,900, -1,700.*unused/,
    ]);
    await evidence(page, 'rail-design-unused', tab(page));
    await unused.locator('input').uncheck();
    await expect(deadEnd.locator('li')).toHaveCount(2);

    await openTab(page, 'Info');
    await expect(page.locator('.picked-risk')).toHaveCount(0);
    await expect(signal).toHaveClass(/in-error/);

    await openTab(page, 'Rail design');
    await unused.locator('input').check();
    await page.goto(pages.map);
    await whole(page);
    await openTab(page, 'Rail design');
    await expect(unused.locator('input')).not.toBeChecked();
    await expect(deadEnd.locator('li')).toHaveCount(2);

    await withAPathSignalBeforeADeadEndStationOnARing(page, { onAnUnusedNetwork: false });
    await page.goto(pages.map);
    await whole(page);
    await openTab(page, 'Rail design');
    await expect(deadEnd.locator('summary')).toContainText('· 2');
    await expect(unused).toHaveCount(0);
  });
});

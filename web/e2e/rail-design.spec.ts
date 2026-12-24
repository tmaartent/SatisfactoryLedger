import { Page } from '@playwright/test';

import { rails } from './api';
import recorded from './fixtures/api.json' with { type: 'json' };
import {
  evidence,
  expect,
  noSidewaysScroll,
  pages,
  phone,
  tabLiesOverPage,
  test,
  touch,
  whole,
} from './test';
import { stoppedMoving } from './map';

const tab = (page: Page) => page.locator('section.rail-design');

const kind = (page: Page, title: string) =>
  tab(page)
    .locator('details')
    .filter({ has: page.locator('strong', { hasText: title }) });

const openTab = (page: Page, label: string) =>
  page.locator(`app-sidebar nav.rail button[aria-label="${label}"]`).click();

const risksPath = `/api/v1/world/snapshots/${rails}/rail-design-risks`;

interface Risks {
  risks: { kind: string; unused: boolean; position: unknown }[];
}

const answers: Record<string, { body: unknown }> = recorded.answers;

const recordedRisks = (): Risks => JSON.parse(JSON.stringify(answers[`GET ${risksPath}`].body));

async function withOnlyTheRisksOnUsedNetworks(page: Page): Promise<void> {
  const risks = recordedRisks();
  risks.risks = risks.risks.filter((risk) => !risk.unused);
  await page.route(`**${risksPath}`, (route) => route.fulfill({ json: risks }));
}

async function withItsSignalOnNoTrackReadBeforeSignalsWerePlaced(page: Page): Promise<void> {
  const risks = recordedRisks();
  risks.risks.find((risk) => risk.kind === 'signalOnNoTrack')!.position = null;
  await page.route(`**${risksPath}`, (route) => route.fulfill({ json: risks }));
}

test.describe('the Rail design tab (BR-A26)', () => {
  test("lists the rail design risks in order, the minor kind last, with a count per kind and no chips above them, folds a kind open, highlights the picked risk's block on the map, names a dead-end station's trains, writes counts count first and measures with their unit, highlights every track of a two-way stretch and of a ring of blocks, draws the entry block signals of a junction yellow and links its wiki source, and offers the unused toggle only when it hides something, off each time the page is opened, where a signal in error is drawn red while its risk is listed", async ({
    page,
  }) => {
    await page.goto(pages.rails);
    await whole(page);
    await openTab(page, 'Rail design');
    const deadEnd = kind(page, 'A dead end');

    await expect(tab(page).getByRole('heading', { name: 'Stops trains' })).toBeVisible();
    await expect(tab(page).locator('.chip')).toHaveCount(0);
    await expect(tab(page).locator('summary')).toHaveText([
      /No exit signal\s*· 0/,
      /Signal loops into itself\s*· 0/,
      /Mixed entry signals\s*· 0/,
      /Station in a path block\s*· 0/,
      /A dead end\s*· 13/,
      /Track ends not joined\s*· 0/,
      /Station reached only backwards\s*· 2/,
      /Two-way track signalled one way\s*· 2/,
      /Junction guarded by block signals\s*· 2/,
      /Dead-end station\s*· 14/,
      /Two-way track split into blocks\s*· 4/,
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
    await expect(page.locator('.picked-risk')).toHaveCount(0);

    await deadEnd.locator('summary strong').click();
    await expect(deadEnd.locator('.about').first()).toContainText(
      'Satisfactory Wiki, Buffer Stop.',
    );
    await expect(deadEnd.locator('li')).toHaveCount(13);
    await expect(deadEnd.locator('li').first()).toHaveText(/^Track end at -?[\d,]+, -?[\d,]+/);
    await deadEnd.locator('li button').first().click();
    await expect(deadEnd.locator('li button').first()).toHaveAttribute('aria-pressed', 'true');
    await expect(page.locator('.picked-risk')).toHaveCount(1);
    await expect(page.locator('.picked-risk-place')).toHaveCount(1);

    const deadEndStation = kind(page, 'Dead-end station');
    await deadEndStation.locator('summary strong').click();
    await expect(deadEndStation.locator('.about').first()).toContainText(
      'Only a train with a locomotive at each end can leave',
    );
    const withItsTrains = deadEndStation.locator('li').filter({ hasText: 'T6 Wrong' });
    await expect(withItsTrains.locator('strong')).toHaveText('Train station at 2,913, -1,206');
    await expect(withItsTrains.locator('.concerns')).toHaveText('trains: T6 Wrong 1, T6 Wrong 2');
    await withItsTrains.locator('button').click();
    await expect(page.locator('.picked-risk')).toHaveCount(1);

    const onNoTrack = kind(page, 'Signal on no track');
    await onNoTrack.locator('summary strong').click();
    await expect(onNoTrack.locator('li strong')).toHaveText('Signal at 2,652, -2,032');
    await onNoTrack.locator('li button').click();
    await expect(onNoTrack.locator('li button')).toHaveAttribute('aria-pressed', 'true');
    await expect(page.locator('.picked-risk')).toHaveCount(0);
    await expect(page.locator('.picked-risk-place')).toHaveCount(1);

    const split = kind(page, 'Two-way track split into blocks');
    await split.locator('summary strong').click();
    const stretch = split.locator('li').filter({ hasText: 'Stretch at 2,817, -2,107' });
    await expect(stretch.locator('.numbers')).toHaveText('4 blocks · length: 66 m');
    await stretch.locator('button').click();
    await expect(page.locator('.picked-risk')).toHaveCount(4);

    const junction = kind(page, 'Junction guarded by block signals');
    await junction.locator('summary strong').click();
    await expect(junction.locator('.about a')).toHaveAttribute(
      'href',
      'https://satisfactory.wiki.gg/wiki/Train_Signals#Junctions',
    );
    await junction.locator('li button').first().click();
    await expect(page.locator('.picked-risk')).toHaveCount(4);
    await expect(page.locator('.picked-signal polygon')).toHaveCount(2);
    await expect(page.locator('.picked-signal polygon').first()).toHaveAttribute('fill', '#ffeb3b');
    await stoppedMoving(page, page.locator('.picked-risk-place'));
    await evidence(page, 'junction-signals', page.locator('.map'));
    const chosenRisk = tab(page).getByRole('region', { name: 'Chosen rail design risk' });
    await expect(chosenRisk.getByRole('heading')).toHaveText('Junction guarded by block signals');
    await expect(chosenRisk).toContainText('Can lock or collide');
    await expect(chosenRisk.getByRole('link', { name: 'See in 3D' })).toBeVisible();
    await expect(tab(page).getByRole('link', { name: 'See in 3D' })).toHaveCount(1);
    await chosenRisk.getByRole('button', { name: 'Clear' }).scrollIntoViewIfNeeded();
    await evidence(page, 'rail-design-chosen-risk', tab(page));

    const ring = kind(page, 'Ring of blocks');
    await ring.locator('summary strong').click();
    await expect(ring.locator('.about').first()).toContainText(
      'each one waits for the block ahead to clear',
    );
    await expect(ring.locator('li strong')).toHaveText('Stretch at 2,830, -1,896');
    await expect(ring.locator('li .numbers')).toHaveText('3 blocks · 3 trains');
    await expect(ring.locator('li .concerns')).toHaveText(
      'trains: A15 Wrong 1, A15 Wrong 2, A15 Wrong 3',
    );
    await ring.locator('li button').click();
    await expect(page.locator('.picked-risk')).toHaveCount(9);
    await expect(ring.locator('li button')).toBeInViewport();
    await evidence(page, 'rail-design-numbers', tab(page));

    const unused = tab(page).locator('label.unused');
    await expect(unused).toHaveText(/Show 27 more on unused rail networks/);
    await expect(unused.locator('input')).not.toBeChecked();
    await expect(deadEnd.locator('li')).toHaveCount(13);
    await unused.locator('input').check();
    await expect(deadEnd.locator('summary')).toHaveText(/A dead end\s*· 31/);
    await expect(deadEnd.locator('li')).toHaveCount(31);
    await expect(deadEnd.locator('li').filter({ hasText: 'unused' })).toHaveCount(18);

    const stationInAPathBlock = kind(page, 'Station in a path block');
    await expect(stationInAPathBlock.locator('summary')).toContainText('· 1');
    await stationInAPathBlock.locator('summary strong').click();
    await expect(stationInAPathBlock.locator('.about').first()).toContainText(
      '"Path block cannot contain stations"',
    );
    await expect(stationInAPathBlock.locator('.about').first()).toContainText(
      "The game's signal error",
    );
    await expect(stationInAPathBlock.locator('li')).toHaveText([/Block at 2,664, -1,952 · unused/]);
    await stationInAPathBlock.locator('li button').click();
    await expect(page.locator('.picked-risk')).toHaveCount(5);
    await stoppedMoving(page, page.locator('.picked-risk-place'));
    const inError = page.locator('.signal.path-signal.in-error');
    await expect(inError).not.toHaveCount(0);
    await expect(inError.first().locator('polygon')).toHaveAttribute('fill', '#e53935');
    if (!(await touch(page))) {
      await inError.first().hover();
      await expect(page.locator('.leaflet-tooltip', { hasText: 'Path signal' })).toContainText(
        /(Mixed entry signals|Station in a path block): see Rail design/,
      );
      await page.mouse.move(0, 0);
    }
    if (!tabLiesOverPage(page)) await expect(page.locator('.picked-risk-place')).toBeInViewport();
    if (phone(page)) await noSidewaysScroll(page);
    await evidence(page, 'rail-design-tab', tab(page), page.locator('.map'));

    await page.goto(pages.rails);
    await whole(page);
    await openTab(page, 'Rail design');
    await expect(unused.locator('input')).not.toBeChecked();
    await expect(deadEnd.locator('summary')).toContainText('· 13');
  });

  test('draws no signal red for an unused risk while it is hidden, and lets go of a picked one when hidden', async ({
    page,
  }) => {
    await page.goto(pages.rails);
    await whole(page);
    await openTab(page, 'Rail design');
    const unused = tab(page).locator('label.unused');
    await unused.locator('input').check();
    const stationInAPathBlock = kind(page, 'Station in a path block');
    await stationInAPathBlock.locator('summary strong').click();
    await stationInAPathBlock.locator('li button').click();
    await expect(page.locator('.picked-risk')).toHaveCount(5);
    await expect(page.locator('.signal.path-signal.in-error')).not.toHaveCount(0);

    await unused.locator('input').uncheck();

    await expect(kind(page, 'A dead end').locator('li')).toHaveCount(13);
    await expect(page.locator('.picked-risk')).toHaveCount(0);
    await expect(page.locator('.signal.in-error')).toHaveCount(0);
    await expect(page.locator('.signal.path-signal').first()).toBeAttached();
    await evidence(page, 'rail-design-unused-hidden', tab(page), page.locator('.map'));
  });

  test('offers no unused toggle when every risk is on a used rail network', async ({ page }) => {
    await withOnlyTheRisksOnUsedNetworks(page);
    await page.goto(pages.rails);
    await whole(page);
    await openTab(page, 'Rail design');
    await expect(kind(page, 'A dead end').locator('summary')).toContainText('· 13');
    await expect(tab(page).locator('label.unused')).toHaveCount(0);
  });

  test('has nothing to highlight for a signal on no known track, in a snapshot read before signals were placed', async ({
    page,
  }) => {
    await withItsSignalOnNoTrackReadBeforeSignalsWerePlaced(page);
    await page.goto(pages.rails);
    await whole(page);
    await openTab(page, 'Rail design');
    const onNoTrack = kind(page, 'Signal on no track');
    await onNoTrack.locator('summary strong').click();
    await expect(onNoTrack.locator('li strong')).toHaveText(
      'Signal, place not known (on no track the save still holds)',
    );
    await onNoTrack.locator('li button').click();
    await expect(onNoTrack.locator('li button')).toHaveAttribute('aria-pressed', 'true');
    await expect(page.locator('.picked-risk')).toHaveCount(0);
    await expect(page.locator('.picked-risk-place')).toHaveCount(0);
  });
});

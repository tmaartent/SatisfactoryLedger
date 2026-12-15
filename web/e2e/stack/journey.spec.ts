import { APIRequestContext, expect } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

import { area, dragOver, ownOriginOnly as test, whole } from '../test';

const fixtures = join(__dirname, '../../../tests');
const docsFile = join(fixtures, 'SatisfactoryLedger.Catalog.Tests/Fixtures/en-US.json');
const saveFile = join(fixtures, 'SatisfactoryLedger.World.SaveFile.Tests/Fixtures/Development.sav');

const world = 'Development';
const name = 'Journey Plates';

let undeletedSnapshot: string | undefined;
let undeletedFactory: string | undefined;

async function factoriesOfTheWorld(
  request: APIRequestContext,
): Promise<{ own: string[]; others: { id: string; name: string }[] }> {
  const answer = await request.get(`/api/v1/world/factories?world=${world}`);
  expect(answer.ok()).toBe(true);
  const factories: { id: string; name: string }[] = await answer.json();
  return {
    own: factories.filter((candidate) => candidate.name === name).map(({ id }) => id),
    others: factories.filter((candidate) => candidate.name !== name),
  };
}

test.describe('the journey, on a Catalog the import needs (BR-W10), its machines owned by no other factory (BR-W5)', () => {
  test.beforeAll(async ({ request }) => {
    const { own, others } = await factoriesOfTheWorld(request);
    for (const id of own) await request.delete(`/api/v1/world/factories/${id}`);
    expect(
      others,
      `The ${world} world has factories that may own the machines this journey chooses (BR-W5). Delete them first: ` +
        others.map((factory) => `${factory.name} (${factory.id})`).join(', '),
    ).toEqual([]);

    const items = await request.get('/api/v1/catalog/items');
    expect(items.ok()).toBe(true);
    const known: unknown[] = await items.json();
    if (known.length > 0) return;
    const imported = await request.post('/api/v1/catalog/imports', {
      multipart: {
        gameVersion: 'test',
        file: { name: 'en-US.json', mimeType: 'application/json', buffer: readFileSync(docsFile) },
      },
    });
    expect(imported.status(), await imported.text()).toBe(201);
  });

  test.afterEach(async ({ request }) => {
    if (undeletedFactory) await request.delete(`/api/v1/world/factories/${undeletedFactory}`);
    if (undeletedSnapshot) await request.delete(`/api/v1/world/snapshots/${undeletedSnapshot}`);
    [undeletedFactory, undeletedSnapshot] = [undefined, undefined];
  });

  test('a save imported, a factory of it defined in 3D shows what it makes on its page, and is deleted', async ({
    page,
    request,
  }) => {
    await test.step('import the test world: its map opens', async () => {
      await page.goto('/snapshots');
      await whole(page);
      const chooser = page.waitForEvent('filechooser');
      await page.getByRole('button', { name: 'Import a save' }).click();
      const map = page.waitForResponse(
        (response) => /\/api\/v1\/world\/snapshots\/[^/]+\/map$/.test(response.url()),
        { timeout: 60_000 },
      );
      await (await chooser).setFiles(saveFile);

      await expect(page).toHaveURL(/\/snapshots\/[^/]+\/map/, { timeout: 60_000 });
      undeletedSnapshot = new URL(page.url()).pathname.split('/')[2];
      expect((await map).status()).toBe(200);
      await expect(page.locator('h1')).toContainText(world);
    });

    await test.step('define a factory of its machines in 3D, and save it', async () => {
      await page.goto(`/snapshots/${undeletedSnapshot}/area?${area}`);
      await expect(page.locator('.page-header')).toContainText('5 machines', { timeout: 30_000 });
      await whole(page);
      await page.getByRole('button', { name: 'Define a factory' }).click();
      await dragOver(page, '.stage canvas', [0.1, 0.3], [0.9, 0.9], ['Shift']);
      await expect(page.locator('section.factory')).toContainText(/[1-9]\d* machines? chosen/);
      await page.getByRole('textbox', { name: 'Name' }).fill(name);

      const saved = page.waitForResponse(
        (response) =>
          response.request().method() === 'POST' &&
          new URL(response.url()).pathname === '/api/v1/world/factories',
      );
      await page.getByRole('button', { name: 'Save', exact: true }).click();
      const answer = await saved;
      expect(answer.status(), await answer.text()).toBe(201);
      const created: { id: string } = await answer.json();
      undeletedFactory = created.id;
    });

    await test.step('its page shows what it makes', async () => {
      await page.getByRole('link', { name }).click();

      await expect(page).toHaveURL(new RegExp(`/factories/${undeletedFactory}`));
      await expect(page.locator('h1')).toHaveText(name, { timeout: 60_000 });
      await expect(page.getByRole('region', { name: 'Output' })).toContainText('Iron Plate');
    });

    await test.step('delete it: the map opens, and the factory is gone', async () => {
      await page.getByRole('button', { name: 'Delete', exact: true }).click();
      await page.getByRole('dialog').getByRole('button', { name: 'Delete' }).click();

      await expect(page).toHaveURL(new RegExp(`/snapshots/${undeletedSnapshot}/map`));
      expect((await request.get(`/api/v1/world/factories/${undeletedFactory}`)).status()).toBe(404);
      undeletedFactory = undefined;
    });
  });
});

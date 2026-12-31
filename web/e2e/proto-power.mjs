// PROTOTYPE #565, throwaway: node e2e/proto-power.mjs <out folder> [job name part]
import { chromium } from '@playwright/test';
const [out, only = ''] = process.argv.slice(2);
const B = 'http://localhost:4201/snapshots/';
const big = '01a2c753-7047-73d3-b511-f7fec9dd0681';
const learning = '01a2aeda-c77c-71d8-a6f5-9d1f80fd655f';
const browser = await chromium.launch({ args: ['--use-angle=d3d11', '--enable-gpu'] });
// Each API answer is asked once and shared by all pages: the big world's take the API seconds each.
const answers = new Map();
const share = (context) => context.route('**/api/**', async (route) => {
  const url = route.request().url();
  if (route.request().method() !== 'GET') return route.continue();
  if (!answers.has(url)) answers.set(url, fetch(url).then(async (r) => ({ status: r.status, contentType: r.headers.get('content-type') ?? undefined, body: Buffer.from(await r.arrayBuffer()) })));
  await route.fulfill(await answers.get(url)).catch(() => {});
});
const tab = async (page) => {
  const t = page.getByRole('tab', { name: 'Power', exact: true }).or(page.getByRole('button', { name: 'Power', exact: true })).first();
  await t.waitFor({ timeout: 25000 });
  await t.click();
  await page.locator('.tab :is(.row, .head, .diamond, .ranked)').first().waitFor({ timeout: 20000 });
  await page.locator('.map-loading').waitFor({ state: 'detached', timeout: 25000 });
  await page.waitForTimeout(2500);
};
const row = (page, text) => page.locator('app-power-prototype, .tab').getByRole('button', { name: text }).first();
const jobs = {
  'A-world': [big, 'A', async () => {}],
  'A-grid': [big, 'A', async (p) => { await p.locator('.tab .head').first().click(); }],
  'A-learning': [learning, 'A', async () => {}],
  'A-factory': [big, 'A', async (p) => { await p.locator('.tab .head').first().click(); await row(p, /^Rubber/).click().catch(async () => { await p.locator('.tab summary').first().click(); await row(p, /^Rubber/).click(); }); }],
  'A-near': [learning, 'A', async (p) => { await p.locator('.tab .head').nth(4).click(); }],
  'A-pylons': [learning, 'A', async (p) => { for (let i = 0; i < 4; i++) { await p.mouse.move(690, 480); await p.mouse.wheel(0, -120); await p.waitForTimeout(700); } }],
  'A-phone': [learning, 'A', async () => {}, true],
  'B-world': [big, 'B', async () => {}],
  'B-switch': [big, 'B', async (p) => { await row(p, /^Rubber/).click(); }],
  'B-tried': [big, 'B', async (p) => { for (const i of [0, 1, 2]) await p.locator('.tab summary input').nth(i).click(); }],
  'C-world': [big, 'C', async () => {}],
  'C-factory': [big, 'C', async (p) => { await row(p, /^Rubber/).click(); }],
  'B-phone': [big, 'B', async () => {}, true],
  'factory-A': [big, 'A', null], 'factory-B': [big, 'B', null], 'factory-C': [big, 'C', null],
};
const rubber = (await (await fetch(`http://localhost:4201/api/v1/world/snapshots/${big}/factories`)).json()).find((f) => f.name === 'Rubber').factoryId;
const todo = Object.entries(jobs).filter(([name]) => new RegExp(only).test(name));
const run = async ([name, [snapshot, variant, act, phone]]) => {
  const context = await browser.newContext(phone ? { viewport: { width: 390, height: 844 }, hasTouch: true, isMobile: true, deviceScaleFactor: 2 } : { viewport: { width: 1500, height: 950 } });
  try {
  await share(context);
  const page = await context.newPage();
  page.setDefaultTimeout(12000);
  const start = Date.now();
  page.on('pageerror', (e) => console.log(name, 'pageerror', String(e).slice(0, 300)));
  page.on('console', (m) => m.type() === 'error' && console.log(name, 'console', m.text().slice(0, 300)));
  await page.goto(`${B}${snapshot}/${act ? 'map' : `factories/${rubber}`}?variant=${variant}`);
  if (act) { await tab(page); await act(page); } else await page.locator('app-factory-power-prototype :is(p, h2)').first().waitFor({ timeout: 25000 });
  await page.waitForTimeout(2000);
  await page.screenshot({ path: `${out}/${name}.png` });
  console.log(name, Date.now() - start, 'ms');
  } finally { await context.close(); }
};
await Promise.all([1].map(async () => { while (todo.length) { const job = todo.shift(); await run(job).catch((e) => console.log('FAILED', job[0], String(e).slice(0, 300))); } }));
await browser.close();

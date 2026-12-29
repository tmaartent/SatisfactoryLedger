// PROTOTYPE, throwaway: the foundation grid on the map and in 3D. node e2e/proto-grid.mjs <out folder>
import { chromium } from '@playwright/test';
const out = process.argv[2], S = 'http://localhost:4200/snapshots/01a2add2-cca4-7cc4-8847-b4e3df9aacc1';
const [stators, trigons] = ['01a1ca7c-ef69-7563-bcc2-dc15ad93a566', '01a1cbb0-3aef-7e4d-97be-2e439dd3d0d8'];
const browser = await chromium.launch({ args: ['--use-angle=d3d11', '--enable-gpu'] });
const one = async (name, path, ready, act) => {
  const page = await browser.newPage({ viewport: { width: 1400, height: 900 } });
  page.on('pageerror', (e) => console.log(name, String(e).slice(0, 300)));
  await page.goto(`${S}/${path}`);
  await page.getByRole('tab', { name: 'Foundations' }).or(page.getByRole('button', { name: 'Foundations' })).first().click({ timeout: 40000 });
  const text = page.getByText(ready).first();
  await text.waitFor({ timeout: 40000 });
  await page.waitForTimeout(2500);
  await act?.(page);
  await page.waitForTimeout(700);
  console.log(name, await text.innerText());
  await page.screenshot({ path: `${out}/grid-${name}.png` });
  await page.close();
};
const map = /slabs, drawn in/, area = /pieces in/;
const jobs = [
  () => one('map-world', 'map?variant=D', map),
  () => one('map-stators', `map?variant=D&factory=${stators}`, map),
  () => one('map-trigons-floor2', `map?variant=D&factory=${trigons}`, map, (p) => p.locator('[data-stop="1"]').click()),
  () => one('3d-stators', `area?factory=${stators}&variant=D`, area),
  () => one('3d-trigons', `area?factory=${trigons}&variant=D`, area),
];
await Promise.all([1, 2].map(async () => { while (jobs.length) await jobs.shift()().catch((e) => console.log('FAILED', String(e).slice(0, 300))); }));
await browser.close();

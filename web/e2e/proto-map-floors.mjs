// PROTOTYPE #536, throwaway: variant D, each floor of a factory cut out side by side. node e2e/proto-map-floors.mjs <out folder>
import { chromium } from '@playwright/test';
const out = process.argv[2], S = 'http://localhost:4200/snapshots/01a2add2-cca4-7cc4-8847-b4e3df9aacc1/map';
const jobs = Object.entries({ stators: '01a1ca7c-ef69-7563-bcc2-dc15ad93a566', trigons: '01a1cbb0-3aef-7e4d-97be-2e439dd3d0d8', plastic: '01a1cba8-4578-75bb-a657-cd1ab3b5a6f7' });
const browser = await chromium.launch({ args: ['--use-angle=d3d11', '--enable-gpu'] });
await Promise.all(jobs.map(async ([name, id]) => {
  const page = await browser.newPage({ viewport: { width: 1400, height: 900 } });
  page.on('pageerror', (e) => console.log(name, String(e).slice(0, 300)));
  await page.goto(`${S}?variant=D&factory=${id}`);
  await page.locator('[data-stop]').first().waitFor({ timeout: 40000 });
  await page.waitForTimeout(1500);
  const stops = await page.locator('[data-stop]').count();
  console.log(name, stops, 'stops; plus/minus', await page.locator('.more').count(), '; layer button', await page.getByRole('button', { name: 'Foundation layer' }).count());
  const box = await page.locator('.map').boundingBox();
  const clip = { x: box.x + box.width / 2 - 150, y: box.y + box.height / 2 - 150, width: 300, height: 300 };
  await page.screenshot({ path: `${out}/D-${name}.png` });
  for (const i of [0, 1, 2, stops - 1].filter((n, at, all) => n < stops && all.indexOf(n) === at)) {
    await page.locator(`[data-stop="${i}"]`).click();
    await page.waitForTimeout(400);
    const lit = await page.locator('.stops .on').count();
    if (lit !== 1) console.log(name, 'floor', i + 1, 'lights', lit);
    await page.screenshot({ path: `${out}/D-${name}-${i + 1}.png`, clip });
  }
}).map((p) => p.catch((e) => console.log('FAILED', String(e).slice(0, 300)))));
await browser.close();

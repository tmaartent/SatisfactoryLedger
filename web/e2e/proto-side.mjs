// PROTOTYPE #535, throwaway: areas at eye level. <out> <"name|x0,y0,x1,y1|dragY|wheel">...
import { chromium } from '@playwright/test';
const [out, ...jobs] = process.argv.slice(2);
const browser = await chromium.launch({ args: ['--use-angle=d3d11', '--enable-gpu'] });
await Promise.all(jobs.map(async (job) => {
  const [name, box, drag, wheel] = job.split('|'), [x0, y0, x1, y1] = box.split(',');
  const page = await browser.newPage({ viewport: { width: 1300, height: 850 } });
  await page.goto(`http://localhost:4200/snapshots/01a2add2-cca4-7cc4-8847-b4e3df9aacc1/area?x0=${x0}&y0=${y0}&x1=${x1}&y1=${y1}&variant=D`);
  await page.waitForFunction(() => window.foundationsPrototype?.slabs, null, { timeout: 45000 }); await page.waitForTimeout(2500);
  const c = await page.locator('.stage canvas').boundingBox(), [x, y] = [c.x + c.width / 2, c.y + c.height / 2];
  await page.mouse.move(x, y); await page.mouse.down(); await page.mouse.move(x, y + Number(drag), { steps: 6 }); await page.mouse.up();
  for (let i = 0; i < Number(wheel); i++) { await page.mouse.wheel(0, -240); await page.waitForTimeout(60); }
  await page.waitForTimeout(700); await page.locator('.stage').screenshot({ path: `${out}/side-${name}.png` });
}));
await browser.close();

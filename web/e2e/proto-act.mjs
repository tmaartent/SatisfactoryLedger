// PROTOTYPE #535, throwaway: chooses floors, presses a slab, and looks on a phone and at a drawn area.
import { chromium } from '@playwright/test';
const out = process.argv[2];
const base = 'http://localhost:4200/snapshots/01a2add2-cca4-7cc4-8847-b4e3df9aacc1/area';
const stators = '01a1ca7c-ef69-7563-bcc2-dc15ad93a566', modular = '01a1ca76-281e-7333-9f0e-1e0ec46bc980';
const browser = await chromium.launch({ args: ['--use-angle=d3d11', '--enable-gpu'] });
const open = async (query, size, touch = false) => {
  const page = await (await browser.newContext({ viewport: size, hasTouch: touch, isMobile: touch })).newPage();
  page.on('pageerror', (e) => console.log('pageerror', String(e).slice(0, 300)));
  await page.goto(`${base}?${query}`);
  await page.waitForFunction(() => window.foundationsPrototype?.slabs, null, { timeout: 45000 });
  await page.waitForTimeout(2000);
  return page;
};
const wide = { width: 1400, height: 900 }, phone = { width: 390, height: 844 };
const slide = async (page) => {
  const [low, high] = [page.getByLabel('Lowest floor shown'), page.getByLabel('Highest floor shown')];
  await low.focus(); for (let i = 0; i < 2; i++) await page.keyboard.press('ArrowRight');
  await high.focus(); const max = Number(await high.getAttribute('max')); for (let i = max; i > 4; i--) await page.keyboard.press('ArrowLeft');
};
const lift = async (page) => {
  const at = async (n) => { const b = await page.locator(`[data-stop="${n}"]`).boundingBox(); return [b.x + b.width / 2, b.y + b.height / 2]; };
  await page.mouse.move(...await at(2)); await page.mouse.down(); await page.mouse.move(...await at(3)); await page.mouse.move(...await at(4)); await page.mouse.up();
};
const tasks = [
  async () => {
    const page = await open(`factory=${modular}&variant=A`, wide); await slide(page); await page.waitForTimeout(500);
    console.log('A label:', await page.locator('.cut.floors span').first().innerText());
    await page.screenshot({ path: `${out}/act-A.png` });
    const box = await page.locator('.stage canvas').boundingBox();
    for (const [fx, fy] of [[0.5, 0.5], [0.42, 0.5], [0.55, 0.62], [0.5, 0.92]]) {
      await page.mouse.click(box.x + box.width * fx, box.y + box.height * fy); await page.waitForTimeout(200);
      await page.getByRole('tab', { name: 'Foundations' }).or(page.getByRole('button', { name: 'Foundations' })).first().click().catch(() => {});
      await page.waitForTimeout(400);
      console.log('press', fx, fy, (await page.locator('body').innerText()).match(/Slab at[^\n]*\n[\s\S]{0,220}?Solid/)?.[0].replace(/\n+/g, ' / ') ?? 'no slab');
    }
  },
  async () => { const page = await open(`factory=${stators}&variant=B`, wide); await lift(page); await page.waitForTimeout(500); await page.screenshot({ path: `${out}/act-B.png` }); },
  async () => { const page = await open(`factory=${stators}&variant=C`, wide); for (const n of [8, 7, 6, 5, 3]) await page.locator(`[data-stop="${n}"]`).click(); await page.waitForTimeout(500); await page.screenshot({ path: `${out}/act-C.png` }); },
  async () => { const page = await open(`factory=${modular}&variant=A`, phone, true); await page.screenshot({ path: `${out}/phone-A.png` }); await page.goto(`${base}?factory=${modular}&variant=B`); await page.locator('[data-stop="4"]').waitFor({ timeout: 45000 }); await page.waitForTimeout(1500); await page.screenshot({ path: `${out}/phone-B.png` }); },
  async () => {
    const page = await open(`factory=${stators}&variant=A`, wide);
    const m = await page.evaluate((id) => { const s = window.foundationsPrototype.slabs; const r = s.machinesOf(s.factories.find((f) => f.factoryId === id)); return [Math.min(...r.map((x) => x.rect.x)), Math.min(...r.map((x) => x.rect.y)), Math.max(...r.map((x) => x.rect.x)), Math.max(...r.map((x) => x.rect.y))]; }, stators);
    const q = `x0=${m[0] - 9000}&y0=${m[1] - 9000}&x1=${m[2] + 9000}&y1=${m[3] + 9000}&variant=A`; console.log('area', q);
    await page.goto(`${base}?${q}`); await page.waitForFunction(() => window.foundationsPrototype?.slabs, null, { timeout: 45000 }); await page.waitForTimeout(3000);
    await page.getByRole('tab', { name: 'Foundations' }).or(page.getByRole('button', { name: 'Foundations' })).first().click().catch(() => {}); await page.waitForTimeout(500);
    console.log((await page.locator('body').innerText()).match(/\d+ pieces in[^\n]*/)?.[0]); await page.screenshot({ path: `${out}/area-A.png` });
  },
];
await Promise.all([0, 1, 2].map(async () => { while (tasks.length) { try { await tasks.shift()(); } catch (e) { console.log('FAILED', String(e).slice(0, 400)); } } }));
await browser.close();

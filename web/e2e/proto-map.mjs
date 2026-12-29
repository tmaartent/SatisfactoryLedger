// PROTOTYPE #536, throwaway: node e2e/proto-map.mjs <out folder> [variants] [phone]; each variant: the world, one factory, one floor of it.
import { chromium } from '@playwright/test';
const [out, keys = 'ABC', phone] = process.argv.slice(2);
const S = 'http://localhost:4200/snapshots/01a2add2-cca4-7cc4-8847-b4e3df9aacc1/map';
const stators = '01a1ca7c-ef69-7563-bcc2-dc15ad93a566';
const browser = await chromium.launch({ args: ['--use-angle=d3d11', '--enable-gpu'] });
const size = phone ? { viewport: { width: 390, height: 844 }, hasTouch: true, isMobile: true, deviceScaleFactor: 2 } : { viewport: { width: 1400, height: 900 } };
const took = async (page) => {
  if (phone) return '';
  await page.getByRole('tab', { name: 'Foundations' }).or(page.getByRole('button', { name: 'Foundations' })).first().click();
  return page.getByText(/slabs, drawn in/).innerText();
};
const open = async (name, query) => {
  const page = await (await browser.newContext(size)).newPage();
  page.on('pageerror', (e) => console.log(name, 'pageerror', String(e).slice(0, 300)));
  page.on('console', (m) => m.type() === 'error' && console.log(name, 'console', m.text().slice(0, 300)));
  const start = Date.now();
  await page.goto(`${S}?${query}`);
  await page.getByRole('button', { name: 'Foundation layer' }).waitFor({ timeout: 40000 });
  await page.waitForTimeout(2500);
  console.log(name, 'ready after', Date.now() - start, 'ms,', await took(page));
  return page;
};
const shot = (page, name) => page.screenshot({ path: `${out}/${name}${phone ? '-phone' : ''}.png` });
const jobs = [...keys].flatMap((v) => [
  async () => shot(await open(`${v} world`, `variant=${v}`), `${v}-world`),
  async () => {
    const page = await open(`${v} factory`, `variant=${v}&factory=${stators}`);
    await shot(page, `${v}-all`);
    if (v === 'B') await page.getByRole('tab', { name: 'Factories' }).or(page.getByRole('button', { name: 'Factories' })).first().click();
    if (v === 'C') { await page.getByLabel('A floor up').click(); await page.getByLabel('A floor up').click(); }
    else await page.locator('[data-stop="1"] b').click();
    await page.waitForTimeout(700);
    await shot(page, `${v}-floor2`);
  },
]);
await Promise.all([1, 2, 3].map(async () => { while (jobs.length) await jobs.shift()().catch((e) => console.log('FAILED', String(e).slice(0, 400))); }));
await browser.close();
